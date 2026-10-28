using DelMedHjertet.Application.Listings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.JsonWebTokens;

namespace DelMedHjertet.API.Admin;

// Politik og rate limiting står på hele klassen, så et nyt endpoint ikke kan glemme dem (AD3, AD15).
// Handlerne tjekker rollen igen i databasen (AD4).
[ApiController]
[Route("api/admin/listings")]
[Authorize(Policy = "admin")]
[EnableRateLimiting("admin")]
public class AdminListingsController(
    ListAllListingsQueryHandler listAll,
    RemoveListingCommandHandler remove,
    ILogger<AdminListingsController> logger) : ControllerBase
{
    // AD6: alle opslag, 20 pr. side. Et ugyldigt sidetal giver side 1.
    [HttpGet]
    public async Task<ActionResult<AdminListingPage>> List([FromQuery] int page = 1,
        CancellationToken cancellationToken = default)
    {
        var identityUserId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value ?? "";
        var result = await listAll.HandleAsync(identityUserId, page, cancellationToken);
        if (result is null)
        {
            logger.LogWarning("User {IdentityUserId} without admin role tried to list all listings.", identityUserId);
            return Forbid();
        }

        return Ok(result);
    }

    // AD7: blød sletning, derfor POST .../remove og ikke DELETE. Opslaget bliver i databasen med status Fjernet.
    [HttpPost("{id:int}/remove")]
    public async Task<ActionResult<RemoveListingResult>> Remove(int id, CancellationToken cancellationToken)
    {
        var identityUserId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value ?? "";
        var result = await remove.HandleAsync(identityUserId, id, cancellationToken);

        switch (result.Outcome)
        {
            case RemoveListingOutcome.Removed:
                // AD12: revisionslog med admins id og opslagets id. Ingen titel eller tekst.
                logger.LogInformation(
                    "Admin {IdentityUserId} removed listing {ListingId}. Active reservation cancelled: {Cancelled}.",
                    identityUserId, id, result.ReservationCancelled);
                return Ok(result);
            case RemoveListingOutcome.Forbidden:
                logger.LogWarning("User {IdentityUserId} without admin role tried to remove listing {ListingId}.",
                    identityUserId, id);
                return Forbid();
            default:
                return NotFound(result);
        }
    }
}
