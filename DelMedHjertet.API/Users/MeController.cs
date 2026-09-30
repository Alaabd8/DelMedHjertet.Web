using DelMedHjertet.Application.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.JsonWebTokens;

namespace DelMedHjertet.API.Users;

// Den indloggede brugers egen profil. Adressen har intet bruger-id: brugeren kommer altid fra tokenet, så man kan
// ikke spørge efter eller ændre en andens profil (MS5, IDOR).
[ApiController]
[Route("api/me")]
[Authorize] // MS1
public class MeController(
    GetMyProfileQueryHandler getProfile,
    UpdateNameCommandHandler updateName,
    ILogger<MeController> logger) : ControllerBase
{
    [HttpGet]
    [EnableRateLimiting("public-read")]
    public async Task<ActionResult<MyProfile>> Get(CancellationToken cancellationToken)
    {
        var identityUserId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(identityUserId))
            return Unauthorized();

        var profile = await getProfile.HandleAsync(identityUserId, cancellationToken);
        return profile is null ? NotFound() : Ok(profile);
    }

    [HttpPut("name")]
    [EnableRateLimiting("account")]
    [RequestSizeLimit(4096)]
    public async Task<ActionResult<UpdateNameResult>> UpdateName(UpdateNameCommand command,
        CancellationToken cancellationToken)
    {
        var identityUserId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(identityUserId))
            return Unauthorized();

        try
        {
            var result = await updateName.HandleAsync(identityUserId, command, cancellationToken);
            if (!result.Succeeded)
                return BadRequest(result);

            // Kun bruger-id i loggen, ikke navnet (MS14).
            logger.LogInformation("User {IdentityUserId} changed name.", identityUserId);
            return Ok(result);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Changing name failed unexpectedly for user {IdentityUserId}.", identityUserId);
            return Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Navnet kunne ikke ændres");
        }
    }
}
