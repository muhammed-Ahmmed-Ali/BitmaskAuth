using System.Numerics;
using Microsoft.EntityFrameworkCore;
using BitmaskAuth.Data;
using BitmaskAuth.Models;

namespace BitmaskAuth.Services;

/// <summary>
/// Core bitmask operations.
///
/// How it works:
///   Each permission has a fixed BitPosition (e.g. 0, 1, 2, 3 ...)
///   A Role stores a single hex string = OR of all granted permission bits.
///
///   Grant  : mask |=  (1 << BitPosition)
///   Revoke : mask &= ~(1 << BitPosition)
///   Check  : (mask &   (1 << BitPosition)) != 0
///
/// Example with 4 permissions:
///   Users.GetAll  → bit 0 → value 1
///   Users.Create  → bit 1 → value 2
///   Users.Update  → bit 2 → value 4
///   Users.Delete  → bit 3 → value 8
///
///   Role "Editor" gets GetAll + Create + Update:
///   mask = 1 | 2 | 4 = 7 = "7" in hex → stored in DB
/// </summary>
public class BitmaskService(AppDbContext db)
{

    public async Task<Role> GrantPermissionsAsync(int roleId, IEnumerable<string> permissionNames)
    {
        var role = await db.Roles.FindAsync(roleId)
            ?? throw new KeyNotFoundException($"Role {roleId} not found.");

        var permissions = await db.Permissions
            .Where(p => permissionNames.Contains(p.Name))
            .ToListAsync();

        var mask = role.GetMask();
        foreach (var p in permissions)
            mask |= p.BitValue;          // turn ON the bit

        role.SetMask(mask);
        await db.SaveChangesAsync();
        return role;
    }


    public async Task<Role> RevokePermissionsAsync(int roleId, IEnumerable<string> permissionNames)
    {
        var role = await db.Roles.FindAsync(roleId)
            ?? throw new KeyNotFoundException($"Role {roleId} not found.");

        var permissions = await db.Permissions
            .Where(p => permissionNames.Contains(p.Name))
            .ToListAsync();

        var mask = role.GetMask();
        foreach (var p in permissions)
            mask &= ~p.BitValue;         // turn OFF the bit

        role.SetMask(mask);
        await db.SaveChangesAsync();
        return role;
    }


    public async Task<bool> UserHasPermissionAsync(int userId, string permissionName)
    {
        var permission = await db.Permissions
            .FirstOrDefaultAsync(p => p.Name == permissionName);

        if (permission == null) return false;

        // Get all roles for this user, OR their masks together
        var userMask = await GetUserMaskAsync(userId);

        // Check: is this permission's bit ON in the combined mask?
        return (userMask & permission.BitValue) != BigInteger.Zero;
    }

    // ── Get combined mask for a user (OR of all role masks) ──────────────────

    public async Task<BigInteger> GetUserMaskAsync(int userId)
    {
        var roleMasks = await db.UserRoles
            .Where(ur => ur.UserId == userId)
            .Select(ur => ur.Role.PermissionMask)
            .ToListAsync();

        var combined = BigInteger.Zero;
        foreach (var hex in roleMasks)
        {
            if (!string.IsNullOrEmpty(hex) && hex != "0")
                combined |= BigInteger.Parse(hex, System.Globalization.NumberStyles.HexNumber);
        }

        return combined;
    }

    // ── Get all permission names a user has ───────────────────────────────────

    public async Task<List<string>> GetUserPermissionsAsync(int userId)
    {
        var userMask = await GetUserMaskAsync(userId);
        if (userMask == BigInteger.Zero) return [];

        var allPermissions = await db.Permissions
            .OrderBy(p => p.BitPosition)
            .ToListAsync();

        return allPermissions
            .Where(p => (userMask & p.BitValue) != BigInteger.Zero)
            .Select(p => p.Name)
            .ToList();
    }

    // ── Get all permission names a role has ───────────────────────────────────

    public async Task<List<string>> GetRolePermissionsAsync(int roleId)
    {
        var role = await db.Roles.FindAsync(roleId);
        if (role == null) return [];

        var mask = role.GetMask();
        if (mask == BigInteger.Zero) return [];

        var allPermissions = await db.Permissions
            .OrderBy(p => p.BitPosition)
            .ToListAsync();

        return allPermissions
            .Where(p => (mask & p.BitValue) != BigInteger.Zero)
            .Select(p => p.Name)
            .ToList();
    }
}
