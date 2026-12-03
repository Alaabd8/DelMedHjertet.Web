using DelMedHjertet.Application.Reservations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.JsonWebTokens;

namespace DelMedHjertet.API.Reservations;

[ApiController]
[Route("api/listings/{listingId:int}/reservation")]
[Authorize]
public class ReservationsController(
    ReserveListingCommandHandler handler,
    GetReservationQueryHandler getReservation,
    CancelReservationCommandHandler cancel,
    MarkPickedUpCommandHandler markPickedUp,
    ILogger<ReservationsController> logger) : ControllerBase
{
    [HttpPost("pickup")]
    [EnableRateLimiting("reserve")]
    [RequestSizeLimit(1024)]
    public async Task<ActionResult<MarkPickedUpResult>> MarkPickedUp(int listingId, CancellationToken cancellationToken)
    {
        var identityUserId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(identityUserId))
            return Unauthorized();

        try
        {
            var result = await markPickedUp.HandleAsync(identityUserId, listingId, cancellationToken);
            if (!result.Succeeded)
                return NotFound(result);

            logger.LogInformation("Listing {ListingId} marked as picked up by owner {IdentityUserId}.",
                listingId, identityUserId);
            return Ok(result);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Marking listing {ListingId} as picked up failed unexpectedly.", listingId);
            return Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Annoncen kunne ikke markeres som afhentet");
        }
    }

    // Annullér. Kun den, der reserverede, og ejeren. Alle andre får samme 404 (AR4, AR8). Samme kvote som
    // reservation, så man ikke kan reservere og annullere i en løkke (AR10).
    [HttpDelete]
    [EnableRateLimiting("reserve")]
    public async Task<ActionResult<CancelReservationResult>> Cancel(int listingId, CancellationToken cancellationToken)
    {
        var identityUserId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(identityUserId))
            return Unauthorized();

        try
        {
            var result = await cancel.HandleAsync(identityUserId, listingId, cancellationToken);
            if (!result.Succeeded)
                return NotFound(result);

            logger.LogInformation("Reservation on listing {ListingId} cancelled by {Role} {IdentityUserId}.",
                listingId, result.CancelledBy, identityUserId);
            return Ok(result);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Cancelling reservation on listing {ListingId} failed unexpectedly.",
                listingId);
            return Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Reservationen kunne ikke annulleres");
        }
    }

    [HttpGet]
    [EnableRateLimiting("public-read")]
    public async Task<ActionResult<ReservationDetails>> Get(int listingId, CancellationToken cancellationToken)
    {
        var identityUserId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(identityUserId))
            return Unauthorized();

        try
        {
            var details = await getReservation.HandleAsync(identityUserId, listingId, cancellationToken);
            return details is null ? NotFound() : Ok(details);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Loading reservation for listing {ListingId} failed unexpectedly.", listingId);
            return Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Reservationen kunne ikke hentes");
        }
    }

    [HttpPost]
    [EnableRateLimiting("reserve")]
    [RequestSizeLimit(1024)]
    public async Task<ActionResult<ReserveListingResult>> Reserve(int listingId, CancellationToken cancellationToken)
    {
        var identityUserId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(identityUserId))
            return Unauthorized();

        try
        {
            var result = await handler.HandleAsync(identityUserId, listingId, cancellationToken);
            if (result.Succeeded)
            {
                logger.LogInformation("Listing {ListingId} reserved by user {IdentityUserId}.",
                    listingId, identityUserId);
            }

            return result.Outcome switch
            {
                ReserveListingOutcome.Reserved => Ok(result),
                ReserveListingOutcome.NotFound => NotFound(result),
                ReserveListingOutcome.AlreadyReserved => Conflict(result),
                _ => BadRequest(result)
            };
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Reserving listing {ListingId} failed unexpectedly for user {IdentityUserId}.",
                listingId, identityUserId);
            return Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Annoncen kunne ikke reserveres");
        }
    }
}
