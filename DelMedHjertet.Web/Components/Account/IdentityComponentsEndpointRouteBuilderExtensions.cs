using DelMedHjertet.Web.Components.Account.Pages;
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
        public static IEndpointConventionBuilder MapAdditionalIdentityEndpoints(this IEndpointRouteBuilder endpoints)
        {
            ArgumentNullException.ThrowIfNull(endpoints);

            var accountGroup = endpoints.MapGroup("/Account");

            accountGroup.MapPost("/Logout", async (
                ClaimsPrincipal user,
                [FromServices] UserManager<ApplicationUser> userManager,
                [FromServices] SignInManager<ApplicationUser> signInManager) =>
            {
                // G5: opdatér sikkerhedsstemplet, så en stjålet cookie ikke er gyldig resten af sine 8 timer. Sker før
                // SignOutAsync, så log ud fejler, hvis stemplet ikke kan opdateres.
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
