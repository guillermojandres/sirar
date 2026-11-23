using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIRAR.Core.Models;
using SIRAR.Core.Services;
using SIRAR.Web.Security;

namespace SIRAR.Web.Controllers.Api;

[Route("api/ingesta")]
[Authorize(Policy = Policies.Staff)]
public sealed class IngestionApiController(IngestionService ingestionService) : ApiControllerBase
{
    public const long MaxFileBytes = 5 * 1024 * 1024;

    /// <summary>Uploads a historical grades CSV, validates it and loads valid rows into the dw.</summary>
    [HttpPost]
    [RequestSizeLimit(MaxFileBytes)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<IngestionSummary>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<IngestionSummary>> Upload(IFormFile? archivo, CancellationToken cancellationToken)
    {
        var error = ValidateFile(archivo);
        if (error is not null)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Archivo inválido", detail: error);
        }

        await using var stream = archivo!.OpenReadStream();
        var summary = await ingestionService.IngestAsync(archivo.FileName, stream, User.Identity?.Name, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = summary.Id }, summary);
    }

    /// <summary>Recent uploads.</summary>
    [HttpGet]
    public async Task<ActionResult<IngestionSummary[]>> GetRecent(CancellationToken cancellationToken) =>
        await ingestionService.GetRecentAsync(20, cancellationToken);

    /// <summary>Upload detail with rejected rows.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<IngestionSummary>> GetById(int id, CancellationToken cancellationToken)
    {
        var summary = await ingestionService.GetAsync(id, cancellationToken);
        return summary is null ? NotFound() : summary;
    }

    /// <summary>CSV template with the expected columns.</summary>
    [HttpGet("plantilla")]
    [Produces("text/csv")]
    public IActionResult Template()
    {
        var template = IngestionService.Template;
        var builder = new StringBuilder().AppendLine(string.Join(',', template.Columns.Select(c => c.Name)));
        foreach (var row in template.SampleRows) builder.AppendLine(string.Join(',', row));
        return File(Encoding.UTF8.GetBytes(builder.ToString()), "text/csv", template.FileName);
    }

    private static string? ValidateFile(IFormFile? file)
    {
        if (file is null || file.Length == 0) return "El archivo no contiene datos.";
        if (file.Length > MaxFileBytes) return "El archivo supera el máximo de 5 MB.";
        return Path.GetExtension(file.FileName).Equals(".csv", StringComparison.OrdinalIgnoreCase)
            ? null
            : "El archivo debe tener extensión .csv.";
    }
}
