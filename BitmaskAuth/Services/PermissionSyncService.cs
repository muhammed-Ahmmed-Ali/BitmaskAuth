using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BitmaskAuth.Data;
using BitmaskAuth.Models;

namespace BitmaskAuth.Services;

public class PermissionSyncService(AppDbContext db)
{
    public async Task SyncAsync(Assembly assembly)
    {
        var discovered = DiscoverPermissions(assembly);

        var existing = await db.Permissions
            .OrderBy(p => p.BitPosition)
            .ToListAsync();

        var existingNames = existing.Select(p => p.Name).ToHashSet();

        var newPerms = discovered
            .Where(d => !existingNames.Contains(d.Name))
            .OrderBy(p => p.Module)
            .ThenBy(p => p.Action)
            .ToList();

        if (newPerms.Count == 0)
        {
            return;
        }

        int nextBit = existing.Count == 0 ? 0 : existing.Max(p => p.BitPosition) + 1;

        foreach (var perm in newPerms)
        {
            perm.BitPosition = nextBit++;
        }

        db.Permissions.AddRange(newPerms);
        await db.SaveChangesAsync();

    }

    private static List<Permission> DiscoverPermissions(Assembly assembly)
    {
        var permissions = new List<Permission>();

        var controllers = assembly.GetTypes()
            .Where(t => !t.IsAbstract&& !t.IsInterface && t.IsSubclassOf(typeof(ControllerBase)));

        foreach (var controller in controllers)
        {
            var module = controller.Name.Replace("Controller", "");
            if (string.IsNullOrEmpty(module)) continue;

            var actions = controller
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(m => !m.IsSpecialName&& m.GetCustomAttribute<NonActionAttribute>() == null);

            foreach (var action in actions)
            {
                var actionName = action.GetCustomAttribute<ActionNameAttribute>()?.Name ?? action.Name;
                if (actionName.EndsWith("Async")) actionName = actionName[..^5];

                var name = $"{module}.{actionName}";
                if (permissions.Any(p => p.Name == name)) continue;

                permissions.Add(new Permission
                {
                    Name= name,
                    Module= module,
                    Action= actionName,
                    Description = $"blablabla"
                });
            }
        }

        return permissions;
    }
}
