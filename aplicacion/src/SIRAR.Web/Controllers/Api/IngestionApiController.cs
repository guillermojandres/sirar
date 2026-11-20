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
    /// <summary>Uploads a historical grades CSV, validates it and loads valid rows into the dw.</summary>
    [HttpPost]
    [RequestSizeLimit(IngestionController.MaxFileBytes)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<IngestionSummary>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<IngestionSummary>> Upload(IFormFile? archivo, CancellationToken cancellationToken)
    {
        var error = IngestionController.ValidateFile(archivo);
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
}
