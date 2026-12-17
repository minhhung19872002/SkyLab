using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace LabSpecimenManagement.Employees;

public class CreateEmployeeDto
{
    [Required]
    [StringLength(256)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [StringLength(256)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [StringLength(24)]
    [RegularExpression(@"^(0|\+84)[0-9]{9,10}$", ErrorMessage = "Số điện thoại không hợp lệ")]
    public string? Phone { get; set; }

    // Note: Role field removed - quản lý quyền thông qua "Quản lý phân quyền"
    // Nhân viên được gán quyền bằng cách thêm vào nhóm quyền trong Role Management

    /// <summary>@deprecated Dùng BranchAssignments. Giữ cho client cũ.</summary>
    public Guid? DepartmentId { get; set; }

    [StringLength(128)]
    public string? Position { get; set; }

    /// <summary>Phân công chi nhánh (bắt buộc ít nhất 1 dòng).</summary>
    public List<EmployeeBranchAssignmentInputDto>? BranchAssignments { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>
    /// If true, this is a temporary account with expiration date.
    /// </summary>
    public bool IsTemporaryAccount { get; set; } = false;

    /// <summary>
    /// Account expiration date (required when IsTemporaryAccount = true).
    /// After this date, the account will be automatically deactivated.
    /// </summary>
    public DateTime? AccountExpirationDate { get; set; }

    /// <summary>
    /// If true, use Password field instead of auto-generating password.
    /// When true, no email will be sent.
    /// </summary>
    public bool UseManualPassword { get; set; } = false;

    /// <summary>
    /// Manual password (required when UseManualPassword = true)
    /// </summary>
    [StringLength(128)]
    public string? Password { get; set; }

    /// <summary>
    /// Confirm password (required when UseManualPassword = true)
    /// </summary>
    [StringLength(128)]
    public string? ConfirmPassword { get; set; }
}
