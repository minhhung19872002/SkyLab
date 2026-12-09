using System;
using System.Collections.Generic;
using Volo.Abp.Application.Dtos;

namespace LabSpecimenManagement.Branches;

public class BranchDto : FullAuditedEntityDto<Guid>
{
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? Address { get; set; }
    public string? Province { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? TaxCode { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public int SortOrder { get; set; }

    /// <summary>Giám đốc chi nhánh (người đại diện pháp luật). null = chưa chọn.</summary>
    public Guid? DirectorUserId { get; set; }

    /// <summary>Thông tin giám đốc; null khi chưa chọn hoặc tài khoản không còn.</summary>
    public BranchDirectorDto? Director { get; set; }

    /// <summary>Số nhân viên có phân công cụ thể tại chi nhánh (không tính người "Tất cả chi nhánh").</summary>
    public int EmployeeCount { get; set; }
}

/// <summary>Chi nhánh rút gọn cho dropdown.</summary>
public class BranchLookupDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
}

/// <summary>Nhân viên (giám đốc hoặc ứng viên giám đốc) kèm các phân công hiện tại, chỉ để xem.</summary>
public class BranchDirectorDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = null!;
    public string UserName { get; set; } = null!;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public bool IsActive { get; set; }

    /// <summary>Có phân công "Tất cả chi nhánh".</summary>
    public bool IsAllBranches { get; set; }

    public List<BranchDirectorAssignmentDto> Assignments { get; set; } = new();
}

public class BranchDirectorAssignmentDto
{
    /// <summary>null = Tất cả chi nhánh.</summary>
    public Guid? BranchId { get; set; }
    public string BranchName { get; set; } = null!;
    public string? DepartmentName { get; set; }
    public string? Position { get; set; }
}

public class BranchStatsDto
{
    public int Total { get; set; }
    public int Active { get; set; }
    public int Inactive { get; set; }

    /// <summary>Chi nhánh chưa có giám đốc (chưa chọn hoặc tài khoản giám đốc đã bị xoá).</summary>
    public int WithoutDirector { get; set; }
}
