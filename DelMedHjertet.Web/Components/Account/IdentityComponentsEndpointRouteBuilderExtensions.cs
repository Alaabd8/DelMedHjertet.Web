using DelMedHjertet.Web.Components.Account.Pages;
using DelMedHjertet.Infrastructure.Data;
using DelMedHjertet.Infrastructure.Users;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Primitives;
using System.Security.Claims;
using System.Text.Json;

namespace Microsoft.AspNetCore.Routing
{
    internal static class IdentityComponentsEndpointRouteBuilderExtensions
    {
        // These endpoints are required by the Identity Razor components defined in the /Components/Account/Pages directory of this project.
        public static IEndpointConventionBuilder MapAdditionalIdentityEndpoints(this IEndpointRouteBuilder endpoints)
        {
            ArgumentNullException.ThrowIfNull(endpoints);

            var accountGroup = endpoints.MapGroup("/Account");

            accountGroup.MapPost("/Logout", async (
                ClaimsPrincipal user,
                [FromServices] UserManager<ApplicationUser> userManager,
                [FromServices] SignInManager<ApplicationUser> signInManager) =>
            {
                // G5: opdatér sikkerhedsstemplet, så en kopieret/stjålet cookie ikke forbliver gyldig
                // resten af dens 8-timers levetid. Sker FØR SignOutAsync: fejler opdateringen, skal
                // log ud også fejle (brugeren kan prøve igen), frem for at cookien ryddes lokalt, mens
                // stemplet i databasen er uændret.
                var appUser = await userManager.GetUserAsync(user);
                if (appUser is not null)
                {
                    await userManager.UpdateSecurityStampAsync(appUser);
                }

                await signInManager.SignOutAsync();
                return TypedResults.LocalRedirect("~/");
            });

            return accountGroup;
        }
    }
}
