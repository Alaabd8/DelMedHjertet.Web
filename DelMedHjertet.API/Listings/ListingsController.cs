using DelMedHjertet.Application.Listings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.JsonWebTokens;

namespace DelMedHjertet.API.Listings;

[ApiController]
[Route("api/listings")]
[Authorize] // uden gyldigt token svarer API'et 401, før controlleren kører (A15). List og Get er undtaget med [AllowAnonymous]
public class ListingsController(
    CreateListingCommandHandler handler,
    GetListingQueryHandler getListing,
    ListActiveListingsQueryHandler listActive,
    ILogger<ListingsController> logger) : ControllerBase
{
    // Listen over aktive annoncer (Gives væk). Kun sidetallet kan vælges, antallet bestemmer serveren (GV4).
    // page er tekst, så "abc" giver side 1 i stedet for en 400-fejl (GV6). Rate limiting pr. besøgende ligger i Web
    // (beslutning 3). "public-read" er et loft for kald direkte til API'et (R1).
    [HttpGet]
    [AllowAnonymous]
    [EnableRateLimiting("public-read")]
    public async Task<ActionResult<ListingPage>> List([FromQuery] string? page, CancellationToken cancellationToken)
    {
        var pageNumber = int.TryParse(page, out var parsed) ? parsed : 1;
        try
        {
            return Ok(await listActive.HandleAsync(pageNumber, cancellationToken));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Listing page {Page} failed unexpectedly.", pageNumber);
            return Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Annoncerne kunne ikke hentes");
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
            var details = await getListing.HandleAsync(id, cancellationToken);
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
    public async Task<ActionResult<CreateListingResult>> Create(
        CreateListingCommand command, CancellationToken cancellationToken)
    {
        // Ejeren læses kun fra det signerede token, aldrig fra forespørgslen (A2).
        var identityUserId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(identityUserId))
            return Unauthorized();

        try
        {
            var result = await handler.HandleAsync(identityUserId, command, cancellationToken);
            if (!result.Succeeded)
                return BadRequest(result);

            // Kun ID'er i loggen, aldrig tekst, navn, e-mail eller token (A13).
            logger.LogInformation("Listing {ListingId} created by user {IdentityUserId}.",
                result.ListingId, identityUserId);
            return StatusCode(StatusCodes.Status201Created, result);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Creating listing failed unexpectedly for user {IdentityUserId}.",
                identityUserId);
            return Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Annoncen kunne ikke oprettes");
        }
    }
}
