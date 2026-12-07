namespace NodeQuest.Shared.Models;

/// <summary>
/// Cross-slice contract for the currently signed-in user in the Blazor circuit.
/// </summary>
public interface ICurrentUserService
{
    Guid? UserId { get; }
    string? Email { get; }
    bool IsAuthenticated { get; }
    event Action? OnAuthStateChanged;
}
