using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Minto.Infrastructure.Persistence;
using Minto.Infrastructure.Configuration;
using Minto.Domain;
using Microsoft.EntityFrameworkCore;

namespace Minto.Api.Identity;

/// <summary>Authentication and identity routes.</summary>
public static class IdentityEndpoints
{
    public static async Task EnsureBootstrapManagerAccountAsync(WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MintoDbContext>();
        var configuration = app.Configuration;
        var email = configuration["Identity:BootstrapManagerEmail"]?.Trim().ToLowerInvariant();
        var password = configuration["Identity:BootstrapManagerPassword"];
        var name = configuration["Identity:BootstrapManagerName"]?.Trim();
        var storeId = configuration["Identity:BootstrapManagerStoreId"]?.Trim();
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            if (!app.Environment.IsDevelopment() && !await db.IdentityAccounts.AnyAsync(x => x.Role == "Manager" && x.Active))
                throw new InvalidOperationException("Configure Identity:BootstrapManagerEmail and Identity:BootstrapManagerPassword to provision the first manager account.");
            return;
        }
        if (password.Length < 12) throw new InvalidOperationException("Identity:BootstrapManagerPassword must be at least 12 characters long.");
        if (!System.Net.Mail.MailAddress.TryCreate(email, out var parsed) || parsed.Address != email) throw new InvalidOperationException("Identity:BootstrapManagerEmail must be a valid email address.");
        if (!string.IsNullOrWhiteSpace(storeId) && (!Guid.TryParse(storeId, out var storeGuid) || !await db.Stores.AnyAsync(x => x.Id == storeGuid))) throw new InvalidOperationException("Identity:BootstrapManagerStoreId must refer to an existing store.");
        var existing = await db.IdentityAccounts.SingleOrDefaultAsync(x => x.Email == email);
        if (existing is not null)
        {
            if (!string.Equals(existing.Role, "Manager", StringComparison.Ordinal)) throw new InvalidOperationException("The bootstrap manager email is already used by a non-manager account.");
            return;
        }
        db.IdentityAccounts.Add(new IdentityAccount { Name = string.IsNullOrWhiteSpace(name) ? "Store Manager" : name, Email = email, PasswordHash = PasswordHashing.Hash(password), Role = "Manager", StoreId = string.IsNullOrWhiteSpace(storeId) ? null : storeId });
        await db.SaveChangesAsync();
    }

    /// <summary>Maps login and current-user routes.</summary>
    public static IEndpointRouteBuilder MapIdentityEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/identity").WithTags("Identity");
        group.MapGet("/admin-auth-config", (IConfiguration configuration, IWebHostEnvironment environment) =>
        {
            if (environment.IsDevelopment()) return Results.Ok(new AdminAuthConfig(false, null, null, null, null));
            return Results.Ok(new AdminAuthConfig(true, configuration["Keycloak:Authority"], configuration["Keycloak:AdminClientId"], configuration["Keycloak:AdminRedirectUri"], configuration["AdminMfa:RequiredAcr"]));
        }).AllowAnonymous();
        group.MapPost("/login", LoginAsync).WithName("Login").AllowAnonymous().Produces<LoginResponse>().ProducesProblem(401);
        group.MapPost("/otp/request", RequestOtpAsync).WithName("RequestOtp").AllowAnonymous();
        group.MapPost("/rider-onboarding/otp", RequestRiderOnboardingOtpAsync).WithName("RequestRiderOnboardingOtp").AllowAnonymous();
        group.MapPost("/otp/verify", VerifyOtpAsync).WithName("VerifyOtp").AllowAnonymous();
        group.MapPost("/customer/onboarding/otp", RequestCustomerOnboardingOtpAsync).WithName("RequestCustomerOnboardingOtp").AllowAnonymous();
        group.MapGet("/me", (ClaimsPrincipal user) => Results.Ok(new MeResponse(user.FindFirstValue(ClaimTypes.NameIdentifier)!, user.FindFirstValue(ClaimTypes.Email)!, user.FindFirstValue(ClaimTypes.Role)!, user.FindFirstValue("name") ?? user.FindFirstValue("preferred_username") ?? "Administrator"))).RequireAuthorization();
        group.MapPut("/customer/profile", UpdateCustomerProfileAsync).RequireAuthorization();
        return app;
    }

    private static async Task<IResult> UpdateCustomerProfileAsync(CustomerProfileRequest request, ClaimsPrincipal user, MintoDbContext db, IWebHostEnvironment environment, CancellationToken ct)
    {
        if (!user.IsInRole("Customer")) return Results.Forbid();
        var id = user.FindFirstValue(ClaimTypes.NameIdentifier);
        var customer = await db.CustomerAccounts.SingleOrDefaultAsync(item => item.Id == id && item.Active, ct);
        if (customer is null && environment.IsDevelopment() && DevUsers.All.SingleOrDefault(item => item.Id == id && item.Role == "Customer") is { } demoCustomer)
        {
            customer = new CustomerAccount { Id = demoCustomer.Id, FullName = demoCustomer.Name, Phone = demoCustomer.Phone, Email = demoCustomer.Email, PhoneVerified = true, Active = true };
            db.CustomerAccounts.Add(customer);
        }
        if (customer is null) return Results.NotFound(new { error = "Customer profile was not found." });
        var name = (request.FullName ?? string.Empty).Trim();
        var email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim().ToLowerInvariant();
        if (name.Length is < 2 or > 100) return Results.BadRequest(new { error = "Name must be between 2 and 100 characters." });
        if (email is not null && (!System.Net.Mail.MailAddress.TryCreate(email, out var parsed) || parsed.Address != email)) return Results.BadRequest(new { error = "Enter a valid email address or leave it blank." });
        if (email is not null && await db.CustomerAccounts.AnyAsync(item => item.Id != customer.Id && item.Email == email, ct)) return Results.Conflict(new { error = "That email is already used by another customer." });
        customer.FullName = name; customer.Email = email;
        await db.SaveChangesAsync(ct);
        return Results.Ok(new { userId = customer.Id, name = customer.FullName, email = customer.Email ?? string.Empty, role = "Customer" });
    }

    private static async Task<IResult> LoginAsync(LoginRequest request, IConfiguration configuration, IWebHostEnvironment environment, MintoDbContext db, HttpContext http)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrEmpty(request.Password)) return Results.BadRequest(new { error = "Enter your work email and password." });
        var email = request.Email.Trim().ToLowerInvariant();
        var account = await db.IdentityAccounts.SingleOrDefaultAsync(x => x.Email == email, http.RequestAborted);
        if (account is not null)
        {
            if (!account.Active || !PasswordHashing.Verify(request.Password, account.PasswordHash)) return Results.Unauthorized();
            if (account.Role == "Manager" && (string.IsNullOrWhiteSpace(account.StoreId) || !await db.Stores.AnyAsync(x => x.Id.ToString() == account.StoreId, http.RequestAborted)))
                return Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "This manager account must be assigned to an active store before signing in.");
            if (account.Role == "Admin" && !environment.IsDevelopment()) return Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Administrator sign-in must use the configured identity provider with MFA.");
            db.LoginHistory.Add(new Domain.LoginHistory { UserId = account.Id, IpAddress = http.Connection.RemoteIpAddress?.ToString() });
            await db.SaveChangesAsync(http.RequestAborted);
            var identityToken = CreateIdentityToken(account, configuration, environment);
            return Results.Ok(new LoginResponse(new JwtSecurityTokenHandler().WriteToken(identityToken), account.Id, account.Name, account.Email, account.Role, account.StoreId));
        }
        var user = environment.IsDevelopment() ? DevUsers.All.FirstOrDefault(candidate => candidate.Email.Equals(email, StringComparison.OrdinalIgnoreCase) && candidate.Password == request.Password) : null;
        if (user is null) return Results.Unauthorized();
        string? storeId = null;
        if (user.Role == "Manager")
        {
            storeId = await db.Stores.OrderBy(x => x.Name).Select(x => x.Id.ToString()).FirstOrDefaultAsync(http.RequestAborted);
            if (storeId is null) return Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Create a store before using the development manager account.");
        }
        db.LoginHistory.Add(new Domain.LoginHistory { UserId = user.Id, IpAddress = http.Connection.RemoteIpAddress?.ToString() });
        await db.SaveChangesAsync(http.RequestAborted);
        var token = CreateToken(user, configuration, environment, storeId);
        return Results.Ok(new LoginResponse(new JwtSecurityTokenHandler().WriteToken(token), user.Id, user.Name, user.Email, user.Role, storeId));
    }

    private static JwtSecurityToken CreateIdentityToken(IdentityAccount account, IConfiguration configuration, IWebHostEnvironment environment)
    {
        var key = RuntimeConfiguration.GetJwtSigningKey(configuration, environment);
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, account.Id), new(ClaimTypes.Email, account.Email), new(ClaimTypes.Role, account.Role), new("name", account.Name) };
        if (!string.IsNullOrWhiteSpace(account.StoreId)) claims.Add(new Claim("store_id", account.StoreId));
        var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256);
        return new JwtSecurityToken("minto", "minto-api", claims, expires: DateTime.UtcNow.AddHours(8), signingCredentials: credentials);
    }

    private static async Task<IResult> RequestOtpAsync(OtpRequest request, MintoDbContext db, IWebHostEnvironment environment, CancellationToken ct)
    {
        if (!environment.IsDevelopment()) return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "OTP provider is not configured");
        var phone = new string(request.Phone.Where(char.IsDigit).ToArray());
        if (phone.Length != 10) return Results.BadRequest(new { error = "Enter a valid 10-digit mobile number." });
        var user = DevUsers.All.FirstOrDefault(x => x.Phone == phone);
        var staff = user is null ? await db.IdentityAccounts.SingleOrDefaultAsync(x => x.Phone == phone && x.Role == "Picker" && x.Active, ct) : null;
        var customer = user is null ? await db.CustomerAccounts.SingleOrDefaultAsync(x => x.Phone == phone, ct) : null;
        var rider = user is null && customer is null ? await db.Riders.SingleOrDefaultAsync(x => x.Phone == phone, ct) : null;
        if (user is null && staff is null && customer is null && rider is null) return Results.NotFound(new { error = "No MINTO account exists for this number. Contact your store manager to add your mobile number." });
        var challenge = new OtpChallenge { Phone = phone, UserId = user?.Id ?? staff?.Id ?? customer?.Id ?? rider!.Id, Code = "123456", ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5) };
        db.OtpChallenges.Add(challenge); await db.SaveChangesAsync(ct);
        return Results.Ok(new { challengeId = challenge.Id, expiresAt = challenge.ExpiresAt, demoCode = challenge.Code });
    }

    private static async Task<IResult> RequestCustomerOnboardingOtpAsync(CustomerOnboardingRequest request, MintoDbContext db, IWebHostEnvironment environment, CancellationToken ct)
    {
        if (!environment.IsDevelopment()) return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "OTP provider is not configured");
        var phone = new string((request.Phone ?? string.Empty).Where(char.IsDigit).ToArray());
        var fullName = (request.FullName ?? string.Empty).Trim();
        var email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim().ToLowerInvariant();
        if (phone.Length != 10) return Results.BadRequest(new { error = "Enter a valid 10-digit mobile number." });
        if (fullName.Length is < 2 or > 100) return Results.BadRequest(new { error = "Enter your full name (2–100 characters)." });
        if (email is not null && (!System.Net.Mail.MailAddress.TryCreate(email, out var parsed) || parsed.Address != email)) return Results.BadRequest(new { error = "Enter a valid email address or leave it blank." });
        if (DevUsers.All.Any(user => user.Phone == phone)) return Results.Conflict(new { error = "This number is already registered. Sign in with mobile OTP instead." });
        if (await db.Riders.AnyAsync(rider => rider.Phone == phone, ct)) return Results.Conflict(new { error = "This number belongs to a rider account and cannot be used for customer registration." });
        if (await db.CustomerAccounts.AnyAsync(x => x.Phone == phone && x.PhoneVerified && x.Active, ct)) return Results.Conflict(new { error = "This number is already registered. Sign in with mobile OTP instead." });
        foreach (var previous in await db.OtpChallenges.Where(item => item.Phone == phone && !item.Used).ToListAsync(ct)) previous.Used = true;
        var challenge = new OtpChallenge { Phone = phone, UserId = $"onboarding:{Guid.NewGuid():N}", PendingCustomerName = fullName, PendingCustomerEmail = email, Code = "123456", ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5) };
        db.OtpChallenges.Add(challenge);
        await db.SaveChangesAsync(ct);
        return Results.Ok(new { challengeId = challenge.Id, expiresAt = challenge.ExpiresAt, demoCode = challenge.Code });
    }

    private static async Task<IResult> RequestRiderOnboardingOtpAsync(RiderOnboardingRequest request, MintoDbContext db, IWebHostEnvironment environment, CancellationToken ct)
    {
        if (!environment.IsDevelopment()) return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "OTP provider is not configured");
        var phone = new string((request.Phone ?? string.Empty).Where(char.IsDigit).ToArray());
        var name = (request.FullName ?? string.Empty).Trim();
        if (phone.Length != 10) return Results.BadRequest(new { error = "Enter a valid 10-digit mobile number." });
        if (name.Length is < 2 or > 100) return Results.BadRequest(new { error = "Enter your full name (2–100 characters)." });
        if (DevUsers.All.Any(user => user.Phone == phone) || await db.Riders.AnyAsync(rider => rider.Phone == phone, ct) || await db.CustomerAccounts.AnyAsync(customer => customer.Phone == phone, ct))
            return Results.Conflict(new { error = "This number already has a MINTO account. Sign in with mobile OTP instead." });
        foreach (var previous in await db.OtpChallenges.Where(item => item.Phone == phone && !item.Used).ToListAsync(ct)) previous.Used = true;
        var challenge = new OtpChallenge { Phone = phone, UserId = $"rider-onboarding:{Guid.NewGuid():N}", PendingCustomerName = name, Code = "123456", ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5) };
        db.OtpChallenges.Add(challenge);
        await db.SaveChangesAsync(ct);
        return Results.Ok(new { challengeId = challenge.Id, expiresAt = challenge.ExpiresAt, demoCode = challenge.Code });
    }

    private static async Task<IResult> VerifyOtpAsync(OtpVerifyRequest request, IConfiguration configuration, IWebHostEnvironment environment, MintoDbContext db, CancellationToken ct)
    {
        if (!environment.IsDevelopment()) return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "OTP provider is not configured");
        var challenge = await db.OtpChallenges.SingleOrDefaultAsync(x => x.Id == request.ChallengeId && !x.Used && x.ExpiresAt > DateTimeOffset.UtcNow, ct);
        if (challenge is null || challenge.Code != request.Code) return Results.Unauthorized();
        challenge.Used = true; await db.SaveChangesAsync(ct);
        if (challenge.UserId.StartsWith("rider-onboarding:", StringComparison.Ordinal))
        {
            var newRider = new Domain.RiderProfile { Id = $"rider-{Guid.NewGuid():N}", Name = challenge.PendingCustomerName!, Phone = challenge.Phone, Vehicle = "", KycStatus = Domain.ReviewStatus.Pending };
            db.Riders.Add(newRider);
            db.RiderApplications.Add(new Domain.RiderApplication { RiderId = newRider.Id, FullName = newRider.Name });
            db.LoginHistory.Add(new Domain.LoginHistory { UserId = newRider.Id });
            await db.SaveChangesAsync(ct);
            var token = CreateRiderToken(newRider, configuration, environment);
            return Results.Ok(new LoginResponse(new JwtSecurityTokenHandler().WriteToken(token), newRider.Id, newRider.Name, $"{newRider.Id}@rider.minto.local", "Rider"));
        }
        var user = DevUsers.All.SingleOrDefault(x => x.Id == challenge.UserId);
        if (user is not null)
        {
            string? storeId = null;
            if (user.Role == "Manager")
            {
                storeId = await db.Stores.OrderBy(x => x.Name).Select(x => x.Id.ToString()).FirstOrDefaultAsync(ct);
                if (storeId is null) return Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Create a store before using the development manager account.");
            }
            var token = CreateToken(user, configuration, environment, storeId);
            return Results.Ok(new LoginResponse(new JwtSecurityTokenHandler().WriteToken(token), user.Id, user.Name, user.Email, user.Role));
        }
        var staff = await db.IdentityAccounts.SingleOrDefaultAsync(x => x.Id == challenge.UserId && x.Phone == challenge.Phone && x.Role == "Picker" && x.Active, ct);
        if (staff is not null)
        {
            db.LoginHistory.Add(new Domain.LoginHistory { UserId = staff.Id });
            await db.SaveChangesAsync(ct);
            var staffToken = CreateIdentityToken(staff, configuration, environment);
            return Results.Ok(new LoginResponse(new JwtSecurityTokenHandler().WriteToken(staffToken), staff.Id, staff.Name, staff.Email, staff.Role));
        }
        var rider = await db.Riders.FindAsync([challenge.UserId], ct);
        if (rider is null)
        {
            var customer = await db.CustomerAccounts.SingleOrDefaultAsync(x => x.Id == challenge.UserId && x.Phone == challenge.Phone, ct);
            if (customer is null && challenge.PendingCustomerName is { Length: > 1 } pendingName)
            {
                customer = new CustomerAccount { FullName = pendingName, Phone = challenge.Phone, Email = challenge.PendingCustomerEmail, PhoneVerified = true, Active = true };
                db.CustomerAccounts.Add(customer);
            }
            if (customer is null || !customer.Active) return Results.Unauthorized();
            customer.PhoneVerified = true;
            db.LoginHistory.Add(new Domain.LoginHistory { UserId = customer.Id });
            await db.SaveChangesAsync(ct);
            var customerToken = CreateCustomerToken(customer, configuration, environment);
            return Results.Ok(new LoginResponse(new JwtSecurityTokenHandler().WriteToken(customerToken), customer.Id, customer.FullName, customer.Email ?? string.Empty, "Customer"));
        }
        var riderToken = CreateRiderToken(rider, configuration, environment);
        return Results.Ok(new LoginResponse(new JwtSecurityTokenHandler().WriteToken(riderToken), rider.Id, rider.Name, $"{rider.Id}@rider.minto.local", "Rider"));
    }

    private static JwtSecurityToken CreateRiderToken(Domain.RiderProfile rider, IConfiguration configuration, IWebHostEnvironment environment)
    {
        var key = RuntimeConfiguration.GetJwtSigningKey(configuration, environment);
        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, rider.Id), new Claim(ClaimTypes.Email, $"{rider.Id}@rider.minto.local"), new Claim(ClaimTypes.Role, "Rider"), new Claim("name", rider.Name) };
        var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256);
        return new JwtSecurityToken("minto", "minto-api", claims, expires: DateTime.UtcNow.AddHours(8), signingCredentials: credentials);
    }

    private static JwtSecurityToken CreateToken(DevUser user, IConfiguration configuration, IWebHostEnvironment environment, string? storeId = null)
    {
        var key = RuntimeConfiguration.GetJwtSigningKey(configuration, environment);
        var claims = new List<Claim> { new Claim(ClaimTypes.NameIdentifier, user.Id), new Claim(ClaimTypes.Email, user.Email), new Claim(ClaimTypes.Role, user.Role), new Claim("name", user.Name) };
        if (user.Role == "Manager" && !string.IsNullOrWhiteSpace(storeId)) claims.Add(new Claim("store_id", storeId));
        var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256);
        return new JwtSecurityToken("minto", "minto-api", claims, expires: DateTime.UtcNow.AddHours(8), signingCredentials: credentials);
    }

    private static JwtSecurityToken CreateCustomerToken(CustomerAccount customer, IConfiguration configuration, IWebHostEnvironment environment)
    {
        var key = RuntimeConfiguration.GetJwtSigningKey(configuration, environment);
        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, customer.Id), new Claim(ClaimTypes.Email, customer.Email ?? string.Empty), new Claim(ClaimTypes.Role, "Customer"), new Claim("name", customer.FullName) };
        var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256);
        return new JwtSecurityToken("minto", "minto-api", claims, expires: DateTime.UtcNow.AddHours(8), signingCredentials: credentials);
    }
}

