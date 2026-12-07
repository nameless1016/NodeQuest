using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using NodeQuest.Features.Auth.Models;

namespace NodeQuest.Features.Auth.Services;

public sealed class SupabaseAuthService(HttpClient httpClient, IConfiguration configuration)
{
    private string BaseUrl => (configuration["Supabase:Url"] ?? "").TrimEnd('/');
    private string AnonKey => configuration["Supabase:AnonKey"] ?? "";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(BaseUrl) && !string.IsNullOrWhiteSpace(AnonKey);

    public async Task<AuthResult> SignInAsync(LoginRequest request, CancellationToken ct = default)
    {
        if (!IsConfigured)
            return new AuthResult(false, Message: "Supabase is not configured. Set Supabase:Url and Supabase:AnonKey in user-secrets or environment variables.");

        using var msg = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}/auth/v1/token?grant_type=password");
        msg.Headers.Add("apikey", AnonKey);
        msg.Content = JsonContent.Create(new { email = request.Email.Trim(), password = request.Password });

        using var res = await httpClient.SendAsync(msg, ct);
        var json = await res.Content.ReadAsStringAsync(ct);

        if (!res.IsSuccessStatusCode)
            return new AuthResult(false, Message: ExtractError(json, "Invalid email or password."));

        var session = ParseSession(json);
        return session is not null
            ? new AuthResult(true, session)
            : new AuthResult(false, Message: "Could not parse Supabase session response.");
    }

    public async Task<AuthResult> SignUpAsync(RegisterRequest request, CancellationToken ct = default)
    {
        if (!IsConfigured)
            return new AuthResult(false, Message: "Supabase is not configured. Set Supabase:Url and Supabase:AnonKey in user-secrets or environment variables.");

        using var msg = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}/auth/v1/signup");
        msg.Headers.Add("apikey", AnonKey);
        msg.Content = JsonContent.Create(new { email = request.Email.Trim(), password = request.Password });

        using var res = await httpClient.SendAsync(msg, ct);
        var json = await res.Content.ReadAsStringAsync(ct);

        if (!res.IsSuccessStatusCode)
            return new AuthResult(false, Message: ExtractError(json, "Registration failed."));

        var session = ParseSession(json);
        if (session is not null)
            return new AuthResult(true, session, "Account created and signed in.");

        return new AuthResult(true, null, "Account created! Please check your email to confirm before signing in.");
    }

    private static AuthSession? ParseSession(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        if (!root.TryGetProperty("access_token", out var tokenEl))
            return null;

        var token = tokenEl.GetString();
        if (string.IsNullOrWhiteSpace(token)) return null;

        if (!root.TryGetProperty("user", out var userEl))
            return null;

        var idStr = userEl.TryGetProperty("id", out var idEl) ? idEl.GetString() : null;
        var email = userEl.TryGetProperty("email", out var emailEl) ? emailEl.GetString() : null;

        if (!Guid.TryParse(idStr, out var userId) || string.IsNullOrWhiteSpace(email))
            return null;

        return new AuthSession(userId, email, token);
    }

    private static string ExtractError(string json, string fallback)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.TryGetProperty("error_description", out var desc) && desc.GetString() is { Length: > 0 } s1)
                return s1;
            if (root.TryGetProperty("msg", out var msg) && msg.GetString() is { Length: > 0 } s2)
                return s2;
            if (root.TryGetProperty("message", out var m) && m.GetString() is { Length: > 0 } s3)
                return s3;
        }
        catch
        {
            // Ignore invalid JSON
        }
        return fallback;
    }
}
