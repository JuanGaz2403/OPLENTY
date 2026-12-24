using System.ComponentModel.DataAnnotations;
using OPlenty.Shared.Enums;

namespace OPlenty.Shared.Dtos;

public class LoginRequestDto
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public class LoginResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public UserDto? User { get; set; }
    /// <summary>Token opaco de sesión para demo (no JWT).</summary>
    public string? Token { get; set; }
    public DateTime? ExpiresAt { get; set; }
}

public class UserDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    /// <summary>Iniciales para el avatar (p. ej. "MR").</summary>
    public string Initials { get; set; } = string.Empty;
}

public class RecoverRequestDto
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
}

public class RecoverResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
}
