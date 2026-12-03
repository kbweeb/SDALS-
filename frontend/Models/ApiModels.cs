using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CARD_system.Models;

// ---- Shapes returned by the Spring Boot backend (see backend/.../dto/Dtos.java) ----
// Enums arrive as strings (ADMIN, AUTHORIZED, ...), so we keep them as strings here.

public record UserDto(int Id, string FirstName, string LastName, string Role, bool Active, DateTime CreatedAt)
{
    public string FullName => $"{FirstName} {LastName}";
}

public record CredentialDto(int Id, int UserId, string Type, int Index, string? CardUid);

public record AccessLogDto(int Id, int? UserId, string? UserName, string Method, string Status, DateTime LoggedAt);

public record DeviceStatusDto(string? LockState, int? Battery, int? LinkQuality, DateTimeOffset? LastSeen);

public record LoginResult(string Token, long ExpiresInSeconds);

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int TotalPages, long TotalElements);

/// <summary>Result of a write call (POST/PUT/DELETE) so controllers can show the backend's error text.</summary>
public record ApiResult(bool Ok, string? Error = null)
{
    public static readonly ApiResult Success = new(true);
}

// ---- Form / page models ----

public class LoginViewModel
{
    [Required] public string Username { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    public string? ReturnUrl { get; set; }
}

public class UserFormModel
{
    public int? Id { get; set; }

    [Required, StringLength(50), Display(Name = "First name")]
    public string FirstName { get; set; } = "";

    [Required, StringLength(50), Display(Name = "Last name")]
    public string LastName { get; set; } = "";

    [Required]
    public string Role { get; set; } = "STUDENT";
}

public class CredentialFormModel
{
    [Required] public int UserId { get; set; }

    [Required] public string Type { get; set; } = "FINGERPRINT";

    [Required, Range(0, int.MaxValue), Display(Name = "Slot index on the lock")]
    public int? Index { get; set; }

    [Display(Name = "Card UID")]
    public string? CardUid { get; set; }
}

public class DashboardViewModel
{
    public DeviceStatusDto? Device { get; set; }
    public IReadOnlyList<AccessLogDto> Recent { get; set; } = [];
    public int TotalUsers { get; set; }
    public int ActiveUsers { get; set; }
    public int CredentialCount { get; set; }
    public int Granted { get; set; }
    public int Denied { get; set; }
    public int Tamper { get; set; }
}

/// <summary>One row on the all-credentials page: a lock slot plus who owns it.</summary>
public record CredentialRow(int UserId, string UserName, bool UserActive, CredentialDto Credential);

public record StatCardModel(string Label, string Value, string Hint, string Icon, string Tone);

public class UserDetailsViewModel
{
    public required UserDto User { get; set; }
    public IReadOnlyList<CredentialDto> Credentials { get; set; } = [];
    public CredentialFormModel NewCredential { get; set; } = new();
}

public static class Lookups
{
    public static readonly string[] Roles = ["ADMIN", "STUDENT", "GUEST"];
    public static readonly string[] CredentialTypes = ["FINGERPRINT", "RFID_CARD", "PASSWORD"];

    public static string StatusBadge(string status) => status switch
    {
        "AUTHORIZED" => "pill pill-ok",
        "DENIED" => "pill pill-bad",
        "TAMPER" => "pill pill-warn",
        _ => "pill pill-neutral"
    };

    public static string StatusIcon(string status) => status switch
    {
        "AUTHORIZED" => "i-check",
        "DENIED" => "i-ban",
        "TAMPER" => "i-alert",
        _ => "i-activity"
    };

    public static string RoleBadge(string role) => role == "ADMIN" ? "pill pill-brand" : "pill pill-neutral";

    private static readonly Dictionary<string, string> Labels = new()
    {
        ["RFID"] = "RFID",
        ["PIN"] = "PIN",
        ["RFID_CARD"] = "RFID card",
        ["FINGERPRINT"] = "Fingerprint",
        ["PASSWORD"] = "Password / PIN",
    };

    /// <summary>Turns backend enum text (RFID_CARD, AUTHORIZED) into something readable.</summary>
    public static string Pretty(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        if (Labels.TryGetValue(value, out var label)) return label;
        var spaced = value.Replace('_', ' ').ToLowerInvariant();
        return char.ToUpperInvariant(spaced[0]) + spaced[1..];
    }

    public static List<SelectListItem> RoleItems =>
        Roles.Select(r => new SelectListItem(Pretty(r), r)).ToList();

    public static List<SelectListItem> CredentialTypeItems =>
        CredentialTypes.Select(t => new SelectListItem(Pretty(t), t)).ToList();

    public static string Initials(string? first, string? last)
    {
        var a = string.IsNullOrWhiteSpace(first) ? "" : first.Trim()[..1];
        var b = string.IsNullOrWhiteSpace(last) ? "" : last.Trim()[..1];
        var r = (a + b).ToUpperInvariant();
        return r.Length == 0 ? "?" : r;
    }

    public static string InitialsFromFullName(string? full)
    {
        var parts = (full ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 0 ? "?" : Initials(parts[0], parts.Length > 1 ? parts[^1] : null);
    }
}
