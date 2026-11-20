using System.Globalization;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SIRAR.Core.Models;

namespace SIRAR.Infrastructure.Reports;

// sirar design system palette (light theme) for printed reports
internal static class ReportTheme
{
    public const string FontFamily = "Saira";
    public const string Primary = "#c9902b";
    public const string PrimarySoft = "#f7ecd9";
    public const string BrandInk = "#8a5f14";
    public const string Accent = "#aa3824";
    public const string AccentSoft = "#f6e3df";
    public const string Text = "#333333";
    public const string Muted = "#777777";
    public const string Surface = "#e7e6e6";
    public const string SurfaceRaised = "#f5f4f4";
    public const string Border = "#d0d0d0";
    public const string Success = "#2e7d4f";
    public const string SuccessSoft = "#e3f0e8";
    public const string Info = "#2f6aa8";
    public const string InfoSoft = "#e2ebf5";
    public const string Neutral = "#5c5c5c";
    public const string NeutralSoft = "#ececec";

    public static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("es-SV");
}

public sealed record ReportTone(string Foreground, string Background);

internal static class Tones
{
    public static readonly ReportTone Primary = new(ReportTheme.BrandInk, ReportTheme.PrimarySoft);
    public static readonly ReportTone Accent = new(ReportTheme.Accent, ReportTheme.AccentSoft);
    public static readonly ReportTone Success = new(ReportTheme.Success, ReportTheme.SuccessSoft);
    public static readonly ReportTone Info = new(ReportTheme.Info, ReportTheme.InfoSoft);
    public static readonly ReportTone Neutral = new(ReportTheme.Neutral, ReportTheme.NeutralSoft);
}

public sealed record ReportColumn(string Header, float Width, bool AlignRight = false, bool IsConstant = false);

internal static class ReportLayout
{
    private static readonly Lock FontSync = new();
    private static bool fontsRegistered;

