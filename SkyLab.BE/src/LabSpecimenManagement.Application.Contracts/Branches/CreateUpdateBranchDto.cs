using System;
using System.ComponentModel.DataAnnotations;
using LabSpecimenManagement.Employees;

namespace LabSpecimenManagement.Branches;

public class CreateUpdateBranchDto
{
    [Required]
    [StringLength(BranchConsts.MaxCodeLength)]
    public string Code { get; set; } = null!;

    [Required]
    [StringLength(BranchConsts.MaxNameLength)]
    public string Name { get; set; } = null!;

    [Required]
    [StringLength(BranchConsts.MaxAddressLength)]
    public string Address { get; set; } = null!;

    [StringLength(BranchConsts.MaxProvinceLength)]
    public string? Province { get; set; }

    [StringLength(BranchConsts.MaxPhoneLength)]
    public string? Phone { get; set; }

    [EmailAddress]
    [StringLength(BranchConsts.MaxEmailLength)]
    public string? Email { get; set; }

    [StringLength(BranchConsts.MaxTaxCodeLength)]
    public string? TaxCode { get; set; }

    [StringLength(BranchConsts.MaxDescriptionLength)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public int SortOrder { get; set; }

    /// <summary>Giám đốc chọn từ nhân viên có sẵn. Bắt buộc đúng 1 trong <see cref="DirectorUserId"/> / <see cref="NewDirector"/>.</summary>
    public Guid? DirectorUserId { get; set; }

    /// <summary>
    /// Tạo nhân viên mới làm giám đốc, cùng lúc với lưu chi nhánh. <c>BranchAssignments</c> bị bỏ qua:
    /// người này được gán tại chi nhánh với chức vụ Giám đốc chi nhánh.
    /// </summary>
    public CreateEmployeeDto? NewDirector { get; set; }
}

public class GetBranchesInput : LabSpecimenManagement.Common.PagedAndFilteredRequestDto
{
    public bool? IsActive { get; set; }
}
