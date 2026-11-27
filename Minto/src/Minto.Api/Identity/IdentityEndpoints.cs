using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace Minto.Api.Identity;

/// <summary>Authentication and identity routes.</summary>
public static class IdentityEndpoints
{
    /// <summary>Maps login and current-user routes.</summary>
    public static IEndpointRouteBuilder MapIdentityEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/identity").WithTags("Identity");
        group.MapPost("/login", LoginAsync).WithName("Login").AllowAnonymous().Produces<LoginResponse>().ProducesProblem(401);
        group.MapGet("/me", (ClaimsPrincipal user) => Results.Ok(new MeResponse(user.FindFirstValue(ClaimTypes.NameIdentifier)!, user.FindFirstValue(ClaimTypes.Email)!, user.FindFirstValue(ClaimTypes.Role)!))).RequireAuthorization();
        return app;
    }

    private static IResult LoginAsync(LoginRequest request, IConfiguration configuration, IWebHostEnvironment environment)
    {
        var user = DevUsers.All.FirstOrDefault(candidate => candidate.Email.Equals(request.Email, StringComparison.OrdinalIgnoreCase) && candidate.Password == request.Password);
        if (user is null) return Results.Unauthorized();
        var key = configuration["Jwt:SigningKey"] ?? "minto-development-signing-key-change-in-production-32chars";
        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, user.Id), new Claim(ClaimTypes.Email, user.Email), new Claim(ClaimTypes.Role, user.Role), new Claim("name", user.Name) };
        var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken("minto", "minto-api", claims, expires: DateTime.UtcNow.AddHours(8), signingCredentials: credentials);
        return Results.Ok(new LoginResponse(new JwtSecurityTokenHandler().WriteToken(token), user.Id, user.Name, user.Email, user.Role));
    }
}

/// <summary>Login request.</summary>
public sealed record LoginRequest(string Email, string Password);
/// <summary>Login response.</summary>
public sealed record LoginResponse(string AccessToken, string UserId, string Name, string Email, string Role);
/// <summary>Current-user response.</summary>
public sealed record MeResponse(string UserId, string Email, string Role);

internal sealed record DevUser(string Id, string Name, string Email, string Password, string Role);
internal static class DevUsers
{
    public static readonly DevUser[] All =
    [
        new("customer-1", "Minto Customer", "customer@minto.local", "Minto@123", "Customer"),
        new("picker-1", "Minto Picker", "picker@minto.local", "Minto@123", "Picker"),
        new("rider-1", "Minto Rider", "rider@minto.local", "Minto@123", "Rider"),
        new("admin-1", "Minto Admin", "admin@minto.local", "Minto@123", "Admin")
    ];
}
