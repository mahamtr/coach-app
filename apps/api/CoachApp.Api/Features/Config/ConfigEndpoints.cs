namespace CoachApp.Api.Features.Config;

public static class ConfigEndpoints
{
    public static IEndpointRouteBuilder MapConfigEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/config/status", (IConfiguration configuration) => Results.Ok(new
        {
            openAiConfigured = !string.IsNullOrWhiteSpace(configuration["OpenAI:ApiKey"]),
            garminConfigured = !string.IsNullOrWhiteSpace(configuration["Garmin:ClientId"])
        }));

        return app;
    }
}
