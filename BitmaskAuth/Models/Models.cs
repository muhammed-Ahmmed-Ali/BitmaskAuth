using System.Numerics;

namespace BitmaskAuth.Models;

/// <summary>
/// Each permission gets a fixed BitPosition based on insertion order.
/// bit 0 = first permission discovered, bit 1 = second, etc.
///
/// BitPosition is IMMUTABLE after first assignment — never changes.
/// This keeps the mask consistent across all roles forever.
/// </summary>
public class Permission
{
    public int    Id          { get; set; }
    public string Name        { get; set; } = null!;   // "Users.GetAll"
    public string Module      { get; set; } = null!;   // "Users"
    public string Action      { get; set; } = null!;   // "GetAll"
    public int    BitPosition { get; set; }             // 0, 1, 2, 3, ...
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Computed: actual bit value = 1 << BitPosition
    public BigInteger BitValue => BigInteger.One << BitPosition;
}

public class Role
{
    public int    Id        { get; set; }
    public string Name      { get; set; } = null!;

    /// <summary>
    /// Hex string of the BigInteger bitmask.
    /// e.g. "0D" = 0b00001101 = bits 0,2,3 are ON
    /// Stored as nvarchar in DB — supports unlimited permissions.
    /// </summary>
    public string PermissionMask { get; set; } = "0";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<UserRole> UserRoles { get; set; } = [];

    // Helper: get mask as BigInteger
    public BigInteger GetMask() =>
        string.IsNullOrEmpty(PermissionMask) || PermissionMask == "0"
            ? BigInteger.Zero
            : BigInteger.Parse(PermissionMask, System.Globalization.NumberStyles.HexNumber);

    // Helper: set mask from BigInteger
    public void SetMask(BigInteger mask) =>
        PermissionMask = mask == BigInteger.Zero ? "0" : mask.ToString("X");
}

public class User
{
    public int    Id           { get; set; }
    public string Username     { get; set; } = null!;
    public string Email        { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public DateTime CreatedAt  { get; set; } = DateTime.UtcNow;

    public ICollection<UserRole> UserRoles { get; set; } = [];
}

public class UserRole
{
    public int  UserId { get; set; }
    public User User   { get; set; } = null!;
    public int  RoleId { get; set; }
    public Role Role   { get; set; } = null!;
}

// ── DTOs ──────────────────────────────────────────────────────────────────────
public record RegisterRequest(string Username, string Email, string Password);
public record LoginRequest(string Email, string Password);
public record CreateRoleRequest(string Name);
public record AssignPermissionsRequest(List<string> PermissionNames);
public record AssignRoleRequest(string RoleName);
