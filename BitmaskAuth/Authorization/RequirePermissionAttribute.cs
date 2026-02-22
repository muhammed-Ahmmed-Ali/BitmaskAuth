namespace BitmaskAuth.Authorization;

/// <summary>
/// Controls permission checking via bitmask.
///
/// [RequirePermission]                   → auto: "Module.Action"
/// [RequirePermission("Orders.Ship")]    → explicit override
/// [RequirePermission(skip: true)]       → public endpoint, no check
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public class RequirePermissionAttribute(string? permission = null, bool skip = false) : Attribute
{
    public string? Permission { get; } = permission;
    public bool    Skip       { get; } = skip;
}
