using DelMedHjertet.Application.UserApp;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DelMedHjertet.API.Controllers;

[ApiController]
[Route("api/users")]
public sealed class UsersController(UserCommandHandler handler, ILogger<UsersController> logger) : ControllerBase
{
    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting("registration")]
    [RequestSizeLimit(8192)]
    public async Task<ActionResult<RegistrationResult>> Register(
        UserCommand command, CancellationToken cancellationToken)
    {
        try
        {
            var result = await handler.HandleAsync(command, cancellationToken);
            return result.Succeeded
                ? StatusCode(StatusCodes.Status201Created, result)
                : BadRequest(result);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Registration failed unexpectedly for {Email}.", command.Email);
            return Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Registrering mislykkedes",
                detail: exception.Message);
        }
    }
}
