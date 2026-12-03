using DelMedHjertet.Application.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.JsonWebTokens;

namespace DelMedHjertet.API.Admin;

[ApiController]
[Route("api/admin/users")]
[Authorize(Policy = "admin")]
[EnableRateLimiting("admin")]
public class AdminUsersController(
    ListUsersQueryHandler listUsers,
    DeleteUserCommandHandler deleteUser,
    ILogger<AdminUsersController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<AdminUserPage>> List([FromQuery] int page = 1,
        CancellationToken cancellationToken = default)
    {
        var identityUserId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value ?? "";
        var result = await listUsers.HandleAsync(identityUserId, page, cancellationToken);
        if (result is null)
        {
            logger.LogWarning("User {IdentityUserId} without admin role tried to list users.", identityUserId);
            return Forbid();
        }

        return Ok(result);
    }

    // AD9: sletter konto, profil, opslag og reservationer. Admin og andre admins kan ikke slettes her (AD10).
    [HttpDelete("{id:int}")]
    public async Task<ActionResult<DeleteUserResult>> Delete(int id, CancellationToken cancellationToken)
    {
        var identityUserId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value ?? "";
        var result = await deleteUser.HandleAsync(identityUserId, id, cancellationToken);

        switch (result.Outcome)
        {
            case DeleteUserOutcome.Deleted:
                logger.LogInformation("Admin {IdentityUserId} deleted user {UserId}.", identityUserId, id);
                return Ok(result);
            case DeleteUserOutcome.Forbidden:
                logger.LogWarning("User {IdentityUserId} without admin role tried to delete user {UserId}.",
                    identityUserId, id);
                return Forbid();
            case DeleteUserOutcome.CannotDeleteSelf:
            case DeleteUserOutcome.CannotDeleteAdmin:
                return Conflict(result);
            default:
                return NotFound(result);
        }
    }
}
