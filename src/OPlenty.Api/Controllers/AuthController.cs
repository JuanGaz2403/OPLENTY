using System.Security.Cryptography;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OPlenty.Api.Data;
using OPlenty.Api.Infrastructure;
using OPlenty.Shared.Dtos;

namespace OPlenty.Api.Controllers;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public class AuthController(OPlentyDbContext db, ILogger<AuthController> logger) : ControllerBase
{
    /// <summary>Inicio de sesión simple (demo). Usuarios: admin@tufinca.com / tecnico@tufinca.com — OPlenty2026!</summary>
    [HttpPost("login")]
    [ProducesResponseType<LoginResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<LoginResponseDto>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponseDto>> Login(LoginRequestDto dto, CancellationToken ct)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email, ct);

        if (user is null || !PasswordHasher.Verify(dto.Password, user.PasswordHash))
        {
            logger.LogInformation("Login fallido para {Email}", email);
            return Unauthorized(new LoginResponseDto { Success = false, Message = "Correo o contraseña incorrectos." });
        }

        return Ok(new LoginResponseDto
        {
            Success = true,
            Message = $"Bienvenido, {user.FullName.Split(' ')[0]}.",
            User = user.ToDto(),
            Token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
            ExpiresAt = DateTime.UtcNow.AddHours(8)
        });
    }

    /// <summary>Recuperación de acceso simulada: siempre responde igual para no revelar cuentas existentes.</summary>
    [HttpPost("recover")]
    public async Task<ActionResult<RecoverResponseDto>> Recover(RecoverRequestDto dto, CancellationToken ct)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var exists = await db.Users.AnyAsync(u => u.Email == email, ct);
        logger.LogInformation("Solicitud de recuperación para {Email} (existe: {Exists})", email, exists);

        return Ok(new RecoverResponseDto
        {
            Success = true,
            Message = "Si el correo está registrado, recibirás un enlace para restablecer tu acceso en los próximos minutos."
        });
    }
}