/// <summary>Login request.</summary>
public sealed record LoginRequest(string Email, string Password);
public sealed record OtpRequest(string Phone);
public sealed record CustomerOnboardingRequest(string FullName, string Phone, string? Email);
public sealed record CustomerProfileRequest(string FullName, string? Email);
public sealed record RiderOnboardingRequest(string FullName, string Phone);
public sealed record OtpVerifyRequest(Guid ChallengeId, string Code);
/// <summary>Login response.</summary>
public sealed record LoginResponse(string AccessToken, string UserId, string Name, string Email, string Role, string? StoreId = null);
public sealed record AdminAuthConfig(bool Enabled, string? Authority, string? ClientId, string? RedirectUri, string? RequiredAcr);
/// <summary>Current-user response.</summary>
public sealed record MeResponse(string UserId, string Email, string Role, string Name);

internal sealed record DevUser(string Id, string Name, string Email, string Password, string Role, string Phone);
internal static class DevUsers
{
    public static readonly DevUser[] All =
    [
        new("customer-1", "Minto Customer", "customer@minto.local", "Minto@123", "Customer", "9876543212"),
        new("picker-1", "Minto Picker", "picker@minto.local", "Minto@123", "Picker", "9876543211"),
        new("rider-1", "Minto Rider", "rider@minto.local", "Minto@123", "Rider", "9876543210"),
        new("manager-1", "Minto Manager", "manager@minto.local", "Minto@123", "Manager", "9876543213"),
        new("admin-1", "Minto Admin", "admin@minto.local", "Minto@123", "Admin", "9876543214")
    ];
}
