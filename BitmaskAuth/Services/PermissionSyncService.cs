using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BitmaskAuth.Data;
using BitmaskAuth.Models;

namespace BitmaskAuth.Services;

/// <summary>
/// Runs at startup — scans all controllers/actions and assigns ordered bit positions.
///
/// Rules:
///   - Permissions are sorted by: Module name (A→Z) then Action name (A→Z)
///   - Each new permission gets the NEXT available BitPosition (max + 1)
///   - Existing permissions NEVER change their BitPosition — masks stay valid
///   - New permissions are always appended at the end
/// </summary>
public class PermissionSyncService(AppDbContext db, ILogger<PermissionSyncService> logger)
{
    public async Task SyncAsync(Assembly assembly)
    {
        // 1. Discover all permissions from controllers
        var discovered = DiscoverPermissions(assembly);

        // 2. Load existing from DB
        var existing = await db.Permissions
            .OrderBy(p => p.BitPosition)
            .ToListAsync();

        var existingNames = existing.Select(p => p.Name).ToHashSet();

        // 3. Find new ones not yet in DB
        var newPerms = discovered
            .Where(d => !existingNames.Contains(d.Name))
            .OrderBy(p => p.Module)
            .ThenBy(p => p.Action)
            .ToList();

        if (newPerms.Count == 0)
        {
            logger.LogInformation("✅ Bitmask permissions up to date. No new permissions.");
            return;
        }

        // 4. Assign next available BitPositions (append after last existing)
        int nextBit = existing.Count == 0 ? 0 : existing.Max(p => p.BitPosition) + 1;

        foreach (var perm in newPerms)
        {
            perm.BitPosition = nextBit++;
        }

        db.Permissions.AddRange(newPerms);
        await db.SaveChangesAsync();

        logger.LogInformation("✅ Auto-synced {Count} new permission(s):", newPerms.Count);
        foreach (var p in newPerms)
            logger.LogInformation("   bit {Bit} → {Name}  (value = 1 << {Bit} = {Val})",
                p.BitPosition, p.Name, p.BitPosition, 1L << Math.Min(p.BitPosition, 62));
    }

    private static List<Permission> DiscoverPermissions(Assembly assembly)
    {
        var permissions = new List<Permission>();

        var controllers = assembly.GetTypes()
            .Where(t => !t.IsAbstract
                     && !t.IsInterface
                     && t.IsSubclassOf(typeof(ControllerBase)));

        foreach (var controller in controllers)
        {
            var module = controller.Name.Replace("Controller", "");
            if (string.IsNullOrEmpty(module)) continue;

            var actions = controller
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(m => !m.IsSpecialName
                         && m.GetCustomAttribute<NonActionAttribute>() == null);

            foreach (var action in actions)
            {
                var actionName = action.GetCustomAttribute<ActionNameAttribute>()?.Name ?? action.Name;
                if (actionName.EndsWith("Async")) actionName = actionName[..^5];

                var name = $"{module}.{actionName}";
                if (permissions.Any(p => p.Name == name)) continue;

                permissions.Add(new Permission
                {
                    Name        = name,
                    Module      = module,
                    Action      = actionName,
                    Description = $"Auto-discovered: {module} → {actionName}"
                    // BitPosition assigned later in SyncAsync
                });
            }
        }

        return permissions;
    }
}
