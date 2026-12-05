using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CARD_system.Models;

namespace CARD_system.Services;

/// <summary>Thrown when the backend rejects our JWT (expired / invalid / not an admin).</summary>
public class BackendUnauthorizedException : Exception { }

/// <summary>Claim names we store in the auth cookie.</summary>
public static class AuthClaims
{
    public const string Token = "backend_token";
}

/// <summary>
/// The only place the MVC frontend talks to the Spring Boot backend.
/// Controllers call this; they never build HTTP requests themselves.
/// The admin's JWT lives in the auth cookie and is attached here automatically.
/// </summary>
public class BackendApiClient
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;
    private readonly IHttpContextAccessor _ctx;

    public BackendApiClient(HttpClient http, IHttpContextAccessor ctx)
    {
        _http = http;
        _ctx = ctx;
    }

    private string? Token => _ctx.HttpContext?.User.FindFirst(AuthClaims.Token)?.Value;

    // ---------- Auth ----------

    public async Task<LoginResult?> LoginAsync(string username, string password, CancellationToken ct = default)
    {
        var response = await _http.PostAsJsonAsync("api/auth/login", new { username, password }, ct);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }
        return await response.Content.ReadFromJsonAsync<LoginResult>(Json, ct);
    }

    // ---------- Users ----------

    public async Task<List<UserDto>> GetUsersAsync(CancellationToken ct = default)
        => await GetAsync<List<UserDto>>("api/users", ct) ?? [];

    public async Task<UserDto?> GetUserAsync(int id, CancellationToken ct = default)
    {
        using var res = await SendAsync(HttpMethod.Get, $"api/users/{id}", null, ct);
        if (res.StatusCode == HttpStatusCode.NotFound) return null;
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<UserDto>(Json, ct);
    }

    public Task<ApiResult> CreateUserAsync(UserFormModel f, CancellationToken ct = default)
        => WriteAsync(HttpMethod.Post, "api/users", new { firstName = f.FirstName, lastName = f.LastName, role = f.Role }, ct);

    public Task<ApiResult> UpdateUserAsync(int id, UserFormModel f, CancellationToken ct = default)
        => WriteAsync(HttpMethod.Put, $"api/users/{id}", new { firstName = f.FirstName, lastName = f.LastName, role = f.Role }, ct);

    public Task<ApiResult> DeactivateUserAsync(int id, CancellationToken ct = default)
        => WriteAsync(HttpMethod.Post, $"api/users/{id}/deactivate", null, ct);

    // ---------- Credentials ----------

    public async Task<List<CredentialDto>> GetCredentialsAsync(int userId, CancellationToken ct = default)
        => await GetAsync<List<CredentialDto>>($"api/users/{userId}/credentials", ct) ?? [];

    /// <summary>
    /// The backend only exposes credentials per user, so the all-credentials view fans out one call per user.
    /// Fine for a door with a handful of people; revisit if the user list ever gets large.
    /// </summary>
    public async Task<List<CredentialRow>> GetAllCredentialsAsync(IReadOnlyList<UserDto> users, CancellationToken ct = default)
    {
        var lists = await Task.WhenAll(users.Select(u => GetCredentialsAsync(u.Id, ct)));
        return users
            .Select((u, i) => (User: u, Creds: lists[i]))
            .SelectMany(x => x.Creds.Select(c => new CredentialRow(x.User.Id, x.User.FullName, x.User.Active, c)))
            .OrderBy(r => r.UserName).ThenBy(r => r.Credential.Type).ThenBy(r => r.Credential.Index)
            .ToList();
    }

    public Task<ApiResult> AddCredentialAsync(CredentialFormModel f, CancellationToken ct = default)
        => WriteAsync(HttpMethod.Post, "api/credentials",
            new { userId = f.UserId, type = f.Type, index = f.Index, cardUid = string.IsNullOrWhiteSpace(f.CardUid) ? null : f.CardUid.Trim() }, ct);

    public Task<ApiResult> DeleteCredentialAsync(int id, CancellationToken ct = default)
        => WriteAsync(HttpMethod.Delete, $"api/credentials/{id}", null, ct);

    // ---------- Device ----------

    public async Task<DeviceStatusDto> GetDeviceStatusAsync(CancellationToken ct = default)
        => await GetAsync<DeviceStatusDto>("api/device/status", ct) ?? new DeviceStatusDto(null, null, null, null);

    public Task<ApiResult> LockAsync(CancellationToken ct = default)
        => WriteAsync(HttpMethod.Post, "api/device/lock", null, ct);

    public Task<ApiResult> UnlockAsync(CancellationToken ct = default)
        => WriteAsync(HttpMethod.Post, "api/device/unlock", null, ct);

    // ---------- Access logs ----------

    public async Task<PagedResult<AccessLogDto>> GetAccessLogsAsync(int page, int size, CancellationToken ct = default)
    {
        using var res = await SendAsync(HttpMethod.Get, $"api/access-logs?page={page}&size={size}", null, ct);
        res.EnsureSuccessStatusCode();
        using var doc = await JsonDocument.ParseAsync(await res.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        var root = doc.RootElement;

        var items = root.GetProperty("content").Deserialize<List<AccessLogDto>>(Json) ?? [];

        // Spring's page metadata is either at the top level or nested under "page", depending on version. Handle both.
        var meta = root.TryGetProperty("page", out var nested) && nested.ValueKind == JsonValueKind.Object ? nested : root;
        var number = meta.TryGetProperty("number", out var n) ? n.GetInt32() : page;
        var totalPages = meta.TryGetProperty("totalPages", out var tp) ? tp.GetInt32() : 1;
        var totalElements = meta.TryGetProperty("totalElements", out var te) ? te.GetInt64() : items.Count;

        return new PagedResult<AccessLogDto>(items, number, Math.Max(totalPages, 1), totalElements);
    }

    // ---------- Plumbing ----------

    private async Task<T?> GetAsync<T>(string path, CancellationToken ct)
    {
        using var res = await SendAsync(HttpMethod.Get, path, null, ct);
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<T>(Json, ct);
    }

    private async Task<ApiResult> WriteAsync(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        using var res = await SendAsync(method, path, body, ct);
        if (res.IsSuccessStatusCode) return ApiResult.Success;

        string? detail = null;
        try
        {
            using var doc = await JsonDocument.ParseAsync(await res.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
            if (doc.RootElement.TryGetProperty("detail", out var d)) detail = d.GetString();
        }
        catch (JsonException) { /* body wasn't JSON, fall back below */ }

        return new ApiResult(false, detail ?? $"Backend returned {(int)res.StatusCode} {res.ReasonPhrase}.");
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, path);
        if (Token is { } token)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        var response = await _http.SendAsync(request, ct);
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            response.Dispose();
            throw new BackendUnauthorizedException();
        }
        return response;
    }
}
