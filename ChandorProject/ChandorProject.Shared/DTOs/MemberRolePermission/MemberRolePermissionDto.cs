using System.ComponentModel.DataAnnotations;

namespace ChandorProject.Shared.DTOs.MemberRolePermission;

public class MemberRolePermissionDto
{
    [Required(ErrorMessage = "This field is required.")]
    public Guid Id { get; set; }

    [Required(ErrorMessage = "This field is required.")]
    public Guid MemberRoleId { get; set; }

    [Required(ErrorMessage = "This field is required.")]
    public Guid PermissionId { get; set; }
}

public class NewMemberRolePermissionDto
{
    [Required(ErrorMessage = "This field is required.")]
    public Guid MemberRoleId { get; set; }

    [Required(ErrorMessage = "This field is required.")]
    public Guid PermissionId { get; set; }
}
