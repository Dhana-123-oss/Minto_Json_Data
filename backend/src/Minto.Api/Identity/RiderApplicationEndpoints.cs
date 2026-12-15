using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Minto.Domain;
using Minto.Infrastructure.Persistence;
namespace Minto.Api.Identity;

public static class RiderApplicationEndpoints
{
    private static readonly string[] RequiredDocuments = ["Aadhaar", "PAN", "DrivingLicence", "VehicleRegistration", "Face"];
    private static readonly string[] VehicleDocuments = ["DrivingLicence", "VehicleRegistration"];

    public static IEndpointRouteBuilder MapRiderApplicationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/rider-application").WithTags("Rider onboarding").RequireAuthorization("Rider");
        group.MapGet("", GetApplication);
        group.MapPut("/personal", SavePersonal);
        group.MapPut("/vehicle", SaveVehicle);
        group.MapPut("/bank", SaveBank);
        group.MapPut("/documents/{type}", SaveDocument);
        group.MapPost("/documents/{type}/upload", UploadDocument);
        group.MapPut("/face-selfie", SaveFaceSelfie);
        group.MapPost("/submit", SubmitApplication);
        var review = app.MapGroup("/api/v1/admin/rider-applications").WithTags("Rider application review").RequireAuthorization();
        review.MapGet("/{riderId}", GetForReview);
        return app;
    }

    private static async Task<IResult> GetForReview(string riderId, MintoDbContext db, IDataProtectionProvider protection, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!user.IsInRole("Admin") && !user.IsInRole("Manager")) return Results.Forbid();
        var rider = await db.Riders.FindAsync([riderId], ct); if (rider is null) return Results.NotFound();
        var application = await db.RiderApplications.FindAsync([riderId], ct);
        var storedDocs = await db.KycDocuments.Where(x => x.RiderId == riderId).ToListAsync(ct);
        var docs = storedDocs.Select(x => new { x.Type, documentReference = GetDocumentReference(x.DocumentReference, protection), imageData = GetDocumentData(x.DocumentReference, protection), status = x.Status.ToString(), x.SubmittedAt }).ToList();
        string? selfie = null;
        if (!string.IsNullOrWhiteSpace(application?.FaceImageProtected))
        {
            try { selfie = protection.CreateProtector("Minto.RiderSelfie.v1").Unprotect(application.FaceImageProtected); }
            catch (System.Security.Cryptography.CryptographicException) { }
        }
        var reviewedApplication = application is null ? null : new { application.RiderId, application.FullName, application.DateOfBirth, application.Email, application.Address, application.City, application.PostalCode, application.VehicleType, application.VehicleRegistration, application.BankAccountHolder, bankAccountLast4 = RevealLast4(application.BankAccountProtected, protection), application.BankIfsc, application.Status, application.UpdatedAt, application.SubmittedAt };
        return Results.Ok(new { riderId, rider.Name, rider.Phone, storeId = rider.StoreId, zoneId = rider.ZoneId, kycStatus = rider.KycStatus.ToString(), application = reviewedApplication, documents = docs, selfieImageData = selfie });
    }

    private static async Task<IResult> GetApplication(ClaimsPrincipal user, MintoDbContext db, IDataProtectionProvider protection, CancellationToken ct)
    {
        var id = Actor(user);
        var rider = await db.Riders.FindAsync([id], ct);
        if (rider is null) return Results.NotFound();
        var application = await db.RiderApplications.FindAsync([id], ct);
        if (application is null)
        {
            application = new RiderApplication { RiderId = id, FullName = rider.Name, VehicleType = rider.Vehicle };
            db.RiderApplications.Add(application);
            await db.SaveChangesAsync(ct);
        }
        var docs = await db.KycDocuments.Where(x => x.RiderId == id).OrderBy(x => x.Type).Select(x => new { x.Type, x.Status, x.SubmittedAt }).ToListAsync(ct);
        var submitted = RequiredDocuments.ToDictionary(type => type, type => docs.FirstOrDefault(doc => doc.Type == type)?.Status.ToString() ?? "Missing");
        return Results.Ok(new { application.RiderId, application.FullName, application.DateOfBirth, application.Email, application.Address, application.City, application.PostalCode, application.VehicleType, application.VehicleRegistration, application.BankAccountHolder, bankAccountLast4 = RevealLast4(application.BankAccountProtected, protection), application.BankIfsc, application.Status, application.UpdatedAt, application.SubmittedAt, rider.KycStatus, documents = submitted });
    }

    private static async Task<IResult> SavePersonal(PersonalBody body, ClaimsPrincipal user, MintoDbContext db, CancellationToken ct)
    {
        var id = Actor(user);
        if (string.IsNullOrWhiteSpace(body.FullName) || body.FullName.Trim().Length is < 2 or > 100) return Results.BadRequest(new { error = "Enter your full legal name." });
        if (body.DateOfBirth is null || body.DateOfBirth > DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-18)) return Results.BadRequest(new { error = "Applicants must be at least 18 years old." });
        if (!string.IsNullOrWhiteSpace(body.Email) && !System.Net.Mail.MailAddress.TryCreate(body.Email, out _)) return Results.BadRequest(new { error = "Enter a valid email address." });
        if (string.IsNullOrWhiteSpace(body.Address) || string.IsNullOrWhiteSpace(body.City) || !System.Text.RegularExpressions.Regex.IsMatch(body.PostalCode ?? "", @"^\d{6}$")) return Results.BadRequest(new { error = "Enter your address, city and 6-digit PIN code." });
        var app = await GetOrCreate(id, db, ct);
        app.FullName = body.FullName.Trim(); app.DateOfBirth = body.DateOfBirth; app.Email = body.Email?.Trim(); app.Address = body.Address.Trim(); app.City = body.City.Trim(); app.PostalCode = body.PostalCode;
        app.Status = "InProgress"; app.UpdatedAt = DateTimeOffset.UtcNow;
        var rider = await db.Riders.FindAsync([id], ct); if (rider is not null) rider.Name = app.FullName;
        await db.SaveChangesAsync(ct); return Results.Ok(new { saved = true });
    }

    private static async Task<IResult> SaveVehicle(VehicleBody body, ClaimsPrincipal user, MintoDbContext db, CancellationToken ct)
    {
        var type = (body.VehicleType ?? "").Trim(); var allowed = new[] { "Bicycle", "Bike", "Scooter", "Electric vehicle", "Van" };
        var isBicycle = type.Equals("Bicycle", StringComparison.OrdinalIgnoreCase);
        var registration = body.Registration?.Trim();
        if (!allowed.Contains(type, StringComparer.OrdinalIgnoreCase) || (!isBicycle && string.IsNullOrWhiteSpace(registration)) || (registration?.Length ?? 0) > 20) return Results.BadRequest(new { error = "Choose a vehicle and provide its registration number for motor vehicles." });
        var app = await GetOrCreate(Actor(user), db, ct); app.VehicleType = type; app.VehicleRegistration = isBicycle ? null : registration!.ToUpperInvariant(); app.Status = "InProgress"; app.UpdatedAt = DateTimeOffset.UtcNow;
        var rider = await db.Riders.FindAsync([app.RiderId], ct); if (rider is not null) rider.Vehicle = type;
        await db.SaveChangesAsync(ct); return Results.Ok(new { saved = true });
    }

    private static async Task<IResult> SaveBank(BankBody body, ClaimsPrincipal user, MintoDbContext db, IDataProtectionProvider protection, CancellationToken ct)
    {
        var account = (body.AccountNumber ?? "").Replace(" ", ""); var ifsc = (body.Ifsc ?? "").Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(body.AccountHolder) || body.AccountHolder.Trim().Length > 100 || !System.Text.RegularExpressions.Regex.IsMatch(account, @"^\d{9,18}$") || !System.Text.RegularExpressions.Regex.IsMatch(ifsc, @"^[A-Z]{4}0[A-Z0-9]{6}$"))
            return Results.BadRequest(new { error = "Enter the account holder name, 9–18 digit account number and valid IFSC." });
        var app = await GetOrCreate(Actor(user), db, ct); app.BankAccountHolder = body.AccountHolder.Trim(); app.BankAccountProtected = protection.CreateProtector("Minto.RiderBank.v1").Protect(account); app.BankIfsc = ifsc; app.Status = "InProgress"; app.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct); return Results.Ok(new { saved = true, bankAccountLast4 = account[^4..] });
    }

    private static async Task<IResult> SaveDocument(string type, DocumentBody body, ClaimsPrincipal user, MintoDbContext db, CancellationToken ct)
    {
        if (!RequiredDocuments.Contains(type, StringComparer.OrdinalIgnoreCase)) return Results.BadRequest(new { error = "Unsupported verification type." });
        var reference = (body.Reference ?? "").Trim();
        if (reference.Length is < 2 or > 120) return Results.BadRequest(new { error = "Enter the provider reference or last four characters only. Do not enter a full Aadhaar or PAN number." });
        var id = Actor(user); var docType = RequiredDocuments.First(x => x.Equals(type, StringComparison.OrdinalIgnoreCase));
        if (docType == "Aadhaar" && System.Text.RegularExpressions.Regex.IsMatch(reference, @"^\s*(?:\d[ -]?){12}\s*$")) return Results.BadRequest(new { error = "For privacy, enter only your Aadhaar verification reference or last four digits." });
        if (docType == "PAN" && System.Text.RegularExpressions.Regex.IsMatch(reference, @"^[A-Z]{5}\d{4}[A-Z]$", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) return Results.BadRequest(new { error = "For privacy, enter only your PAN verification reference or last four characters." });
        var doc = await db.KycDocuments.FirstOrDefaultAsync(x => x.RiderId == id && x.Type == docType, ct);
        if (doc is null) db.KycDocuments.Add(new KycDocument { RiderId = id, Type = docType, DocumentReference = reference });
        else { doc.DocumentReference = reference; doc.Status = ReviewStatus.Pending; doc.SubmittedAt = DateTimeOffset.UtcNow; }
        var rider = await db.Riders.FindAsync([id], ct); if (rider is not null && rider.KycStatus != ReviewStatus.Approved) rider.KycStatus = ReviewStatus.Pending;
        var app = await GetOrCreate(id, db, ct); app.Status = "InProgress"; app.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct); return Results.Ok(new { type = docType, status = "Pending" });
    }

    private static async Task<IResult> UploadDocument(string type, DocumentUploadBody body, ClaimsPrincipal user, MintoDbContext db, IDataProtectionProvider protection, CancellationToken ct)
    {
        if (!RequiredDocuments.Contains(type, StringComparer.OrdinalIgnoreCase) || type.Equals("Face", StringComparison.OrdinalIgnoreCase)) return Results.BadRequest(new { error = "Choose a supported identity or vehicle document." });
        if (body.ContentType is not ("image/jpeg" or "image/png" or "application/pdf") || string.IsNullOrWhiteSpace(body.FileData) || body.FileData.Length > 7_100_000) return Results.BadRequest(new { error = "Choose a JPEG, PNG, or PDF no larger than 5 MB." });
        var prefix = $"data:{body.ContentType};base64,";
        if (!body.FileData.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return Results.BadRequest(new { error = "The selected file could not be verified." });
        try { if (Convert.FromBase64String(body.FileData[prefix.Length..]).Length > 5 * 1024 * 1024) return Results.BadRequest(new { error = "Document files must be no larger than 5 MB." }); }
        catch (FormatException) { return Results.BadRequest(new { error = "The selected file is invalid." }); }
        var safeName = Path.GetFileName(body.FileName ?? "document");
        if (safeName.Length > 120) safeName = safeName[^120..];
        var id = Actor(user); var docType = RequiredDocuments.First(x => x.Equals(type, StringComparison.OrdinalIgnoreCase));
        var protectedData = protection.CreateProtector("Minto.RiderKycDocument.v1").Protect(System.Text.Json.JsonSerializer.Serialize(new { name = safeName, contentType = body.ContentType, data = body.FileData }));
        var doc = await db.KycDocuments.FirstOrDefaultAsync(x => x.RiderId == id && x.Type == docType, ct);
        if (doc is null) db.KycDocuments.Add(new KycDocument { RiderId = id, Type = docType, DocumentReference = $"upload:v1:{protectedData}" });
        else { doc.DocumentReference = $"upload:v1:{protectedData}"; doc.Status = ReviewStatus.Pending; doc.SubmittedAt = DateTimeOffset.UtcNow; }
        var rider = await db.Riders.FindAsync([id], ct); if (rider is not null && rider.KycStatus != ReviewStatus.Approved) rider.KycStatus = ReviewStatus.Pending;
        var app = await GetOrCreate(id, db, ct); app.Status = "InProgress"; app.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct); return Results.Ok(new { type = docType, status = "Pending", fileName = safeName });
    }

    private static string GetDocumentReference(string value, IDataProtectionProvider protection)
    {
        if (!value.StartsWith("upload:v1:", StringComparison.Ordinal)) return value;
        try { return JsonDocument.Parse(protection.CreateProtector("Minto.RiderKycDocument.v1").Unprotect(value[10..])).RootElement.GetProperty("name").GetString() ?? "Uploaded document"; }
        catch (Exception ex) when (ex is System.Security.Cryptography.CryptographicException or JsonException or KeyNotFoundException) { return "Encrypted uploaded document"; }
    }

    private static string? GetDocumentData(string value, IDataProtectionProvider protection)
    {
        if (!value.StartsWith("upload:v1:", StringComparison.Ordinal)) return null;
        try { return JsonDocument.Parse(protection.CreateProtector("Minto.RiderKycDocument.v1").Unprotect(value[10..])).RootElement.GetProperty("data").GetString(); }
        catch (Exception ex) when (ex is System.Security.Cryptography.CryptographicException or JsonException or KeyNotFoundException) { return null; }
    }

    private static async Task<IResult> SaveFaceSelfie(FaceSelfieBody body, ClaimsPrincipal user, MintoDbContext db, IDataProtectionProvider protection, CancellationToken ct)
    {
        var data = body.ImageData ?? "";
        if (!(data.StartsWith("data:image/jpeg;base64,", StringComparison.OrdinalIgnoreCase) || data.StartsWith("data:image/png;base64,", StringComparison.OrdinalIgnoreCase))) return Results.BadRequest(new { error = "Provide a JPEG or PNG selfie captured on your device." });
        if (data.Length > 7_000_000) return Results.BadRequest(new { error = "Selfie must be smaller than 5 MB." });
        try { _ = Convert.FromBase64String(data[(data.IndexOf(',') + 1)..]); } catch (FormatException) { return Results.BadRequest(new { error = "The selfie image is invalid." }); }
        var id = Actor(user); var app = await GetOrCreate(id, db, ct);
        app.FaceImageProtected = protection.CreateProtector("Minto.RiderSelfie.v1").Protect(data);
        var doc = await db.KycDocuments.FirstOrDefaultAsync(x => x.RiderId == id && x.Type == "Face", ct);
        if (doc is null) db.KycDocuments.Add(new KycDocument { RiderId = id, Type = "Face", DocumentReference = "Encrypted selfie submitted for manual review" });
        else { doc.DocumentReference = "Encrypted selfie submitted for manual review"; doc.Status = ReviewStatus.Pending; doc.SubmittedAt = DateTimeOffset.UtcNow; }
        app.Status = "InProgress"; app.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct); return Results.Ok(new { type = "Face", status = "Pending" });
    }

    private static async Task<IResult> SubmitApplication(ClaimsPrincipal user, MintoDbContext db, CancellationToken ct)
    {
        var id = Actor(user); var app = await GetOrCreate(id, db, ct);
        var isBicycle = string.Equals(app.VehicleType, "Bicycle", StringComparison.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(app.FullName) || app.DateOfBirth is null || string.IsNullOrWhiteSpace(app.Address) || string.IsNullOrWhiteSpace(app.City) || !System.Text.RegularExpressions.Regex.IsMatch(app.PostalCode ?? "", @"^\d{6}$") || string.IsNullOrWhiteSpace(app.VehicleType) || (!isBicycle && string.IsNullOrWhiteSpace(app.VehicleRegistration)) || string.IsNullOrWhiteSpace(app.BankAccountHolder) || string.IsNullOrWhiteSpace(app.BankAccountProtected) || string.IsNullOrWhiteSpace(app.BankIfsc))
            return Results.Conflict(new { error = "Complete personal details, vehicle and bank account before submitting." });
        var docs = await db.KycDocuments.Where(x => x.RiderId == id).Select(x => x.Type).ToListAsync(ct);
        var requiredDocuments = isBicycle
            ? RequiredDocuments.Except(VehicleDocuments, StringComparer.OrdinalIgnoreCase).ToArray()
            : RequiredDocuments;
        var missing = requiredDocuments.Where(type => !docs.Contains(type)).ToArray();
        if (missing.Length > 0) return Results.Conflict(new { error = "Submit all verification references before sending your application.", missing });
        app.Status = "Submitted"; app.SubmittedAt = DateTimeOffset.UtcNow; app.UpdatedAt = app.SubmittedAt.Value;
        var rider = await db.Riders.FindAsync([id], ct); if (rider is not null) rider.KycStatus = ReviewStatus.Pending;
        await db.SaveChangesAsync(ct); return Results.Ok(new { app.Status, app.SubmittedAt });
    }

    private static async Task<RiderApplication> GetOrCreate(string id, MintoDbContext db, CancellationToken ct)
    {
        var app = await db.RiderApplications.FindAsync([id], ct);
        if (app is not null) return app;
        var rider = await db.Riders.FindAsync([id], ct) ?? throw new KeyNotFoundException("Rider account was not found.");
        app = new RiderApplication { RiderId = id, FullName = rider.Name, VehicleType = rider.Vehicle };
        db.RiderApplications.Add(app); return app;
    }

    private static string Actor(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException();
    private static string? RevealLast4(string? protectedValue, IDataProtectionProvider protection) { if (string.IsNullOrWhiteSpace(protectedValue)) return null; try { var value = protection.CreateProtector("Minto.RiderBank.v1").Unprotect(protectedValue); return value.Length >= 4 ? value[^4..] : null; } catch (System.Security.Cryptography.CryptographicException) { return null; } }
    public sealed record PersonalBody(string FullName, DateOnly? DateOfBirth, string? Email, string Address, string City, string PostalCode);
    public sealed record VehicleBody(string VehicleType, string? Registration);
    public sealed record BankBody(string AccountHolder, string AccountNumber, string Ifsc);
    public sealed record DocumentBody(string Reference);
    public sealed record DocumentUploadBody(string? FileName, string? ContentType, string? FileData);
    public sealed record FaceSelfieBody(string ImageData);
}
