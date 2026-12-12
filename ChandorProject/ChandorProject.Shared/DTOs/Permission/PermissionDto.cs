using System.ComponentModel.DataAnnotations;

namespace ChandorProject.Shared.DTOs.Permission;

public class PermissionDto
{
    [Required(ErrorMessage = "This field is required.")]
    public Guid Id { get; set; }

    [Required(ErrorMessage = "This field is required.")]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "This field is required.")]
    [StringLength(255, ErrorMessage = "The field exceeds the maximum allowed length.")]
    public string Description { get; set; } = string.Empty;
}

public class NewPermissionDto
{
    [Required(ErrorMessage = "This field is required.")]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "This field is required.")]
    [StringLength(255, ErrorMessage = "The field exceeds the maximum allowed length.")]
    public string Description { get; set; } = string.Empty;
}

public class MemberPermissionDto
{
    public Guid DepartmentId { get; set; }
    public string Department { get; set; } = string.Empty;
    public string Permission { get; set; } = string.Empty;
}

public class AssignedPermissionDto : PermissionDto
{
    public bool IsAssigned { get; set; } = false;
}
