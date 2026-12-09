using System;
using System.Collections.Generic;
using System.Linq;

namespace LabSpecimenManagement.Branches;

/// <summary>Thông tin chi nhánh đang hoạt động (dùng cho cache + dropdown chi nhánh).</summary>
public class BranchInfo
{
    public Guid Id { get; set; }
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public int SortOrder { get; set; }
}

/// <summary>Một dòng phân công đã được giải tên nhóm quyền (dùng cho cache).</summary>
public class UserBranchAssignmentInfo
{
    /// <summary>null = Tất cả chi nhánh.</summary>
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public string? Position { get; set; }
    public List<string> RoleNames { get; set; } = new();
}

/// <summary>
/// Quyền truy cập chi nhánh của 1 user: được vào chi nhánh nào, và tại mỗi chi nhánh có nhóm quyền gì.
/// </summary>
public class UserBranchAccess
{
    public const string SystemAdminRole = "admin";

    public IReadOnlyList<UserBranchAssignmentInfo> Assignments { get; }

    /// <summary>Các chi nhánh user được chọn (đã lọc chi nhánh đang hoạt động), theo thứ tự hiển thị.</summary>
    public IReadOnlyList<BranchInfo> AccessibleBranches { get; }

    public bool HasAllBranchesAssignment { get; }

    /// <summary>Có nhóm quyền "admin" ở bất kỳ dòng phân công nào.</summary>
    public bool IsSystemAdmin { get; }

    /// <summary>Admin hoặc user có dòng phân công "Tất cả chi nhánh" → được chọn option "Tất cả chi nhánh".</summary>
    public bool CanViewAllBranches => HasAllBranchesAssignment || IsSystemAdmin;

    public UserBranchAccess(IReadOnlyList<UserBranchAssignmentInfo> assignments, IReadOnlyList<BranchInfo> activeBranches)
    {
        Assignments = assignments;
        HasAllBranchesAssignment = assignments.Any(a => a.BranchId == null);
        IsSystemAdmin = assignments.Any(a =>
            a.RoleNames.Any(r => string.Equals(r, SystemAdminRole, StringComparison.OrdinalIgnoreCase)));

        if (CanViewAllBranches)
        {
            AccessibleBranches = activeBranches;
        }
        else
        {
            var assigned = assignments.Where(a => a.BranchId.HasValue).Select(a => a.BranchId!.Value).ToHashSet();
            AccessibleBranches = activeBranches.Where(b => assigned.Contains(b.Id)).ToList();
        }
    }

    public bool CanAccess(Guid branchId) => AccessibleBranches.Any(b => b.Id == branchId);

    /// <summary>
    /// Chi nhánh mặc định khi request không gửi header:
    /// được xem tất cả → "Tất cả chi nhánh"; ngược lại → chi nhánh đầu tiên được phân công.
    /// </summary>
    public (Guid? BranchId, bool IsAllBranches) ResolveDefault()
    {
        if (CanViewAllBranches)
        {
            return (null, true);
        }

        var first = AccessibleBranches.FirstOrDefault();
        return first == null ? (null, false) : (first.Id, false);
    }

    /// <summary>
    /// Nhóm quyền hiệu lực trong ngữ cảnh chi nhánh:
    /// <list type="bullet">
    /// <item>Chi nhánh cụ thể: nhóm quyền của dòng "Tất cả chi nhánh" + của dòng chi nhánh đó.</item>
    /// <item>Tất cả chi nhánh: hợp nhóm quyền của mọi dòng.</item>
    /// <item>Không có ngữ cảnh: không có nhóm quyền nào.</item>
    /// </list>
    /// </summary>
    public IReadOnlyList<string> GetRoleNames(Guid? branchId, bool isAllBranches)
    {
        IEnumerable<UserBranchAssignmentInfo> rows;
        if (isAllBranches)
        {
            if (!CanViewAllBranches)
            {
                return Array.Empty<string>();
            }

            rows = Assignments;
        }
        else if (branchId.HasValue && CanAccess(branchId.Value))
        {
            rows = Assignments.Where(a => a.BranchId == null || a.BranchId == branchId);
        }
        else
        {
            return Array.Empty<string>();
        }

        return rows.SelectMany(a => a.RoleNames)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>Dòng phân công áp dụng cho chi nhánh (ưu tiên dòng riêng, sau đó dòng "Tất cả chi nhánh").</summary>
    public UserBranchAssignmentInfo? FindAssignment(Guid? branchId)
    {
        return Assignments.FirstOrDefault(a => branchId.HasValue && a.BranchId == branchId)
               ?? Assignments.FirstOrDefault(a => a.BranchId == null);
    }
}
