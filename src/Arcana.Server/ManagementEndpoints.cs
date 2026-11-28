using Arcana.Core;

namespace Arcana.Server;

public static class ManagementEndpoints
{
    public static void MapGameManagement(this WebApplication app)
    {
        app.MapGet("/game/availability", async (AccountService accounts, HttpContext context) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return Results.Json(accounts.Repository == null ? new GameAvailability() :
                await accounts.Repository.Availability(context.RequestAborted), Protocol.Json);
        });
        app.MapPost("/account/management", async (GameAvailability update, AccountService accounts, HttpContext context) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            if (accounts.Repository == null) return Results.Json(new ApiError("Gestión no disponible en este servidor."), Protocol.Json, statusCode: 503);
            var identity = await accounts.AuthenticateHttp(context);
            if (identity == null) return Results.Unauthorized();
            try
            {
                var result = await accounts.Repository.UpdateAvailability(identity.Uid, update, context.RequestAborted);
                context.RequestServices.GetService<GameService>()?.ApplyAvailability(result);
                return Results.Json(result, Protocol.Json);
            }
            catch (System.Security.SecurityException e) { return Results.Json(new ApiError(e.Message), Protocol.Json, statusCode: 403); }
            catch (ArgumentException e) { return Results.Json(new ApiError(e.Message), Protocol.Json, statusCode: 400); }
            catch (InvalidOperationException e) { return Results.Json(new ApiError(e.Message), Protocol.Json, statusCode: 409); }
        });
    }
}
