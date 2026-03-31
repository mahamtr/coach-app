using CoachApp.Modules.Identity.Application.Auth;
using CoachApp.Modules.Identity.Application.Services;
using MediatR;

namespace CoachApp.Api.Features.Auth;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/signup", async (SignUpRequest request, ISender sender, CancellationToken cancellationToken) =>
            await Execute(async () => Results.Ok(await sender.Send(new SignUpCommand(request.Email, request.Password), cancellationToken))));

        app.MapPost("/api/auth/login", async (LoginRequest request, ISender sender, CancellationToken cancellationToken) =>
            await Execute(async () => Results.Ok(await sender.Send(new LoginCommand(request.Email, request.Password), cancellationToken))));

        app.MapGet("/api/auth/me", async (HttpContext httpContext, ICurrentUserContext currentUserContext, ISender sender, CancellationToken cancellationToken) =>
        {
            var currentUser = await currentUserContext.GetCurrentUserOrWriteUnauthorizedAsync(httpContext, cancellationToken);
            if (currentUser is null)
            {
                return Results.Unauthorized();
            }

            return Results.Ok(await sender.Send(new GetCurrentUserQuery(currentUser.UserId), cancellationToken));
        });

        return app;
    }

    private static async Task<IResult> Execute(Func<Task<IResult>> action)
    {
        try
        {
            return await action();
        }
        catch (InvalidOperationException ex)
        {
            return Results.BadRequest(new { error = "invalid_operation", message = ex.Message });
        }
    }
}

public sealed record SignUpRequest(string Email, string Password);

public sealed record LoginRequest(string Email, string Password);
