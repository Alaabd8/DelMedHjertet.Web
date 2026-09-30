using DelMedHjertet.Application.Listings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.JsonWebTokens;

namespace DelMedHjertet.API.Listings;

// "Mine opslag". Intet bruger-id i adressen: brugeren kommer fra tokenet, så man kun kan se sine egne (MS10).
[ApiController]
[Route("api/me/listings")]
[Authorize] // MS1
public class MyListingsController(ListMyListingsQueryHandler listMine, ILogger<MyListingsController> logger)
    : ControllerBase
{
    [HttpGet]
    [EnableRateLimiting("public-read")]
    public async Task<ActionResult<IReadOnlyList<MyListingSummary>>> Get(CancellationToken cancellationToken)
    {
        var identityUserId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(identityUserId))
            return Unauthorized();

        try
        {
            var mine = await listMine.HandleAsync(identityUserId, cancellationToken);
            return mine is null ? NotFound() : Ok(mine);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Loading own listings failed unexpectedly for user {IdentityUserId}.",
                identityUserId);
            return Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Dine opslag kunne ikke hentes");
        }
    }
}
