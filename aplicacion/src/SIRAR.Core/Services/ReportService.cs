using SIRAR.Core.Abstractions;
using SIRAR.Core.Enums;
using SIRAR.Core.Exceptions;
using SIRAR.Core.Models;
using SIRAR.Core.Structures;

namespace SIRAR.Core.Services;

// gathers report data; rendering is delegated to the pdf renderer
public sealed class ReportService(
    IAnalyticsRepository analyticsRepository,
    IActivityRepository activityRepository,
    AlertService alertService,
    AcademicPathService academicPathService,
    IngestionService ingestionService,
    IPdfReportRenderer renderer)
{
    public async Task<ReportFile> IndicatorsAsync(string generatedBy, IndicatorSection section = IndicatorSection.All, CancellationToken cancellationToken = default)
    {
        var (title, subtitle, slug) = section switch
        {
            IndicatorSection.Approval => ("Tasa de aprobación por módulo", "Indicadores del Data Warehouse · inscripciones aprobadas sobre el total", "aprobacion-por-modulo"),
            IndicatorSection.Cohorts => ("Evolución del promedio por cohorte", "Indicadores del Data Warehouse · nota final promedio por ciclo", "promedio-por-cohorte"),
            IndicatorSection.Bottlenecks => ("Módulos cuello de botella", "Indicadores del Data Warehouse · reprobación combinada con dependientes", "cuellos-de-botella"),
            IndicatorSection.Activity => ("Actividad en el aula virtual", "Agregación MongoDB por módulo", "actividad-por-modulo"),
            _ => ("Indicadores del Data Warehouse", "Rendimiento académico por módulo, cohorte y cuellos de botella", "indicadores-dw")
        };

        bool Includes(IndicatorSection part) => section == IndicatorSection.All || section == part;

        var report = new IndicatorsReport(
            Meta(title, subtitle, generatedBy),
            section,
            await analyticsRepository.GetKpisAsync(cancellationToken),
            Includes(IndicatorSection.Approval) ? await analyticsRepository.GetApprovalRatesAsync(cancellationToken) : [],
            Includes(IndicatorSection.Cohorts) ? await analyticsRepository.GetCohortAveragesAsync(cancellationToken) : [],
            Includes(IndicatorSection.Bottlenecks) ? await analyticsRepository.GetBottlenecksAsync(0, 3, cancellationToken) : [],
            Includes(IndicatorSection.Activity) ? await SafeModuleActivityAsync(cancellationToken) : []);
        return File(slug, renderer.Render(report));
    }

    public async Task<ReportFile> StudentRecordAsync(string carnet, string generatedBy, CancellationToken cancellationToken = default)
    {
        var map = await academicPathService.GetCurriculumMapAsync(carnet, cancellationToken);
        var history = (await academicPathService.GetHistoryAsync(carnet, cancellationToken)).ToArray();
        var alerts = await alertService.GetByStudentAsync(map.Progress.StudentId, cancellationToken);
        var risk = RiskLevel.Low;
        foreach (var alert in alerts)
        {
            if (alert.Status == AlertStatus.Pending)
            {
                risk = alert.RiskLevel;
                break;
            }
        }

        var report = new StudentRecordReport(
            Meta("Expediente académico", $"{map.Progress.FullName} · Carnet {map.Progress.Carnet}", generatedBy),
            map, history, alerts, risk);
        return File($"expediente-{map.Progress.Carnet}", renderer.Render(report));
    }

    public async Task<ReportFile> AlertsAsync(string generatedBy, CancellationToken cancellationToken = default)
    {
        var queue = await alertService.GetQueueAsync(cancellationToken);
        var attended = await alertService.GetAsync("atendida", cancellationToken);
        var recent = new AlertView[Math.Min(25, attended.Length)];
        Array.Copy(attended, recent, recent.Length);

        var report = new AlertsReport(
            Meta("Alertas de rezago", "Cola de atención y seguimiento de coordinación", generatedBy),
            await analyticsRepository.GetKpisAsync(cancellationToken),
            queue,
            recent);
        return File("alertas", renderer.Render(report));
    }

    public async Task<ReportFile> IngestionAsync(int id, string generatedBy, CancellationToken cancellationToken = default)
    {
        var summary = await ingestionService.GetAsync(id, cancellationToken)
            ?? throw new NotFoundException($"La carga {id} no existe.");
        var report = new IngestionReport(
            Meta("Comprobante de ingesta", $"Notas históricas · {summary.FileName}", generatedBy),
            summary);
        return File($"ingesta-{id}", renderer.Render(report));
    }

    public Task<ReportFile> BenchmarkAsync(string generatedBy, CancellationToken cancellationToken = default)
    {
        var rows = BenchmarkRunner.Run(BenchmarkRunner.DefaultSizes).ToArray();
        var report = new BenchmarkReport(
            Meta("Benchmark de ordenamiento y búsqueda", "Biblioteca propia SIRAR · B7", generatedBy),
            rows);
        return Task.FromResult(File("benchmark-b7", renderer.Render(report)));
    }

    private async Task<ModuleActivity[]> SafeModuleActivityAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await activityRepository.GetModuleActivityAsync(cancellationToken);
        }
        catch (Exception)
        {
            // nosql unavailable: report without activity section
            return [];
        }
    }

    private static ReportMeta Meta(string title, string subtitle, string generatedBy) =>
        new(title, subtitle, DateTime.Now, generatedBy);

    private static ReportFile File(string name, byte[] content) =>
        new($"sirar-{name}-{DateTime.Now:yyyyMMdd-HHmm}.pdf", content);
}
