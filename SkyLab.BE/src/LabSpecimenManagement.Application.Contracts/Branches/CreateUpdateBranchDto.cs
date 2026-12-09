using System.ComponentModel.DataAnnotations;

namespace LabSpecimenManagement.Branches;

public class CreateUpdateBranchDto
{
    [Required]
    [StringLength(BranchConsts.MaxCodeLength)]
    public string Code { get; set; } = null!;

    [Required]
    [StringLength(BranchConsts.MaxNameLength)]
    public string Name { get; set; } = null!;

    [StringLength(BranchConsts.MaxAddressLength)]
    public string? Address { get; set; }

    [StringLength(BranchConsts.MaxPhoneLength)]
    public string? Phone { get; set; }

    [EmailAddress]
    [StringLength(BranchConsts.MaxEmailLength)]
    public string? Email { get; set; }

    [StringLength(BranchConsts.MaxDescriptionLength)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public int SortOrder { get; set; }
}

public class GetBranchesInput : LabSpecimenManagement.Common.PagedAndFilteredRequestDto
{
    public bool? IsActive { get; set; }
}
