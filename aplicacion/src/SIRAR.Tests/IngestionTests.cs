using System.Text;
using SIRAR.Core.Abstractions;
using SIRAR.Core.Entities;
using SIRAR.Core.Exceptions;
using SIRAR.Core.Models;
using SIRAR.Core.Services;

namespace SIRAR.Tests;

public class IngestionTests
{
    private sealed class CapturingLoader : IHistoricalGradeLoader
    {
        public HistoricalGradeRow[] Rows { get; private set; } = [];

        public Task<HistoricalLoadResult> LoadAsync(HistoricalGradeRow[] rows, CancellationToken cancellationToken = default)
        {
            Rows = rows;
            return Task.FromResult(new HistoricalLoadResult(rows.Length, 1000 + rows.Length));
        }
    }

    private sealed class MemoryIngestionRepository : IIngestionRepository
    {
        private readonly List<IngestionLog> logs = [];

        public Task<int> AddAsync(IngestionLog log, CancellationToken cancellationToken = default)
        {
            log.Id = logs.Count + 1;
            logs.Add(log);
            return Task.FromResult(log.Id);
        }

        public Task<IngestionLog?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult(logs.FirstOrDefault(l => l.Id == id));

        public Task<IngestionLog[]> GetRecentAsync(int take, CancellationToken cancellationToken = default) =>
            Task.FromResult(logs.Take(take).ToArray());
    }

    private static (IngestionService Service, CapturingLoader Loader) Build()
    {
        var curriculum = new FakeCurriculum();
        var graph = new CurriculumGraphService(curriculum, new CurriculumGraphCache());
        var parameters = new ParameterService(new FakeParameters());
        var directory = new StudentDirectoryService(new FakeStudents(), new StudentIndex());
        var loader = new CapturingLoader();
        return (new IngestionService(curriculum, graph, parameters, directory, loader, new MemoryIngestionRepository()), loader);
    }

    private static MemoryStream Csv(params string[] lines) =>
        new(Encoding.UTF8.GetBytes(string.Join('\n', lines)));

    private const string Header = "carnet_estudiante,cohorte,codigo_carrera,codigo_ciclo,codigo_modulo,nota_final,estado_evaluacion";

    [Fact]
    public async Task Valid_rows_are_loaded_and_status_follows_minimum_grade()
    {
        var (service, loader) = Build();
        var summary = await service.IngestAsync("notas.csv", Csv(
            Header,
            "220001,2022,IDS,2022-01,COIDS0104,8.50,APROBADO",
            "220001,2022,IDS,2022-02,COIDS0604,6.00,APROBADO",
            "220002,2022,IDS,2022-01,COIDS0104,9.10,RETIRADO"), "coordinador");

        Assert.Equal(3, summary.LoadedRows);
        Assert.Equal(0, summary.RejectedRows);
        Assert.Equal("REPROBADO", loader.Rows[1].Status);
        Assert.Equal(0m, loader.Rows[2].Grade);
    }

    [Fact]
    public async Task Quality_rules_reject_invalid_rows()
    {
        var (service, _) = Build();
        var summary = await service.IngestAsync("notas.csv", Csv(
            Header,
            "220001,2022,IDS,2022-01,COIDS0104,8.50,APROBADO",
            "220001,2022,IDS,2022-01,COIDS0104,7.00,APROBADO",
            "220003,2022,IDS,2022-01,XXXX,8.00,APROBADO",
            "220004,2022,IDS,2022-01,COIDS0104,15,APROBADO",
            "220005,2022,ABC,2022-01,COIDS0104,8.00,APROBADO",
            "220006,2022,IDS,22-1,COIDS0104,8.00,APROBADO",
            "240001,2024,IDS,2024-01,COIDS0104,8.00,APROBADO",
            "220007,2022,IDS"), "coordinador");

        Assert.Equal(1, summary.LoadedRows);
        Assert.Equal(7, summary.RejectedRows);
        var reasons = summary.Rejections.Select(r => r.Reason).ToArray();
        Assert.Contains("Duplicado de la línea 2", reasons);
        Assert.Contains("El módulo XXXX no existe en el plan", reasons);
        Assert.Contains("Nota fuera del rango 0 a 10", reasons);
        Assert.Contains("La carrera ABC no existe", reasons);
        Assert.Contains("El carnet pertenece a un estudiante activo del OLTP", reasons);
        Assert.Contains("Columnas incompletas", reasons);
    }

    [Fact]
    public async Task Missing_column_in_header_is_rejected()
    {
        var (service, _) = Build();
        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.IngestAsync("notas.csv", Csv("carnet_estudiante,cohorte", "220001,2022"), "coordinador"));
        Assert.Contains("codigo_carrera", error.Message);
    }
}
