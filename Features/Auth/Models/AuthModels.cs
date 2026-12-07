using System.ComponentModel.DataAnnotations;

namespace NodeQuest.Features.Auth.Models;

public sealed record AuthSession(Guid UserId, string Email, string AccessToken);

public sealed class LoginRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(6)]
    public string Password { get; set; } = string.Empty;
}

public sealed class RegisterRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(6)]
    public string Password { get; set; } = string.Empty;

    [Required, Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public sealed record AuthResult(bool Success, AuthSession? Session = null, string? Message = null);
