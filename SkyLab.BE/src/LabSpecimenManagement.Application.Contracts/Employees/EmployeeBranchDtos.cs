using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace LabSpecimenManagement.Employees;

/// <summary>Một dòng phân công chi nhánh của nhân viên (trả về).</summary>
public class EmployeeBranchAssignmentDto
{
    /// <summary>null = Tất cả chi nhánh.</summary>
    public Guid? BranchId { get; set; }
    public string? BranchCode { get; set; }
    public string? BranchName { get; set; }
    public bool IsAllBranches { get; set; }
    public Guid? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public string? Position { get; set; }

    /// <summary>Nhân viên là giám đốc của chi nhánh này: chức vụ/phân công bị khoá, đổi ở Quản lý chi nhánh.</summary>
    public bool IsBranchDirector { get; set; }

    public List<string> RoleNames { get; set; } = new();
}

/// <summary>Một dòng phân công chi nhánh gửi lên khi tạo/sửa nhân viên.</summary>
public class EmployeeBranchAssignmentInputDto
{
    /// <summary>null = Tất cả chi nhánh.</summary>
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }

    [StringLength(100)]
    public string? Position { get; set; }

    public List<string> RoleNames { get; set; } = new();
}

public class GetEmployeesByBranchInput
{
    public string? Filter { get; set; }
    public bool? IsActive { get; set; }
}

public class GetEmployeeStatsInput
{
    public string? Filter { get; set; }
}

/// <summary>Nhân viên trong 1 nhóm chi nhánh (view "Theo chi nhánh").</summary>
public class EmployeeBranchMemberDto
{
    public Guid Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public bool IsActive { get; set; }
    public bool IsExpired { get; set; }
    public DateTime? AccountExpirationDate { get; set; }
    public Guid? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public string? Position { get; set; }
    public List<string> RoleNames { get; set; } = new();
    public int BranchCount { get; set; }
    public bool IsMultiBranch { get; set; }
}

/// <summary>Nhóm nhân viên theo chi nhánh. BranchId = null + IsAllBranches = true: nhóm "Toàn hệ thống".</summary>
public class EmployeeBranchGroupDto
{
    public Guid? BranchId { get; set; }
    public string? BranchCode { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public bool IsAllBranches { get; set; }
    public List<EmployeeBranchMemberDto> Employees { get; set; } = new();
}

public class EmployeeStatsDto
{
    public int Total { get; set; }
    public int Active { get; set; }
    public int Inactive { get; set; }
    public int MultiBranch { get; set; }
    public int Temporary { get; set; }
}

public class AssignmentBranchOptionDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}

public class AssignmentDepartmentOptionDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public Guid? BranchId { get; set; }
}

public class AssignmentRoleOptionDto
{
    public Guid Id { get; set; }

    /// <summary>Tên hiển thị (gửi lại trong RoleNames của dòng phân công).</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Chi nhánh sở hữu nhóm quyền: chỉ chọn được ở dòng của chi nhánh đó. Null = nhóm hệ thống (admin).</summary>
    public Guid? BranchId { get; set; }
}

/// <summary>Dữ liệu cho form phân công chi nhánh (chỉ gồm những gì người dùng hiện tại được phép gán).</summary>
public class EmployeeAssignmentOptionsDto
{
    public bool CanAssignAllBranches { get; set; }
    public List<AssignmentBranchOptionDto> Branches { get; set; } = new();
    public List<AssignmentDepartmentOptionDto> Departments { get; set; } = new();
    public List<AssignmentRoleOptionDto> Roles { get; set; } = new();
}
