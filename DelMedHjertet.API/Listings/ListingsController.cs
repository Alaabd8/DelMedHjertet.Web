using DelMedHjertet.Application.Listings;
using DelMedHjertet.Domain.Listings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.JsonWebTokens;

namespace DelMedHjertet.API.Listings;

[ApiController]
[Route("api/listings")]
[Authorize] // uden gyldigt token svarer API'et 401, før controlleren kører (A15). listerne og Get er undtaget med [AllowAnonymous]
public class ListingsController(
    CreateListingCommandHandler createListing,
    GetListingQueryHandler getListing,
    ListActiveListingsQueryHandler listActive,
    ILogger<ListingsController> logger) : ControllerBase
{
    // Listen over aktive annoncer (Gives væk).
    [HttpGet]
    [AllowAnonymous]
    [EnableRateLimiting("public-read")]
    public Task<ActionResult<ListingPage>> List([FromQuery] string? page, CancellationToken cancellationToken) =>
        ListOfType(ListingType.Offer, page, cancellationToken); // F6

    // Listen over aktive forespørgsler (Søges). Samme regler og samme loft som listen over annoncer (SL5).
    [HttpGet("/api/requests")]
    [AllowAnonymous]
    [EnableRateLimiting("public-read")]
    public Task<ActionResult<ListingPage>> ListRequests([FromQuery] string? page, CancellationToken cancellationToken) =>
        ListOfType(ListingType.Wanted, page, cancellationToken); // SL2

    // Typen bestemmes af adressen, aldrig af klienten, så fx ?type=1 har ingen virkning (SL3).
    // Kun sidetallet kan vælges, antallet bestemmer serveren (GV4). page er tekst, så "abc" giver side 1 (GV6).
    // Rate limiting pr. besøgende ligger i Web. "public-read" er et loft for kald direkte til API'et (R1).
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
            // Åben for alle. Sender Web et token med (logget ind), kendes den, der kigger, så IsMine kan sættes (MS11).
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

    // Opret annonce (gives væk).
    [HttpPost]
    [EnableRateLimiting("create-listing")]
    [RequestSizeLimit(32768)]
    public Task<ActionResult<CreateListingResult>> Create(
        CreateListingCommand command, CancellationToken cancellationToken) =>
        CreateOfType(ListingType.Offer, command, cancellationToken);

    // Opret forespørgsel (søges). Egen adresse, men samme regler, samme token og samme kvote på 10 i timen (F7):
    // begge bruger politikken "create-listing", så de deler grænsen pr. bruger.
    [HttpPost("/api/requests")]
    [EnableRateLimiting("create-listing")]
    [RequestSizeLimit(32768)]
    public Task<ActionResult<CreateListingResult>> CreateRequest(
        CreateListingCommand command, CancellationToken cancellationToken) =>
        CreateOfType(ListingType.Wanted, command, cancellationToken);

    // Typen bestemmes af adressen, der blev kaldt, aldrig af det, klienten sender (F2).
    private async Task<ActionResult<CreateListingResult>> CreateOfType(
        ListingType type, CreateListingCommand command, CancellationToken cancellationToken)
    {
        // Ejeren læses kun fra det signerede token, aldrig fra forespørgslen (A2).
        var identityUserId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(identityUserId))
            return Unauthorized();

        try
        {
            var result = await createListing.HandleAsync(identityUserId, type, command, cancellationToken);
            if (!result.Succeeded)
                return BadRequest(result);

            // Kun ID'er og type i loggen, aldrig tekst, navn, e-mail eller token (A13).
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
}
