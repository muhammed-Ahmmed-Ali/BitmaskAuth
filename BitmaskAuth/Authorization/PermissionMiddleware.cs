using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using BitmaskAuth.Services;

namespace BitmaskAuth.Authorization;

public class PermissionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, BitmaskService bitmask)
    {
        var endpoint = context.GetEndpoint();

        // 1. Skip public endpoints
        var skipAttr = endpoint?.Metadata.GetMetadata<RequirePermissionAttribute>();
        if (skipAttr?.Skip == true || endpoint?.Metadata.GetMetadata<AllowAnonymousAttribute>() != null)
        {
            await next(context);
            return;
        }

        // 2. Extract JWT
        var token = ExtractBearerToken(context);
        if (token == null)
        {
            context.Response.StatusCode = 401;
            await context.Response.WriteAsJsonAsync(new { error = "Authorization token is required." });
            return;
        }

        // 3. Parse userId
        if (!TryGetUserId(token, out var userId))
        {
            context.Response.StatusCode = 401;
            await context.Response.WriteAsJsonAsync(new { error = "Invalid token." });
            return;
        }

        // 4. Resolve required permission name
        var required = ResolvePermission(endpoint, skipAttr);
        if (required == null) { await next(context); return; }

        // 5. Bitmask check — single DB query, bitwise AND in memory
        var hasPermission = await bitmask.UserHasPermissionAsync(userId, required);

        if (!hasPermission)
        {
            context.Response.StatusCode = 403;
            await context.Response.WriteAsJsonAsync(new
            {
                error              = "Access denied.",
                requiredPermission = required
            });
            return;
        }

        await next(context);
    }

    private static string? ExtractBearerToken(HttpContext ctx)
    {
        var header = ctx.Request.Headers.Authorization.FirstOrDefault();
        if (header == null || !header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return null;
        return header["Bearer ".Length..].Trim();
    }

    private static bool TryGetUserId(string token, out int userId)
    {
        userId = 0;
        try
        {
            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
            var val = jwt.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == "userId")?.Value;
            return int.TryParse(val, out userId);
        }
        catch { return false; }
    }

    private static string? ResolvePermission(Endpoint? endpoint, RequirePermissionAttribute? attr)
    {
        if (attr?.Permission != null) return attr.Permission;
        var desc = endpoint?.Metadata.GetMetadata<ControllerActionDescriptor>();
        return desc == null ? null : $"{desc.ControllerName}.{desc.ActionName}";
    }
}
