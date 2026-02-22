using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BitmaskAuth.Authorization;
using BitmaskAuth.Data;
using BitmaskAuth.Models;
using BitmaskAuth.Services;

namespace BitmaskAuth.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(AppDbContext db, JwtService jwt, BitmaskService bitmask) : ControllerBase
{
    [HttpPost("register")]
    [RequirePermission(skip: true)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest req)
    {
        if (await db.Users.AnyAsync(u => u.Email == req.Email))
            return Conflict(new { error = "Email already in use." });

        var user = new User
        {
            Username     = req.Username,
            Email        = req.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password)
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return Ok(new { user.Id, user.Username, user.Email });
    }

    [HttpPost("login")]
    [RequirePermission(skip: true)]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == req.Email);
        if (user == null || !BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
            return Unauthorized(new { error = "Invalid email or password." });

        return Ok(new { token = jwt.GenerateToken(user), user.Id, user.Username, user.Email });
    }

    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var id = User.Claims.FirstOrDefault(c => c.Type == "userId")?.Value;
        if (!int.TryParse(id, out var userId)) return Unauthorized();

        var user = await db.Users.FindAsync(userId);
        if (user == null) return NotFound();

        var permissions = await bitmask.GetUserPermissionsAsync(userId);
        var userMask    = await bitmask.GetUserMaskAsync(userId);

        return Ok(new
        {
            user.Id,
            user.Username,
            user.Email,
            Permissions = permissions,
            MaskHex     = userMask.ToString("X"),   // e.g. "1D"
            MaskBinary  = Convert.ToString((long)userMask, 2).PadLeft(permissions.Count, '0') // e.g. "011101"
        });
    }
}