    public static void RegisterFonts()
    {
        lock (FontSync)
        {
            if (fontsRegistered) return;
            var assembly = typeof(ReportLayout).Assembly;
            foreach (var resource in assembly.GetManifestResourceNames())
            {
                if (!resource.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase)) continue;
                using var stream = assembly.GetManifestResourceStream(resource)!;
                FontManager.RegisterFontFromStream(stream);
            }

            fontsRegistered = true;
        }
    }

    // page shell shared by every report
    public static byte[] Build(ReportMeta meta, Action<ColumnDescriptor> content) =>
        Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.MarginHorizontal(36);
                page.MarginVertical(30);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(style => style.FontFamily(ReportTheme.FontFamily).FontSize(9.5f).FontColor(ReportTheme.Text));

                page.Header().Element(container => Header(container, meta));
                page.Content().PaddingTop(14).Column(column =>
                {
                    column.Spacing(14);
                    content(column);
                });
                page.Footer().Element(Footer);
            });
        })
        .WithMetadata(new DocumentMetadata { Title = meta.Title, Author = "SIRAR", Subject = meta.Subtitle, Creator = "SIRAR" })
        .GeneratePdf();

    private static void Header(IContainer container, ReportMeta meta)
    {
        container.Column(column =>
        {
            column.Item().Row(row =>
            {
                row.ConstantItem(30).Height(30).Background(ReportTheme.Primary).CornerRadius(6)
                    .AlignCenter().AlignMiddle().Text("S").FontSize(16).Bold().FontColor("#1e1e1e");
                row.ConstantItem(10);
                row.RelativeItem().AlignMiddle().Column(brand =>
                {
                    brand.Item().Text("SIRAR").FontSize(13).Bold().LetterSpacing(0.08f);
                    brand.Item().Text("Escuela de Computación · ITCA-FEPADE").FontSize(7.5f).FontColor(ReportTheme.Muted);
                });
                row.RelativeItem().AlignRight().AlignMiddle().Column(info =>
                {
                    info.Item().AlignRight().Text(meta.GeneratedAt.ToString("dd 'de' MMMM yyyy · HH:mm", ReportTheme.Culture))
                        .FontSize(8).FontColor(ReportTheme.Muted);
                    info.Item().AlignRight().Text(meta.GeneratedBy).FontSize(8).SemiBold().FontColor(ReportTheme.Muted);
                });
            });

            column.Item().PaddingTop(12).Height(2).Background(ReportTheme.Primary);
            column.Item().PaddingTop(12).Text(meta.Title).FontSize(20).Bold();
            column.Item().Text(meta.Subtitle).FontSize(10).FontColor(ReportTheme.Muted);
        });
    }

    private static void Footer(IContainer container)
    {
        container.BorderTop(0.6f).BorderColor(ReportTheme.Border).PaddingTop(6).Row(row =>
        {
            row.RelativeItem().Text("Sistema de Ruta Académica y Alerta de Rezago").FontSize(7.5f).FontColor(ReportTheme.Muted);
            row.RelativeItem().AlignRight().Text(text =>
            {
                text.DefaultTextStyle(style => style.FontSize(7.5f).FontColor(ReportTheme.Muted));
                text.Span("Página ");
                text.CurrentPageNumber().SemiBold();
                text.Span(" de ");
                text.TotalPages();
            });
        });
    }

    public static void Section(this ColumnDescriptor column, string title, string? caption, Action<IContainer> body)
    {
        column.Item().Column(section =>
        {
            section.Item().Text(title).FontSize(12.5f).SemiBold();
            if (caption is not null)
            {
                section.Item().PaddingBottom(2).Text(caption).FontSize(8.5f).FontColor(ReportTheme.Muted);
            }

            section.Item().PaddingTop(6).Element(body);
        });
    }

    public static void KpiRow(this ColumnDescriptor column, params (string Label, string Value, ReportTone Tone)[] kpis)
    {
        column.Item().Row(row =>
        {
            row.Spacing(8);
            foreach (var (label, value, tone) in kpis)
            {
                row.RelativeItem().Border(0.6f).BorderColor(ReportTheme.Border).CornerRadius(8).Padding(10).Column(card =>
                {
                    card.Item().Height(3).Width(22).Background(tone.Foreground).CornerRadius(2);
                    card.Item().PaddingTop(6).Text(label).FontSize(8).FontColor(ReportTheme.Muted);
                    card.Item().Text(value).FontSize(16).Bold().FontColor(ReportTheme.Text);
                });
            }
        });
    }

    // generic table with sticky header, zebra rows and right aligned numbers
    public static void DataTable<T>(this IContainer container, ReportColumn[] columns, IReadOnlyList<T> rows, Action<TableCellWriter, T> writeRow)
    {
        container.Border(0.6f).BorderColor(ReportTheme.Border).CornerRadius(8).Table(table =>
        {
            table.ColumnsDefinition(definition =>
            {
                foreach (var column in columns)
                {
                    if (column.IsConstant) definition.ConstantColumn(column.Width);
                    else definition.RelativeColumn(column.Width);
                }
            });

            table.Header(header =>
            {
                foreach (var column in columns)
                {
                    var cell = header.Cell().Background(ReportTheme.Surface).PaddingVertical(6).PaddingHorizontal(7);
                    (column.AlignRight ? cell.AlignRight() : cell).Text(column.Header).FontSize(8).SemiBold();
                }
            });

            for (var i = 0; i < rows.Count; i++)
            {
                var writer = new TableCellWriter(table, columns, i % 2 == 1);
                writeRow(writer, rows[i]);
            }

            if (rows.Count == 0)
            {
                table.Cell().ColumnSpan((uint)columns.Length).Padding(12).AlignCenter()
                    .Text("Sin registros").FontSize(9).FontColor(ReportTheme.Muted);
            }
        });
    }

    public static void Bar(this IContainer container, double ratio, string color)
    {
        var value = (float)Math.Clamp(ratio, 0, 1);
        container.AlignMiddle().Height(6).Row(row =>
        {
            if (value > 0) row.RelativeItem(value).Background(color).CornerRadius(3);
            if (value < 1) row.RelativeItem(1 - value).Background(ReportTheme.NeutralSoft).CornerRadius(3);
        });
    }

    public static void Chip(this IContainer container, string text, ReportTone tone)
    {
        container.AlignLeft().AlignMiddle().Background(tone.Background).CornerRadius(8).PaddingVertical(1.5f).PaddingHorizontal(6)
            .Text(text).FontSize(7.5f).SemiBold().FontColor(tone.Foreground);
    }

    public static string Number(decimal value, string format = "0.##") => value.ToString(format, ReportTheme.Culture);

    public static string Number(int value) => value.ToString("N0", ReportTheme.Culture);
}

public sealed class TableCellWriter(TableDescriptor table, ReportColumn[] columns, bool isAlternate)
{
    private int index;

    private IContainer Next()
    {
        var column = columns[index++ % columns.Length];
        var cell = table.Cell().Background(isAlternate ? ReportTheme.SurfaceRaised : Colors.White)
            .BorderTop(0.4f).BorderColor(ReportTheme.Border).PaddingVertical(5).PaddingHorizontal(7).AlignMiddle();
        return column.AlignRight ? cell.AlignRight() : cell;
    }

    public TableCellWriter Text(string? value, bool bold = false, bool muted = false, float size = 8.5f)
    {
        var text = Next().Text(value ?? "—").FontSize(size);
        if (bold) text.SemiBold();
        if (muted) text.FontColor(ReportTheme.Muted);
        return this;
    }

    public TableCellWriter Mono(string value)
    {
        Next().Text(value).FontSize(8).SemiBold().FontColor(ReportTheme.Neutral).LetterSpacing(0.03f);
        return this;
    }

    public TableCellWriter Cell(Action<IContainer> compose)
    {
        compose(Next());
        return this;
    }
}
