using BitmaskAuth.Authorization;
using BitmaskAuth.Data;
using BitmaskAuth.Models;
using BitmaskAuth.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Numerics;

namespace BitmaskAuth.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AdminController(AppDbContext db, BitmaskService bitmask) : ControllerBase
{

    /// GET 
    [HttpGet("permissions")]
    [RequirePermission(skip: true)]
    public async Task<IActionResult> GetPermissions()
    {
        var perms = await db.Permissions
            .OrderBy(p => p.BitPosition)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Module,
                p.Action,
                p.BitPosition,
                BitValue = (1L << Math.Min(p.BitPosition, 62)).ToString(),  // for display
                p.Description
            })
            .ToListAsync();

        return Ok(perms);
    }


    /// GET api/admin/roles
    [HttpGet("roles")]
    [RequirePermission(skip: true)]
    public async Task<IActionResult> GetRoles()
    {
        var roles = await db.Roles.ToListAsync();
        var result = new List<object>();

        foreach (var role in roles)
        {
            var permissions = await bitmask.GetRolePermissionsAsync(role.Id);
            result.Add(new
            {
                role.Id,
                role.Name,
                role.PermissionMask,
                MaskBinary  = ToBinary(role.GetMask()),
                Permissions = permissions
            });
        }

        return Ok(result);
    }

    /// POST api/admin/roles
    [HttpPost("roles")]
    public async Task<IActionResult> CreateRole([FromBody] CreateRoleRequest req)
    {
        if (await db.Roles.AnyAsync(r => r.Name == req.Name))
            return Conflict(new { error = $"Role '{req.Name}' already exists." });

        var role = new Role { Name = req.Name };
        db.Roles.Add(role);
        await db.SaveChangesAsync();
        return Ok(new { role.Id, role.Name, role.PermissionMask });
    }

    /// DELETE api/admin/roles/{id}
    [HttpDelete("roles/{id}")]
    public async Task<IActionResult> DeleteRole(int id)
    {
        var role = await db.Roles.FindAsync(id);
        if (role == null) return NotFound();
        db.Roles.Remove(role);
        await db.SaveChangesAsync();
        return NoContent();
    }

    // ── Grant / Revoke permissions ────────────────────────────────────────────

    /// POST api/admin/roles/{roleId}/grant
    /// Body: { "permissionNames": ["Users.GetAll", "Users.Create"] }
    [HttpPost("roles/{roleId}/grant")]
    [RequirePermission(skip: true)]
    public async Task<IActionResult> GrantPermissions(int roleId, [FromBody] AssignPermissionsRequest req)
    {
        try
        {
            var role        = await bitmask.GrantPermissionsAsync(roleId, req.PermissionNames);
            var permissions = await bitmask.GetRolePermissionsAsync(roleId);
            return Ok(new
            {
                role.Id,
                role.Name,
                role.PermissionMask,
                MaskBinary  = ToBinary(role.GetMask()),
                Permissions = permissions
            });
        }
        catch (KeyNotFoundException ex) { return NotFound(new { error = ex.Message }); }
    }

    /// POST api/admin/roles/{roleId}/revoke
    /// Body: { "permissionNames": ["Users.Delete"] }
    [HttpPost("roles/{roleId}/revoke")]
    public async Task<IActionResult> RevokePermissions(int roleId, [FromBody] AssignPermissionsRequest req)
    {
        try
        {
            var role        = await bitmask.RevokePermissionsAsync(roleId, req.PermissionNames);
            var permissions = await bitmask.GetRolePermissionsAsync(roleId);
            return Ok(new
            {
                role.Id,
                role.Name,
                role.PermissionMask,
                MaskBinary  = ToBinary(role.GetMask()),
                Permissions = permissions
            });
        }
        catch (KeyNotFoundException ex) { return NotFound(new { error = ex.Message }); }
    }


    /// GET api/admin/users
    [HttpGet("users")]
    [RequirePermission(skip: true)]
    public async Task<IActionResult> GetUsers()
    {
        var users = await db.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .Select(u => new
            {
                u.Id,
                u.Username,
                u.Email,
                Roles = u.UserRoles.Select(ur => ur.Role.Name)
            })
            .ToListAsync();

        return Ok(users);
    }

    /// POST api/admin/users/{userId}/roles
    [HttpPost("users/{userId}/roles")]
    public async Task<IActionResult> AssignRole(int userId, [FromBody] AssignRoleRequest req)
    {
        var role = await db.Roles.FirstOrDefaultAsync(r => r.Name == req.RoleName);
        if (role == null) return NotFound(new { error = $"Role '{req.RoleName}' not found." });

        var exists = await db.UserRoles.AnyAsync(ur => ur.UserId == userId && ur.RoleId == role.Id);
        if (!exists)
        {
            db.UserRoles.Add(new UserRole { UserId = userId, RoleId = role.Id });
            await db.SaveChangesAsync();
        }

        return Ok(new { userId, role = role.Name });
    }

    /// DELETE api/admin/users/{userId}/roles/{roleName}
    [HttpDelete("users/{userId}/roles/{roleName}")]
    public async Task<IActionResult> RevokeRole(int userId, string roleName)
    {
        var ur = await db.UserRoles
            .Include(x => x.Role)
            .FirstOrDefaultAsync(x => x.UserId == userId && x.Role.Name == roleName);

        if (ur == null) return NotFound();
        db.UserRoles.Remove(ur);
        await db.SaveChangesAsync();
        return NoContent();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static string ToBinary(BigInteger mask)
    {
        if (mask == BigInteger.Zero) return "0";
        var bits = new System.Text.StringBuilder();
        var tmp  = mask;
        while (tmp > 0) { bits.Insert(0, (tmp & 1) == 1 ? '1' : '0'); tmp >>= 1; }
        return bits.ToString();
    }
}
