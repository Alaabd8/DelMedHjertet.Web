using DelMedHjertet.Application.Listings;
using DelMedHjertet.Domain.Listings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.JsonWebTokens;

namespace DelMedHjertet.API.Listings;

[ApiController]
[Route("api/listings")]
[Authorize]
public class ListingsController(
    CreateListingCommandHandler createListing,
    GetListingQueryHandler getListing,
    ListActiveListingsQueryHandler listActive,
    EditListingCommandHandler editListing,
    DeleteListingCommandHandler deleteListing,
    ILogger<ListingsController> logger) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [EnableRateLimiting("public-read")]
    public Task<ActionResult<ListingPage>> List([FromQuery] string? page, CancellationToken cancellationToken) =>
        ListOfType(ListingType.Offer, page, cancellationToken);

    [HttpGet("/api/requests")]
    [AllowAnonymous]
    [EnableRateLimiting("public-read")]
    public Task<ActionResult<ListingPage>> ListRequests([FromQuery] string? page, CancellationToken cancellationToken) =>
        ListOfType(ListingType.Wanted, page, cancellationToken);
    private async Task<ActionResult<ListingPage>> ListOfType(ListingType type, string? page,
        CancellationToken cancellationToken)
    {
        var pageNumber = int.TryParse(page, out var parsed) ? parsed : 1;
        try
        {
            return Ok(await listActive.HandleAsync(type, pageNumber, cancellationToken));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Listing page {Page} of {Type} failed unexpectedly.", pageNumber, type);
            return Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Opslagene kunne ikke hentes");
        }
    }

    // Alle må se en aktiv annonce (beslutning 2). Ukendt, skjult og ugyldigt id giver samme 404 (S3-S5).
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [EnableRateLimiting("public-read")]
    public async Task<ActionResult<ListingDetails>> Get(int id, CancellationToken cancellationToken)
    {
        try
        {
            var viewer = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
            var details = await getListing.HandleAsync(id, viewer, cancellationToken);
            return details is null ? NotFound() : Ok(details);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Loading listing {ListingId} failed unexpectedly.", id);
            return Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Annoncen kunne ikke hentes");
        }
    }

    [HttpPost]
    [EnableRateLimiting("create-listing")]
    [RequestSizeLimit(32768)]
    public Task<ActionResult<CreateListingResult>> Create(
        CreateListingCommand command, CancellationToken cancellationToken) =>
        CreateOfType(ListingType.Offer, command, cancellationToken);

    [HttpPost("/api/requests")]
    [EnableRateLimiting("create-listing")]
    [RequestSizeLimit(32768)]
    public Task<ActionResult<CreateListingResult>> CreateRequest(
        CreateListingCommand command, CancellationToken cancellationToken) =>
        CreateOfType(ListingType.Wanted, command, cancellationToken);

    private async Task<ActionResult<CreateListingResult>> CreateOfType(
        ListingType type, CreateListingCommand command, CancellationToken cancellationToken)
    {
        var identityUserId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(identityUserId))
            return Unauthorized();

        try
        {
            var result = await createListing.HandleAsync(identityUserId, type, command, cancellationToken);
            if (!result.Succeeded)
                return BadRequest(result);

            logger.LogInformation("Listing {ListingId} ({Type}) created by user {IdentityUserId}.",
                result.ListingId, type, identityUserId);
            return StatusCode(StatusCodes.Status201Created, result);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Creating {Type} failed unexpectedly for user {IdentityUserId}.",
                type, identityUserId);
            return Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Opslaget kunne ikke oprettes");
        }
    }

    // Ret eget opslag. Én adresse til annoncer og forespørgsler (beslutning 1). Deler kvoten med Slet (RS12).
    [HttpPut("{id:int}")]
    [EnableRateLimiting("edit-listing")]
    [RequestSizeLimit(32768)]
    public async Task<ActionResult<EditListingResult>> Edit(int id, EditListingCommand command,
        CancellationToken cancellationToken)
    {
        var identityUserId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(identityUserId))
            return Unauthorized();

        try
        {
            var result = await editListing.HandleAsync(identityUserId, id, command, cancellationToken);
            if (result.Succeeded)
                logger.LogInformation("Listing {ListingId} edited by user {IdentityUserId}.", id, identityUserId);

            return result.Outcome switch
            {
                EditListingOutcome.Edited => Ok(result),
                EditListingOutcome.NotFound => NotFound(result),
                EditListingOutcome.Locked => Conflict(result),
                _ => BadRequest(result)
            };
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Editing listing {ListingId} failed unexpectedly for user {IdentityUserId}.",
                id, identityUserId);
            return Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Opslaget kunne ikke rettes");
        }
    }

    // Slet eget opslag (RS7, RS8). Reservationer på opslaget slettes af databasen (cascade).
    [HttpDelete("{id:int}")]
    [EnableRateLimiting("edit-listing")]
    public async Task<ActionResult<DeleteListingResult>> Delete(int id, CancellationToken cancellationToken)
    {
        var identityUserId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(identityUserId))
            return Unauthorized();

        try
        {
            var result = await deleteListing.HandleAsync(identityUserId, id, cancellationToken);
            if (!result.Succeeded)
                return NotFound(result);

            logger.LogInformation("Listing {ListingId} deleted by user {IdentityUserId}.", id, identityUserId);
            return Ok(result);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Deleting listing {ListingId} failed unexpectedly for user {IdentityUserId}.",
                id, identityUserId);
            return Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Opslaget kunne ikke slettes");
        }
    }
}
