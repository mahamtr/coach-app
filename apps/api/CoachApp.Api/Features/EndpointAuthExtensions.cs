using CoachApp.Modules.Identity.Application.Services;

namespace CoachApp.Api.Features;

internal static class EndpointAuthExtensions
{
    public static async Task<CurrentUser?> GetCurrentUserOrWriteUnauthorizedAsync(
        this ICurrentUserContext currentUserContext,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var currentUser = await currentUserContext.GetCurrentUserAsync(cancellationToken);
        if (currentUser is null)
        {
            httpContext.Response.StatusCode = StatusCodes.Status401Unauthorized;
        }

        return currentUser;
    }
}
