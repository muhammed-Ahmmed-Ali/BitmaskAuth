using System.Numerics;
using Microsoft.EntityFrameworkCore;
using BitmaskAuth.Data;
using BitmaskAuth.Models;

namespace BitmaskAuth.Services;


public class BitmaskService(AppDbContext db)
{

    public async Task<Role> GrantPermissionsAsync(int roleId, IEnumerable<string> permissionNames)
    {
        var role = await db.Roles.FindAsync(roleId)
            ?? throw new Exception($"Role {roleId} not found.");

        var permissions = await db.Permissions
            .Where(p => permissionNames.Contains(p.Name))
            .ToListAsync();

        var mask = role.GetMask();
        foreach (var p in permissions)
            mask |= p.BitValue;          

        role.SetMask(mask);
        await db.SaveChangesAsync();
        return role;
    }


    public async Task<Role> RevokePermissionsAsync(int roleId, IEnumerable<string> permissionNames)
    {
        var role = await db.Roles.FindAsync(roleId)
            ?? throw new Exception($"Role {roleId} not found.");

        var permissions = await db.Permissions
            .Where(p => permissionNames.Contains(p.Name))
            .ToListAsync();

        var mask = role.GetMask();
        foreach (var p in permissions)
            mask &= ~p.BitValue;        

        role.SetMask(mask);
        await db.SaveChangesAsync();
        return role;
    }


    public async Task<bool> UserHasPermissionAsync(int userId, string permissionName)
    {
        var permission = await db.Permissions
            .FirstOrDefaultAsync(p => p.Name == permissionName);

        if (permission == null) return false;

        var userMask = await GetUserMaskAsync(userId);

        return (userMask & permission.BitValue) != BigInteger.Zero;
    }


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
