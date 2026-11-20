using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using SIRAR.Core.Abstractions;
using SIRAR.Core.Entities;
using SIRAR.Core.Enums;
using SIRAR.Core.Exceptions;
using SIRAR.Core.Models;
using SIRAR.Core.Structures;

namespace SIRAR.Core.Services;

// historical grades csv: validate, normalize and load into the dw
public sealed partial class IngestionService(
    ICurriculumRepository curriculumRepository,
    CurriculumGraphService graphService,
    ParameterService parameterService,
    StudentDirectoryService studentDirectory,
    IHistoricalGradeLoader loader,
    IIngestionRepository ingestionRepository)
{
    public const int MaxRows = 20000;
    private const int MaxStoredRejections = 500;

    public static readonly string[] Columns =
        ["carnet_estudiante", "cohorte", "codigo_carrera", "codigo_ciclo", "codigo_modulo", "nota_final", "estado_evaluacion"];

    public static IngestionTemplate Template { get; } = new(
        "plantilla_notas_historicas.csv",
        [
            new("carnet_estudiante", "Carnet del estudiante"),
            new("cohorte", "Año de ingreso"),
            new("codigo_carrera", "Código de carrera"),
            new("codigo_ciclo", "AAAA-01 · AAAA-02"),
            new("codigo_modulo", "Código del plan de estudios"),
            new("nota_final", "0.00 a 10.00"),
            new("estado_evaluacion", "APROBADO · REPROBADO · RETIRADO")
        ],
        [
            ["220001", "2022", "IDS", "2022-01", "COIDS0104", "8.50", "APROBADO"],
            ["220001", "2022", "IDS", "2022-02", "COIDS0604", "6.10", "REPROBADO"],
            ["220002", "2022", "IDS", "2022-01", "COIDS0204", "0.00", "RETIRADO"]
        ]);

    public async Task<IngestionSummary> IngestAsync(string fileName, Stream content, string? username, CancellationToken cancellationToken = default)
    {
        var watch = Stopwatch.StartNew();
        var context = await LoadContextAsync(cancellationToken);
        var (rows, rejections, totalRows) = await ParseAsync(content, context, cancellationToken);

        var load = rows.Count > 0
            ? await loader.LoadAsync(rows.ToArray(), cancellationToken)
            : new HistoricalLoadResult(0, 0);
        watch.Stop();

        var stored = rejections.Count > MaxStoredRejections ? Slice(rejections, MaxStoredRejections) : rejections.ToArray();
        var log = new IngestionLog
        {
            FileName = SanitizeFileName(fileName),
            Username = username,
            CreatedAt = DateTime.Now,
            TotalRows = totalRows,
            LoadedRows = rows.Count,
            RejectedRows = rejections.Count,
            TotalFacts = load.TotalFacts,
            Milliseconds = watch.ElapsedMilliseconds,
            RejectionsJson = JsonSerializer.Serialize(stored)
        };
        log.Id = await ingestionRepository.AddAsync(log, cancellationToken);
        return ToSummary(log);
    }

    public async Task<IngestionSummary?> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var log = await ingestionRepository.GetByIdAsync(id, cancellationToken);
        return log is null ? null : ToSummary(log);
    }

    public async Task<IngestionSummary[]> GetRecentAsync(int take = 20, CancellationToken cancellationToken = default)
    {
        var logs = await ingestionRepository.GetRecentAsync(take, cancellationToken);
        var summaries = new IngestionSummary[logs.Length];
        for (var i = 0; i < logs.Length; i++) summaries[i] = ToSummary(logs[i], includeRejections: false);
        return summaries;
    }

    private sealed record ParseContext(CurriculumSnapshot Snapshot, string[] CareerCodes, decimal MinimumGrade);

    private async Task<ParseContext> LoadContextAsync(CancellationToken cancellationToken) => new(
        await graphService.GetSnapshotAsync(cancellationToken),
        await curriculumRepository.GetCareerCodesAsync(cancellationToken),
        (await parameterService.GetSettingsAsync(cancellationToken)).MinimumGrade);

    private async Task<(SimpleList<HistoricalGradeRow> Rows, SimpleList<IngestionRejection> Rejections, int TotalRows)> ParseAsync(
        Stream content, ParseContext context, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(content);
        var header = await reader.ReadLineAsync(cancellationToken);
        var columnIndex = MapHeader(header);

        var rows = new SimpleList<HistoricalGradeRow>();
        var rejections = new SimpleList<IngestionRejection>();
        var seen = new BinarySearchTree<string, int>();
        var lineNumber = 1;
        var totalRows = 0;

        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            if (++totalRows > MaxRows)
            {
                throw new BusinessRuleException($"El archivo supera el máximo de {MaxRows} registros.");
            }

            var (row, reason) = await ValidateLineAsync(line, lineNumber, columnIndex, context, seen, cancellationToken);
            if (row is not null) rows.Add(row);
            else rejections.Add(new IngestionRejection(lineNumber, reason!, line.Length > 160 ? line[..160] : line));
        }

        if (totalRows == 0)
        {
            throw new BusinessRuleException("El archivo no contiene registros.");
        }

        return (rows, rejections, totalRows);
    }

    private static int[] MapHeader(string? header)
    {
        if (string.IsNullOrWhiteSpace(header))
        {
            throw new BusinessRuleException("El archivo está vacío.");
        }

        var names = header.Trim().TrimStart('﻿').Split(',');
        var index = new int[Columns.Length];
        for (var c = 0; c < Columns.Length; c++)
        {
            index[c] = -1;
            for (var n = 0; n < names.Length; n++)
            {
                if (string.Equals(names[n].Trim(), Columns[c], StringComparison.OrdinalIgnoreCase))
                {
                    index[c] = n;
                    break;
                }
            }

            if (index[c] < 0)
            {
                throw new BusinessRuleException($"Falta la columna {Columns[c]} en el encabezado.");
            }
        }

        return index;
    }

    // data quality rules
    private async Task<(HistoricalGradeRow? Row, string? Reason)> ValidateLineAsync(
        string line, int lineNumber, int[] columnIndex, ParseContext context, BinarySearchTree<string, int> seen, CancellationToken cancellationToken)
    {
        var parts = line.Split(',');
        string Field(int column) => columnIndex[column] < parts.Length ? parts[columnIndex[column]].Trim() : string.Empty;

        var maxIndex = 0;
        foreach (var position in columnIndex) maxIndex = Math.Max(maxIndex, position);
        if (parts.Length <= maxIndex) return (null, "Columnas incompletas");

        var carnet = Field(0);
        var careerCode = Field(2).ToUpperInvariant();
        var cycleCode = Field(3);
        var moduleCode = Field(4).ToUpperInvariant();
        var status = Field(6).ToUpperInvariant();

        if (!CarnetPattern().IsMatch(carnet)) return (null, "Carnet inválido");
        if (!int.TryParse(Field(1), out var cohort) || cohort is < 2000 or > 2100) return (null, "Cohorte inválida");
        if (Array.IndexOf(context.CareerCodes, careerCode) < 0) return (null, $"La carrera {careerCode} no existe");
        if (!CyclePattern().IsMatch(cycleCode)) return (null, $"Ciclo {cycleCode} con formato inválido");
        if (int.Parse(cycleCode[..4]) < cohort) return (null, "Ciclo anterior a la cohorte");
        if (!context.Snapshot.ByCode.Contains(moduleCode)) return (null, $"El módulo {moduleCode} no existe en el plan");
        if (!decimal.TryParse(Field(5), NumberStyles.Number, CultureInfo.InvariantCulture, out var grade) || grade is < 0 or > 10)
            return (null, "Nota fuera del rango 0 a 10");
        if (status is not (GradeStatus.Approved or GradeStatus.Failed or GradeStatus.Withdrawn))
            return (null, $"Estado {status} no válido");
        if (await studentDirectory.FindByCarnetAsync(carnet, cancellationToken) is not null)
            return (null, "El carnet pertenece a un estudiante activo del OLTP");

        var key = $"{carnet}|{moduleCode}|{cycleCode}";
        if (seen.TryGet(key, out var firstLine)) return (null, $"Duplicado de la línea {firstLine}");
        seen.Insert(key, lineNumber);

        // r2 normalization
        if (status == GradeStatus.Withdrawn) grade = 0;
        else status = grade >= context.MinimumGrade ? GradeStatus.Approved : GradeStatus.Failed;

        return (new HistoricalGradeRow(lineNumber, carnet, cohort, careerCode, cycleCode, moduleCode, Math.Round(grade, 2), status), null);
    }

    private static IngestionSummary ToSummary(IngestionLog log, bool includeRejections = true)
    {
        var rejections = includeRejections && !string.IsNullOrEmpty(log.RejectionsJson)
            ? JsonSerializer.Deserialize<IngestionRejection[]>(log.RejectionsJson) ?? []
            : [];
        return new IngestionSummary(log.Id, log.FileName, log.Username, log.CreatedAt, log.TotalRows, log.LoadedRows,
            log.RejectedRows, log.TotalFacts, log.Milliseconds, rejections);
    }

    private static IngestionRejection[] Slice(SimpleList<IngestionRejection> source, int count)
    {
        var result = new IngestionRejection[count];
        for (var i = 0; i < count; i++) result[i] = source[i];
        return result;
    }

    private static string SanitizeFileName(string fileName)
    {
        var name = Path.GetFileName(fileName);
        return string.IsNullOrWhiteSpace(name) ? "archivo.csv" : name.Length > 200 ? name[..200] : name;
    }

    [GeneratedRegex(@"^[0-9A-Za-z]{4,10}$")]
    private static partial Regex CarnetPattern();

    [GeneratedRegex(@"^\d{4}-0[12]$")]
    private static partial Regex CyclePattern();
}
