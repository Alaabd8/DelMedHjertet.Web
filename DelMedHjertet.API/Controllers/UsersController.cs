using DelMedHjertet.Application.UserApp;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DelMedHjertet.API.Controllers;

[ApiController]
[Route("api/users")]
public sealed class UsersController(UserCommandHandler handler) : ControllerBase
{
    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting("registration")]
    [RequestSizeLimit(8192)]
    public async Task<ActionResult<RegistrationResult>> Register(
        UserCommand command, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(command, cancellationToken);
        return result.Succeeded
            ? StatusCode(StatusCodes.Status201Created, result)
            : BadRequest(result);
    }
}
