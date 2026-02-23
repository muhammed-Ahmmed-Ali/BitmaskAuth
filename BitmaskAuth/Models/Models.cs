using System.Numerics;

namespace BitmaskAuth.Models;


public class Permission
{
    public int Id { get; set; }
    public string Name  { get; set; } = null!; 
    public string Module{ get; set; } = null!;   
    public string Action{ get; set; } = null!;  
    public int    BitPosition{ get; set; }           
    public string? Description{ get; set; }
    public DateTime CreatedAt{ get; set; } = DateTime.UtcNow;

    public BigInteger BitValue => BigInteger.One << BitPosition;
}

public class Role
{
    public int Id { get; set; }
    public string Name{ get; set; } = null!;
    public string PermissionMask { get; set; } = "0";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<UserRole> UserRoles { get; set; } = [];
    public BigInteger GetMask() =>
        string.IsNullOrEmpty(PermissionMask) || PermissionMask == "0"
            ? BigInteger.Zero
            : BigInteger.Parse(PermissionMask, System.Globalization.NumberStyles.HexNumber);
    public void SetMask(BigInteger mask) =>
        PermissionMask = mask == BigInteger.Zero ? "0" : mask.ToString("X");
}

public class User
{
    public int Id{ get; set; }
    public string Username{ get; set; } = null!;
    public string Email{ get; set; } = null!;
    public string PasswordHash{ get; set; } = null!;
    public DateTime CreatedAt{ get; set; } = DateTime.UtcNow;

    public ICollection<UserRole> UserRoles { get; set; } = [];
}

public class UserRole
{
    public int  UserId { get; set; }
    public User User{ get; set; } = null!;
    public int  RoleId{ get; set; }
    public Role Role{ get; set; } = null!;
}

public record RegisterRequest(string Username, string Email, string Password);
public record LoginRequest(string Email, string Password);
public record CreateRoleRequest(string Name);
public record AssignPermissionsRequest(List<string> PermissionNames);
public record AssignRoleRequest(string RoleName);
