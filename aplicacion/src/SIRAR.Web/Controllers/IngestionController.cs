using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIRAR.Core.Exceptions;
using SIRAR.Core.Services;
using SIRAR.Web.Security;
using SIRAR.Web.ViewModels;

namespace SIRAR.Web.Controllers;

[Route("coordinacion/ingesta")]
[Authorize(Policy = Policies.Staff)]
public sealed class IngestionController(IngestionService ingestionService) : AppController
{
    public const long MaxFileBytes = 5 * 1024 * 1024;

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(new IngestionIndexViewModel(IngestionService.Template, await ingestionService.GetRecentAsync(20, cancellationToken)));

    [HttpPost("")]
    [RequestSizeLimit(MaxFileBytes)]
    public async Task<IActionResult> Upload(IFormFile? file, CancellationToken cancellationToken)
    {
        var error = ValidateFile(file);
        if (error is not null)
        {
            TempData[ErrorKey] = error;
            return RedirectToAction(nameof(Index));
        }

        try
        {
            await using var stream = file!.OpenReadStream();
            var summary = await ingestionService.IngestAsync(file.FileName, stream, User.Identity?.Name, cancellationToken);
            TempData[SuccessKey] = $"{summary.LoadedRows} registros cargados al Data Warehouse · {summary.RejectedRows} rechazados.";
            return RedirectToAction(nameof(Detail), new { id = summary.Id });
        }
        catch (BusinessRuleException exception)
        {
            TempData[ErrorKey] = exception.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Detail(int id, CancellationToken cancellationToken)
    {
        var summary = await ingestionService.GetAsync(id, cancellationToken);
        return summary is null ? NotFound() : View(summary);
    }

    [HttpGet("plantilla")]
    public IActionResult Template()
    {
        var template = IngestionService.Template;
        var builder = new StringBuilder().AppendLine(string.Join(',', template.Columns.Select(c => c.Name)));
        foreach (var row in template.SampleRows) builder.AppendLine(string.Join(',', row));
        return File(Encoding.UTF8.GetBytes(builder.ToString()), "text/csv", template.FileName);
    }

    public static string? ValidateFile(IFormFile? file)
    {
        if (file is null || file.Length == 0) return "Seleccione un archivo CSV con registros.";
        if (file.Length > MaxFileBytes) return "El archivo supera el máximo de 5 MB.";
        return Path.GetExtension(file.FileName).Equals(".csv", StringComparison.OrdinalIgnoreCase)
            ? null
            : "El archivo debe tener extensión .csv.";
    }
}
