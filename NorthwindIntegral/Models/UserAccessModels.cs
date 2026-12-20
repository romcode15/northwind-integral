using System.ComponentModel.DataAnnotations;

namespace NorthwindIntegral.Models;

public sealed record UserAccessSummary(string Id, string Email, bool Confirmed, bool Mfa, string[] Roles);
public sealed record UsersPage(IReadOnlyList<UserAccessSummary> Users, string? Search, string? Role, int Page, int Pages, int Total, string CurrentUserId);

public sealed class EditUserRole
{
    [Required]
    public string Id { get; set; } = "";
    public string Email { get; set; } = "";
    public string[] CurrentRoles { get; set; } = [];
    [Required(ErrorMessage = "Selecciona un perfil de acceso.")]
    public string Role { get; set; } = "";
    public bool IsOwnAccount { get; set; }
}
