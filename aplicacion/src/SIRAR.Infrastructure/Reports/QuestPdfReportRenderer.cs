using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using SIRAR.Core.Abstractions;
using SIRAR.Core.Enums;
using SIRAR.Core.Models;
using SIRAR.Core.Structures;
using static SIRAR.Infrastructure.Reports.ReportLayout;

namespace SIRAR.Infrastructure.Reports;

public sealed class QuestPdfReportRenderer : IPdfReportRenderer
{
    static QuestPdfReportRenderer()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        RegisterFonts();
    }

    public byte[] Render(IndicatorsReport report) => Build(report.Meta, column =>
    {
        var section = report.Section;
        var kpis = report.Kpis;

        if (section == IndicatorSection.All)
        {
            column.KpiRow(
                ("Estudiantes", Number(kpis.Students), Tones.Info),
                ("Tasa de aprobación", $"{Number(kpis.ApprovalRate, "0.#")}%", Tones.Success),
                ("Hechos en el DW", Number(kpis.Facts), Tones.Primary),
                ("Alertas pendientes", Number(kpis.PendingAlerts), Tones.Accent));
        }

        if (section is IndicatorSection.All or IndicatorSection.Approval) ApprovalSection(column, report, section == IndicatorSection.Approval);
        if (section is IndicatorSection.All or IndicatorSection.Cohorts) CohortSection(column, report.CohortAverages, section == IndicatorSection.Cohorts);
        if (section is IndicatorSection.All or IndicatorSection.Bottlenecks) BottleneckSection(column, report.Bottlenecks, section == IndicatorSection.Bottlenecks);
        if ((section == IndicatorSection.All && report.ModuleActivity.Length > 0) || section == IndicatorSection.Activity)
        {
            ActivitySection(column, report.ModuleActivity, section == IndicatorSection.Activity);
        }
    });

    private static void ApprovalSection(ColumnDescriptor column, IndicatorsReport report, bool standalone)
    {
        var rates = report.ApprovalRates.OrderBy(r => r.ApprovalRate).ToArray();
        if (standalone && rates.Length > 0)
        {
            var total = rates.Sum(r => r.Total);
            var approved = rates.Sum(r => r.Approved);
            column.KpiRow(
                ("Módulos", Number(rates.Length), Tones.Neutral),
                ("Aprobación global", $"{Number(total == 0 ? 0 : approved * 100m / total, "0.#")}%", Tones.Success),
                ("Menor tasa", $"{Number(rates.First().ApprovalRate, "0.#")}%", Tones.Accent),
                ("Mayor tasa", $"{Number(rates.Last().ApprovalRate, "0.#")}%", Tones.Primary));
        }

        column.Section("Tasa de aprobación por módulo", "Inscripciones aprobadas sobre el total, de menor a mayor", body =>
            body.DataTable(
                [new("Código", 62, IsConstant: true), new("Módulo", 3), new("Inscritos", 54, true, true),
                 new("Aprobados", 62, true, true), new("Tasa", 50, true, true), new("", 1.3f)],
                rates,
                (row, rate) => row.Mono(rate.Code).Text(rate.Name).Text(Number(rate.Total)).Text(Number(rate.Approved))
                    .Text($"{Number(rate.ApprovalRate, "0.#")}%", bold: true)
                    .Cell(cell => cell.Bar((double)rate.ApprovalRate / 100, ApprovalColor(rate.ApprovalRate)))));
    }

    private static void CohortSection(ColumnDescriptor column, CohortAverageRow[] rows, bool standalone)
    {
        if (standalone && rows.Length > 0)
        {
            column.KpiRow(
                ("Cohortes", Number(rows.Select(r => r.Cohort).Distinct().Count()), Tones.Info),
                ("Ciclos", Number(rows.Select(r => r.CycleCode).Distinct().Count()), Tones.Neutral),
                ("Promedio general", Number(rows.Sum(r => r.Average * r.Total) / Math.Max(1, rows.Sum(r => r.Total)), "0.00"), Tones.Primary),
                ("Registros", Number(rows.Sum(r => r.Total)), Tones.Success));
        }

        column.Section("Evolución del promedio por cohorte", "Promedio de nota final por ciclo académico, sin retiros", body => body.Column(content =>
        {
            content.Spacing(10);
            if (rows.Length > 0) content.Item().Element(chart => CohortChart(chart, rows));
            content.Item().Element(matrix => CohortMatrix(matrix, rows));
        }));
    }

    private static void BottleneckSection(ColumnDescriptor column, BottleneckRow[] bottlenecks, bool standalone)
    {
        if (standalone && bottlenecks.Length > 0)
        {
            var top = bottlenecks[0];
            column.KpiRow(
                ("Módulos críticos", Number(bottlenecks.Length), Tones.Accent),
                ("Mayor índice", Number(top.Score, "0.00"), Tones.Accent),
                ("Módulo más crítico", top.Code, Tones.Primary),
                ("Bloquea", Number(top.Dependents), Tones.Neutral));
        }

        var maxScore = bottlenecks.Length == 0 ? 1 : (double)bottlenecks.Max(b => b.Score);
        column.Section("Módulos cuello de botella", "Índice = tasa de reprobación × módulos que bloquea en el grafo", body =>
            body.DataTable(
                [new("#", 22, IsConstant: true), new("Código", 62, IsConstant: true), new("Módulo", 3),
                 new("Bloquea", 50, true, true), new("Reprobación", 66, true, true), new("Índice", 1.4f)],
                bottlenecks.Take(standalone ? 30 : 15).Select((b, i) => (Position: i + 1, Row: b)).ToArray(),
                (row, item) => row.Text(item.Position.ToString(), muted: true).Mono(item.Row.Code).Text(item.Row.Name)
                    .Text(Number(item.Row.Dependents)).Text($"{Number(item.Row.FailureRate, "0.#")}%")
                    .Cell(cell => cell.Row(r =>
                    {
                        r.RelativeItem().Element(bar => bar.Bar((double)item.Row.Score / maxScore, ReportTheme.Accent));
                        r.ConstantItem(32).AlignRight().Text(Number(item.Row.Score, "0.00")).FontSize(8).SemiBold();
                    }))));
    }

    private static void ActivitySection(ColumnDescriptor column, ModuleActivity[] activity, bool standalone)
    {
        if (standalone && activity.Length > 0)
        {
            column.KpiRow(
                ("Eventos", Number(activity.Sum(a => a.Events)), Tones.Info),
                ("Minutos", Number(activity.Sum(a => a.Minutes)), Tones.Primary),
                ("Módulos con actividad", Number(activity.Length), Tones.Neutral),
                ("Promedio por sesión", $"{activity.Average(a => a.AverageMinutes):0.#} min", Tones.Success));
        }

        var rows = activity.Take(standalone ? 30 : 12).ToArray();
        var maxEvents = rows.Length == 0 ? 1 : rows.Max(a => a.Events);
        column.Section("Actividad en el aula virtual por módulo", "Agregación MongoDB sobre eventos de acceso, tareas, foros y descargas", body =>
            body.DataTable(
                [new("Módulo", 74, IsConstant: true), new("Eventos", 60, true, true), new("Minutos", 66, true, true),
                 new("Promedio", 62, true, true), new("", 2)],
                rows,
                (row, item) => row.Mono(item.ModuleKey).Text(Number(item.Events), bold: true).Text(Number(item.Minutes))
                    .Text($"{item.AverageMinutes:0.#} min", muted: true)
                    .Cell(cell => cell.Bar((double)item.Events / maxEvents, ReportTheme.Info))));
    }

    // line chart as vector svg; labels are laid out by questpdf to use the embedded font
    private static readonly string[] SeriesColors = ["#2a78d6", "#eb6834", "#1baf7a", "#eda100", "#e87ba4", "#008300", "#6250d6", "#e34948"];

    private static void CohortChart(IContainer container, CohortAverageRow[] rows)
    {
        var cycles = rows.Select(r => r.CycleCode).Distinct().OrderBy(c => c).ToArray();
        var cohorts = rows.Select(r => r.Cohort).Distinct().OrderBy(c => c).ToArray();
        var min = Math.Floor((double)rows.Min(r => r.Average) * 2) / 2 - 0.5;
        var max = Math.Ceiling((double)rows.Max(r => r.Average) * 2) / 2 + 0.5;
        const double width = 520, height = 170;

        double X(int index) => (index + 0.5) * width / cycles.Length;
        double Y(decimal value) => height - ((double)value - min) / (max - min) * height;

        var svg = new System.Text.StringBuilder();
        svg.Append(FormattableString.Invariant($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {width} {height}\">"));
        for (var step = 0; step <= 4; step++)
        {
            var y = height * step / 4;
            svg.Append(FormattableString.Invariant($"<line x1=\"0\" y1=\"{y:0.##}\" x2=\"{width}\" y2=\"{y:0.##}\" stroke=\"{ReportTheme.Border}\" stroke-width=\"0.6\"/>"));
        }

        for (var c = 0; c < cohorts.Length; c++)
        {
            var color = SeriesColors[c % SeriesColors.Length];
            var points = new List<string>();
            for (var i = 0; i < cycles.Length; i++)
            {
                var value = rows.FirstOrDefault(r => r.Cohort == cohorts[c] && r.CycleCode == cycles[i]);
                if (value is null) continue;
                points.Add(FormattableString.Invariant($"{X(i):0.##},{Y(value.Average):0.##}"));
            }

            if (points.Count > 1) svg.Append($"<polyline fill=\"none\" stroke=\"{color}\" stroke-width=\"2\" stroke-linejoin=\"round\" points=\"{string.Join(' ', points)}\"/>");
            foreach (var point in points)
            {
                var xy = point.Split(',');
                svg.Append($"<circle cx=\"{xy[0]}\" cy=\"{xy[1]}\" r=\"3.2\" fill=\"{color}\" stroke=\"#ffffff\" stroke-width=\"1.2\"/>");
            }
        }

        svg.Append("</svg>");

        container.Column(chart =>
        {
            chart.Item().Row(row =>
            {
                row.ConstantItem(26).Column(axis =>
                {
                    axis.Item().Height(56).AlignTop().Text(max.ToString("0.0", ReportTheme.Culture)).FontSize(7).FontColor(ReportTheme.Muted);
                    axis.Item().Height(56).AlignMiddle().Text(((max + min) / 2).ToString("0.0", ReportTheme.Culture)).FontSize(7).FontColor(ReportTheme.Muted);
                    axis.Item().Height(56).AlignBottom().Text(min.ToString("0.0", ReportTheme.Culture)).FontSize(7).FontColor(ReportTheme.Muted);
                });
                row.RelativeItem().Height(168).Svg(svg.ToString()).FitArea();
            });
            chart.Item().PaddingLeft(26).Row(labels =>
            {
                foreach (var cycle in cycles) labels.RelativeItem().AlignCenter().Text(cycle).FontSize(7).FontColor(ReportTheme.Muted);
            });
            chart.Item().PaddingTop(6).PaddingLeft(26).Row(legend =>
            {
                legend.Spacing(12);
                for (var c = 0; c < cohorts.Length; c++)
                {
                    var color = SeriesColors[c % SeriesColors.Length];
                    legend.AutoItem().Row(item =>
                    {
                        item.ConstantItem(10).AlignMiddle().Height(3).Background(color);
                        item.ConstantItem(4);
                        item.AutoItem().Text($"Cohorte {cohorts[c]}").FontSize(8).FontColor(ReportTheme.Text);
                    });
                }
            });
        });
    }

    public byte[] Render(StudentRecordReport report) => Build(report.Meta, column =>
    {
        var progress = report.Map.Progress;
        column.KpiRow(
            ("Avance de carrera", $"{Number(progress.CareerProgress, "0.#")}%", Tones.Primary),
            ("Avance esperado", $"{Number(progress.ExpectedProgress, "0.#")}%", progress.ExpectedProgress < 70 ? Tones.Accent : Tones.Success),
            ("Promedio", progress.Average.HasValue ? Number(progress.Average.Value, "0.00") : "—", Tones.Info),
            ("Ruta crítica", $"{progress.CriticalPath.Length} ciclos", Tones.Neutral));

        column.Item().Border(0.6f).BorderColor(ReportTheme.Border).CornerRadius(8).Padding(10).Row(row =>
        {
            Field(row, "Cohorte", progress.Cohort.ToString());
            Field(row, "Ciclo del plan", progress.CurrentCycle.ToString());
            Field(row, "Módulos aprobados", $"{progress.ApprovedModules} de {progress.TotalModules}");
            Field(row, "Unidades valorativas", Number(progress.ApprovedCredits));
            row.RelativeItem().Column(field =>
            {
                field.Item().Text("Nivel de riesgo").FontSize(7.5f).FontColor(ReportTheme.Muted);
                field.Item().PaddingTop(2).Element(chip => chip.Chip(RiskLabel(report.RiskLevel), RiskTone(report.RiskLevel)));
            });
        });

        if (progress.CriticalPath.Length > 0)
        {
            column.Section("Ruta crítica pendiente", "Cadena más larga de módulos pendientes encadenados por prerrequisitos", body =>
                body.Background(ReportTheme.SurfaceRaised).CornerRadius(8).Padding(10)
                    .Text(string.Join("  →  ", progress.CriticalPath.Modules)).FontSize(9).SemiBold().FontColor(ReportTheme.BrandInk));
        }

        column.Section("Malla curricular", "Estado de cada módulo según calificaciones y prerrequisitos", body =>
            body.DataTable(
                [new("Ciclo", 34, IsConstant: true), new("Código", 62, IsConstant: true), new("Módulo", 3),
                 new("UV", 28, true, true), new("Estado", 72, IsConstant: true), new("Nota", 46, true, true)],
                report.Map.Modules,
                (row, module) => row.Text(module.SuggestedCycle.ToString(), muted: true).Mono(module.Code).Text(module.Name)
                    .Text(module.Credits.ToString()).Cell(cell => cell.Chip(StateLabel(module.State), StateTone(module.State)))
                    .Text(module.LastGrade.HasValue ? Number(module.LastGrade.Value, "0.00") : "—")));

        column.Section("Historial académico", "Inscripciones ordenadas por ciclo académico", body =>
            body.DataTable(
                [new("Ciclo", 52, IsConstant: true), new("Código", 62, IsConstant: true), new("Módulo", 3),
                 new("UV", 28, true, true), new("Nota", 46, true, true), new("Estado", 72, IsConstant: true)],
                report.History,
                (row, record) => row.Text(record.CycleCode, muted: true).Mono(record.ModuleCode).Text(record.ModuleName)
                    .Text(record.Credits.ToString()).Text(record.FinalGrade.HasValue ? Number(record.FinalGrade.Value, "0.00") : "—", bold: true)
                    .Cell(cell => cell.Chip(GradeLabel(record.Status), GradeTone(record.Status)))));

        if (report.Alerts.Length > 0)
        {
            column.Section("Alertas de rezago", null, body => AlertTable(body, report.Alerts, includeStudent: false));
        }
    });

    public byte[] Render(AlertsReport report) => Build(report.Meta, column =>
    {
        var high = report.Queue.Count(a => a.RiskLevel == RiskLevel.High);
        column.KpiRow(
            ("En cola", Number(report.Queue.Length), Tones.Primary),
            ("Riesgo alto", Number(high), Tones.Accent),
            ("Riesgo medio", Number(report.Queue.Length - high), Tones.Info),
            ("Estudiantes", Number(report.Kpis.Students), Tones.Neutral));

        column.Section("Cola de atención", "Orden FIFO priorizado por nivel de riesgo", body => AlertTable(body, report.Queue, includeStudent: true));

        column.Section("Atendidas recientemente", null, body =>
            body.DataTable(
                [new("Estudiante", 2), new("Carnet", 52, IsConstant: true), new("Atendida", 84, IsConstant: true), new("Observación", 3)],
                report.Attended,
                (row, alert) => row.Text(alert.StudentName, bold: true).Mono(alert.Carnet)
                    .Text(alert.AttendedAt?.ToString("dd/MM/yyyy HH:mm") ?? "—", muted: true).Text(alert.Notes ?? "—")));
    });

    public byte[] Render(IngestionReport report) => Build(report.Meta, column =>
    {
        var summary = report.Summary;
        column.KpiRow(
            ("Registros", Number(summary.TotalRows), Tones.Neutral),
            ("Cargados", Number(summary.LoadedRows), Tones.Success),
            ("Rechazados", Number(summary.RejectedRows), summary.RejectedRows > 0 ? Tones.Accent : Tones.Success),
            ("Hechos en el DW", Number(summary.TotalFacts), Tones.Primary));

        column.Item().Border(0.6f).BorderColor(ReportTheme.Border).CornerRadius(8).Padding(10).Row(row =>
        {
            Field(row, "Archivo", summary.FileName);
            Field(row, "Usuario", summary.Username ?? "—");
            Field(row, "Fecha", summary.CreatedAt.ToString("dd/MM/yyyy HH:mm"));
            Field(row, "Duración", $"{Number(summary.Milliseconds)} ms");
        });

        if (summary.RejectedRows == 0)
        {
            column.Item().Background(ReportTheme.SuccessSoft).CornerRadius(8).Padding(12).Row(row =>
            {
                row.ConstantItem(6).Background(ReportTheme.Success).CornerRadius(3);
                row.ConstantItem(10);
                row.RelativeItem().Column(note =>
                {
                    note.Item().Text("Carga sin rechazos").FontSize(11).SemiBold().FontColor(ReportTheme.Success);
                    note.Item().Text("Todos los registros superaron las reglas de calidad: formato, rangos, integridad referencial, duplicados y traslape con el OLTP.")
                        .FontSize(8.5f).FontColor(ReportTheme.Text);
                });
            });
            return;
        }

        column.Section("Registros rechazados", "Reglas de calidad: formato, rangos, integridad referencial y duplicados", body =>
            body.DataTable(
                [new("Línea", 46, true, true), new("Motivo", 2), new("Contenido", 3)],
                summary.Rejections,
                (row, rejection) => row.Text(rejection.Line.ToString(), muted: true).Text(rejection.Reason, bold: true)
                    .Cell(cell => cell.Text(rejection.Content).FontSize(7.5f).FontColor(ReportTheme.Neutral))));
    });

    public byte[] Render(BenchmarkReport report) => Build(report.Meta, column =>
    {
        var sizes = report.Rows.Select(r => r.Size).Distinct().OrderBy(s => s).ToArray();
        var algorithms = report.Rows.Select(r => r.Algorithm).Distinct().ToArray();
        double Time(string algorithm, int size) => report.Rows.First(r => r.Algorithm == algorithm && r.Size == size).Milliseconds;

        var columns = new List<ReportColumn> { new("Algoritmo", 2.2f), new("Complejidad", 1.1f) };
        columns.AddRange(sizes.Select(size => new ReportColumn($"n = {Number(size)}", 1, true)));
        column.Section("Tiempos medidos en milisegundos", "Mediana de 5 repeticiones sobre la biblioteca propia", body =>
            body.DataTable(columns.ToArray(), algorithms, (row, algorithm) =>
            {
                row.Text(algorithm, bold: true).Mono(report.Rows.First(r => r.Algorithm == algorithm).Complexity);
                foreach (var size in sizes) row.Text(Time(algorithm, size).ToString("0.###", ReportTheme.Culture));
            }));

        var largest = sizes.Last();
        var maxLog = Math.Log10(algorithms.Max(a => Time(a, largest)) + 1);
        column.Section($"Comparativo con n = {Number(largest)}", "Escala logarítmica", body => body.Column(chart =>
        {
            chart.Spacing(6);
            foreach (var algorithm in algorithms)
            {
                var time = Time(algorithm, largest);
                chart.Item().Row(row =>
                {
                    row.ConstantItem(150).Text(algorithm).FontSize(8.5f);
                    row.RelativeItem().Element(bar => bar.Bar(Math.Log10(time + 1) / maxLog, ReportTheme.Primary));
                    row.ConstantItem(70).AlignRight().Text($"{time.ToString("0.###", ReportTheme.Culture)} ms").FontSize(8.5f).SemiBold();
                });
            }
        }));

        if (sizes.Length >= 3)
        {
            column.Section("Crecimiento observado frente al teórico", "Factor de aumento del tiempo al crecer n", body =>
                body.DataTable(
                    [new("Algoritmo", 2.2f), new("Complejidad", 1.1f),
                     new($"{Number(sizes[0])} → {Number(sizes[1])}", 1, true), new("Teórico", 0.8f, true),
                     new($"{Number(sizes[1])} → {Number(sizes[2])}", 1, true), new("Teórico", 0.8f, true)],
                    algorithms,
                    (row, algorithm) =>
                    {
                        var complexity = report.Rows.First(r => r.Algorithm == algorithm).Complexity;
                        row.Text(algorithm, bold: true).Mono(complexity)
                            .Text($"×{Time(algorithm, sizes[1]) / Math.Max(Time(algorithm, sizes[0]), 0.001):0.0}", bold: true)
                            .Text($"×{TheoreticalGrowth(complexity, sizes[0], sizes[1]):0.0}", muted: true)
                            .Text($"×{Time(algorithm, sizes[2]) / Math.Max(Time(algorithm, sizes[1]), 0.001):0.0}", bold: true)
                            .Text($"×{TheoreticalGrowth(complexity, sizes[1], sizes[2]):0.0}", muted: true);
                    }));
        }
    });

    private static double TheoreticalGrowth(string complexity, int from, int to)
    {
        double Cost(int n) => complexity switch
        {
            "O(n²)" => (double)n * n,
            "O(n log n)" => n * Math.Log2(n),
            "O(log n)" => Math.Log2(n),
            _ => n
        };
        return Cost(to) / Cost(from);
    }

    private static void CohortMatrix(IContainer container, CohortAverageRow[] rows)
    {
        var cycles = rows.Select(r => r.CycleCode).Distinct().OrderBy(c => c).ToArray();
        var cohorts = rows.Select(r => r.Cohort).Distinct().OrderBy(c => c).ToArray();
        var columns = new List<ReportColumn> { new("Cohorte", 50, IsConstant: true) };
        columns.AddRange(cycles.Select(cycle => new ReportColumn(cycle, 1, true)));

        container.DataTable(columns.ToArray(), cohorts, (row, cohort) =>
        {
            row.Text(cohort.ToString(), bold: true);
            foreach (var cycle in cycles)
            {
                var value = rows.FirstOrDefault(r => r.Cohort == cohort && r.CycleCode == cycle);
                row.Text(value is null ? "" : Number(value.Average, "0.00"));
            }
        });
    }

    private static void AlertTable(IContainer container, AlertView[] alerts, bool includeStudent)
    {
        var columns = includeStudent
            ? new ReportColumn[] { new("#", 22, IsConstant: true), new("Estudiante", 1.6f), new("Reglas", 1.3f), new("Riesgo", 50, IsConstant: true), new("Detalle", 3) }
            : [new("Fecha", 64, IsConstant: true), new("Reglas", 1.3f), new("Riesgo", 50, IsConstant: true), new("Estado", 58, IsConstant: true), new("Detalle", 3)];

        container.DataTable(columns, alerts.Select((a, i) => (Position: i + 1, Alert: a)).ToArray(), (row, item) =>
        {
            var alert = item.Alert;
            if (includeStudent)
            {
                row.Text(item.Position.ToString(), muted: true)
                    .Cell(cell => cell.Column(student =>
                    {
                        student.Item().Text(alert.StudentName).FontSize(8.5f).SemiBold();
                        student.Item().Text($"{alert.Carnet} · Cohorte {alert.Cohort}").FontSize(7.5f).FontColor(ReportTheme.Muted);
                    }));
            }
            else
            {
                row.Text(alert.CreatedAt?.ToString("dd/MM/yyyy") ?? "—", muted: true);
            }

            row.Text(string.Join(" · ", alert.AlertType.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(RuleLabel)), size: 8)
                .Cell(cell => cell.Chip(RiskLabel(alert.RiskLevel), RiskTone(alert.RiskLevel)));
            if (!includeStudent) row.Text(alert.Status == AlertStatus.Pending ? "Pendiente" : "Atendida", muted: true);
            row.Cell(cell => cell.Text((alert.Detail ?? string.Empty).Replace(" | ", "\n")).FontSize(7.5f).FontColor(ReportTheme.Neutral));
        });
    }

    private static void Field(RowDescriptor row, string label, string value) =>
        row.RelativeItem().Column(field =>
        {
            field.Item().Text(label).FontSize(7.5f).FontColor(ReportTheme.Muted);
            field.Item().Text(value).FontSize(9.5f).SemiBold();
        });

    private static string ApprovalColor(decimal rate) =>
        rate >= 75 ? ReportTheme.Success : rate >= 60 ? ReportTheme.Primary : ReportTheme.Accent;

    private static string StateLabel(ModuleState state) => state switch
    {
        ModuleState.Approved => "Aprobado",
        ModuleState.InProgress => "Cursando",
        ModuleState.Pending => "Pendiente",
        ModuleState.Available => "Disponible",
        _ => "Bloqueado"
    };

    private static ReportTone StateTone(ModuleState state) => state switch
    {
        ModuleState.Approved => Tones.Success,
        ModuleState.InProgress => Tones.Info,
        ModuleState.Pending => Tones.Accent,
        ModuleState.Available => Tones.Primary,
        _ => Tones.Neutral
    };

    private static string GradeLabel(string status) => status switch
    {
        GradeStatus.Approved => "Aprobado",
        GradeStatus.Failed => "Reprobado",
        GradeStatus.InProgress => "Cursando",
        _ => "Retirado"
    };

    private static ReportTone GradeTone(string status) => status switch
    {
        GradeStatus.Approved => Tones.Success,
        GradeStatus.Failed => Tones.Accent,
        GradeStatus.InProgress => Tones.Info,
        _ => Tones.Neutral
    };

    private static string RiskLabel(string level) => level switch
    {
        RiskLevel.High => "Alto",
        RiskLevel.Medium => "Medio",
        _ => "Bajo"
    };

    private static ReportTone RiskTone(string level) => level switch
    {
        RiskLevel.High => Tones.Accent,
        RiskLevel.Medium => Tones.Primary,
        _ => Tones.Success
    };

    private static string RuleLabel(string rule) => rule.Trim() switch
    {
        AlertRules.Blocking => "R4 Bloqueo",
        AlertRules.Progress => "R5 Avance",
        AlertRules.Activity => "R6 Actividad",
        var other => other
    };
}
