using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using NodeQuest.Features.Auth.Models;
using NodeQuest.Shared.Models;

namespace NodeQuest.Features.Auth.Services;

public sealed class AuthSessionService(ProtectedLocalStorage storage) : ICurrentUserService
{
    private const string StorageKey = "nodequest.auth";
    private AuthSession? _session;
    private bool _hydrated;

    public Guid? UserId => _session?.UserId;
    public string? Email => _session?.Email;
    public bool IsAuthenticated => _session is not null;
    public event Action? OnAuthStateChanged;

    public async Task EnsureHydratedAsync()
    {
        if (_hydrated) return;
        _hydrated = true;

        try
        {
            var result = await storage.GetAsync<AuthSession>(StorageKey);
            if (result.Success && result.Value is not null)
            {
                _session = result.Value;
                OnAuthStateChanged?.Invoke();
            }
        }
        catch
        {
            // Ignore prerender or tampered storage errors
        }
    }

    public async Task SetSessionAsync(AuthSession session)
    {
        _session = session;
        _hydrated = true;
        try
        {
            await storage.SetAsync(StorageKey, session);
        }
        catch
        {
            // Ignore during prerender
        }
        OnAuthStateChanged?.Invoke();
    }

    public async Task SignOutAsync()
    {
        _session = null;
        try
        {
            await storage.DeleteAsync(StorageKey);
        }
        catch
        {
            // Ignore during prerender
        }
        OnAuthStateChanged?.Invoke();
    }
}
