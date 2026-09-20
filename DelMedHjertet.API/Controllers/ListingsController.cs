using DelMedHjertet.Application.ListingApp;
using DelMedHjertet.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DelMedHjertet.API.Controllers;

[ApiController]
[Route("api/listings")]
public sealed class ListingsController(
    CreateListingHandler createHandler,
    ListListingsHandler listHandler,
    ILogger<ListingsController> logger) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<ListingSummary>>> List(
        [FromQuery] ListingCategory? category, CancellationToken cancellationToken)
    {
        if (category is not null && !Enum.IsDefined(category.Value))
            return BadRequest("Ukendt kategori.");
        return Ok(await listHandler.HandleAsync(category, cancellationToken));
    }

    [HttpPost]
    [Authorize]
    [RequestSizeLimit(16384)]
    public async Task<ActionResult<ListingResult>> Create(
        CreateListingCommand command, CancellationToken cancellationToken)
    {
        // Ejeren kommer altid fra tokenet – aldrig fra request-body'en.
        var identityUserId = User.FindFirst("sub")?.Value ?? "";
        try
        {
            var result = await createHandler.HandleAsync(identityUserId, command, cancellationToken);
            return result.Succeeded ? StatusCode(StatusCodes.Status201Created, result) : BadRequest(result);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Creating a listing failed unexpectedly.");
            return Problem(statusCode: StatusCodes.Status500InternalServerError,
                title: "Annoncen kunne ikke oprettes");
        }
    }
}
