using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.MasterData;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.Users;

namespace LabSpecimenManagement.Employees;

/// <summary>Phạm vi xem danh sách nhân viên.</summary>
public readonly record struct EmployeeScope(bool IsAll, Guid? BranchId);

/// <summary>
/// Ảnh chụp phân công chi nhánh của toàn bộ nhân viên (1 lần đọc / request),
/// dùng để lọc danh sách theo chi nhánh và dựng DTO.
/// </summary>
public class EmployeeBranchDirectory
{
    public UserBranchAccess Editor { get; }
    public Guid? EditorId { get; }
    public IReadOnlyDictionary<Guid, List<UserBranchAssignment>> AssignmentsByUser { get; }
    public IReadOnlyDictionary<Guid, Branch> Branches { get; }
    public IReadOnlyList<BranchInfo> ActiveBranches { get; }
    public IReadOnlyDictionary<Guid, Department> Departments { get; }
    /// <summary>Id nhóm quyền → tên hiển thị.</summary>
    public IReadOnlyDictionary<Guid, string> RoleNames { get; }

    public EmployeeBranchDirectory(
        UserBranchAccess editor,
        Guid? editorId,
        IReadOnlyDictionary<Guid, List<UserBranchAssignment>> assignmentsByUser,
        IReadOnlyDictionary<Guid, Branch> branches,
        IReadOnlyList<BranchInfo> activeBranches,
        IReadOnlyDictionary<Guid, Department> departments,
        IReadOnlyDictionary<Guid, string> roleNames)
    {
        Editor = editor;
        EditorId = editorId;
        AssignmentsByUser = assignmentsByUser;
        Branches = branches;
        ActiveBranches = activeBranches;
        Departments = departments;
        RoleNames = roleNames;
    }

    public IReadOnlyList<UserBranchAssignment> GetAssignments(Guid userId) =>
        AssignmentsByUser.TryGetValue(userId, out var rows) ? rows : Array.Empty<UserBranchAssignment>();

    public List<string> GetRoleNames(UserBranchAssignment assignment) => assignment.Roles
        .Where(r => RoleNames.ContainsKey(r.RoleId))
        .Select(r => RoleNames[r.RoleId])
        .OrderBy(n => n)
        .ToList();

    /// <summary>Thứ tự hiển thị: dòng "Tất cả chi nhánh" trước, sau đó theo thứ tự chi nhánh.</summary>
    public IEnumerable<UserBranchAssignment> Ordered(IEnumerable<UserBranchAssignment> rows) => rows
        .OrderBy(a => a.BranchId.HasValue ? 1 : 0)
        .ThenBy(a => a.BranchId.HasValue && Branches.TryGetValue(a.BranchId.Value, out var b) ? b.SortOrder : int.MaxValue)
        .ThenBy(a => a.BranchId.HasValue && Branches.TryGetValue(a.BranchId.Value, out var b) ? b.Name : string.Empty);

    /// <summary>Dòng phân công áp dụng trong phạm vi (dòng của chi nhánh, sau đó dòng "Tất cả chi nhánh").</summary>
    public UserBranchAssignment? FindScoped(Guid userId, EmployeeScope scope)
    {
        var rows = GetAssignments(userId);
        if (!scope.IsAll && scope.BranchId.HasValue)
        {
            return rows.FirstOrDefault(a => a.BranchId == scope.BranchId)
                   ?? rows.FirstOrDefault(a => a.BranchId == null);
        }

        return Ordered(rows).FirstOrDefault();
    }

    /// <summary>Nhóm quyền hiệu lực trong phạm vi (giống cách kiểm tra quyền thực tế).</summary>
    public List<string> GetScopedRoleNames(Guid userId, EmployeeScope scope)
    {
        var rows = GetAssignments(userId);
        IEnumerable<UserBranchAssignment> effective = scope.IsAll
            ? rows
            : rows.Where(a => a.BranchId == null || a.BranchId == scope.BranchId);

        return effective.SelectMany(GetRoleNames).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n).ToList();
    }

    /// <summary>Id nhóm quyền hiệu lực trong phạm vi.</summary>
    public HashSet<Guid> GetScopedRoleIds(Guid userId, EmployeeScope scope)
    {
        var rows = GetAssignments(userId);
        IEnumerable<UserBranchAssignment> effective = scope.IsAll
            ? rows
            : rows.Where(a => a.BranchId == null || a.BranchId == scope.BranchId);

        return effective.SelectMany(a => a.Roles).Select(r => r.RoleId).ToHashSet();
    }

    /// <summary>
    /// Chi nhánh có quyền riêng của nhân viên hiệu lực trong phạm vi:
    /// chi nhánh đang chọn (nếu nhân viên làm ở đó), hoặc khi xem tất cả là mọi chi nhánh
    /// nhân viên làm mà người xem truy cập được.
    /// </summary>
    public List<Guid> GetPersonalPermissionBranchIds(Guid userId, EmployeeScope scope)
    {
        var rows = GetAssignments(userId);
        var hasAll = rows.Any(a => a.BranchId == null);

        if (!scope.IsAll)
        {
            return scope.BranchId.HasValue
                   && scope.BranchId != Guid.Empty
                   && (hasAll || rows.Any(a => a.BranchId == scope.BranchId))
                ? new List<Guid> { scope.BranchId.Value }
                : new List<Guid>();
        }

        var branchIds = hasAll
            ? ActiveBranches.Select(b => b.Id)
            : rows.Where(a => a.BranchId.HasValue).Select(a => a.BranchId!.Value);

        return branchIds.Where(Editor.CanAccess).Distinct().ToList();
    }

    /// <summary>Nhân viên có làm tại chi nhánh không (dòng của chi nhánh hoặc dòng "Tất cả chi nhánh").</summary>
    public bool WorksAt(Guid userId, Guid branchId) =>
        GetAssignments(userId).Any(a => a.BranchId == null || a.BranchId == branchId);

    public bool HasAllBranchesRow(Guid userId) => GetAssignments(userId).Any(a => a.BranchId == null);

    public int GetBranchCount(Guid userId) => HasAllBranchesRow(userId)
        ? ActiveBranches.Count
        : GetAssignments(userId).Count(a => a.BranchId.HasValue);

    public bool IsMultiBranch(Guid userId) => HasAllBranchesRow(userId) || GetBranchCount(userId) > 1;

    /// <summary>
    /// Nhân viên có hiện trong danh sách của phạm vi không.
    /// <list type="bullet">
    /// <item>Có dòng "Tất cả chi nhánh" → chỉ quản trị hệ thống thấy.</item>
    /// <item>Chưa được phân công → chỉ người xem được tất cả chi nhánh thấy, ở chế độ "Tất cả chi nhánh".</item>
    /// <item>Còn lại → có dòng tại chi nhánh đang xem (hoặc tại chi nhánh người xem truy cập được khi xem tất cả).</item>
    /// </list>
    /// </summary>
    public bool IsVisibleInScope(Guid userId, EmployeeScope scope)
    {
        var rows = GetAssignments(userId);
        if (rows.Count == 0)
        {
            return scope.IsAll && Editor.CanViewAllBranches;
        }

        if (rows.Any(a => a.BranchId == null))
        {
            return Editor.IsSystemAdmin;
        }

        if (scope.IsAll)
        {
            return rows.Any(a => Editor.CanAccess(a.BranchId!.Value));
        }

        return scope.BranchId.HasValue && rows.Any(a => a.BranchId == scope.BranchId);
    }

    /// <summary>Được mở/sửa nhân viên theo Id không (không phụ thuộc chi nhánh đang chọn).</summary>
    public bool CanAccessUser(Guid userId)
    {
        if (EditorId == userId)
        {
            return true;
        }

        var rows = GetAssignments(userId);
        if (rows.Count == 0)
        {
            return Editor.CanViewAllBranches;
        }

        if (rows.Any(a => a.BranchId == null))
        {
            return Editor.IsSystemAdmin;
        }

        return rows.Any(a => Editor.CanAccess(a.BranchId!.Value));
    }

    public EmployeeBranchAssignmentDto ToDto(UserBranchAssignment assignment)
    {
        Branch? branch = null;
        if (assignment.BranchId.HasValue)
        {
            Branches.TryGetValue(assignment.BranchId.Value, out branch);
        }

        Department? department = null;
        if (assignment.DepartmentId.HasValue)
        {
            Departments.TryGetValue(assignment.DepartmentId.Value, out department);
        }

        return new EmployeeBranchAssignmentDto
        {
            BranchId = assignment.BranchId,
            BranchCode = assignment.BranchId == null ? null : branch?.Code,
            BranchName = assignment.BranchId == null ? BranchConsts.AllBranchesDisplayName : branch?.Name,
            IsAllBranches = assignment.BranchId == null,
            DepartmentId = assignment.DepartmentId,
            DepartmentName = department?.Name,
            Position = assignment.Position,
            IsBranchDirector = branch != null && branch.DirectorUserId == assignment.UserId,
            RoleNames = GetRoleNames(assignment)
        };
    }

    public string? GetDepartmentName(Guid? departmentId) =>
        departmentId.HasValue && Departments.TryGetValue(departmentId.Value, out var d) ? d.Name : null;
}

/// <summary>Dựng <see cref="EmployeeBranchDirectory"/> cho request hiện tại.</summary>
public class EmployeeBranchDirectoryFactory : ITransientDependency
{
    private readonly IRepository<UserBranchAssignment, Guid> _assignmentRepository;
    private readonly IRepository<Branch, Guid> _branchRepository;
    private readonly IRepository<Department, Guid> _departmentRepository;
    private readonly IIdentityRoleRepository _roleRepository;
    private readonly IUserBranchAccessProvider _accessProvider;
    private readonly IDataFilter<IMultiBranch> _branchFilter;
    private readonly ICurrentUser _currentUser;
    private readonly ICurrentBranch _currentBranch;

    public EmployeeBranchDirectoryFactory(
        IRepository<UserBranchAssignment, Guid> assignmentRepository,
        IRepository<Branch, Guid> branchRepository,
        IRepository<Department, Guid> departmentRepository,
        IIdentityRoleRepository roleRepository,
        IUserBranchAccessProvider accessProvider,
        IDataFilter<IMultiBranch> branchFilter,
        ICurrentUser currentUser,
        ICurrentBranch currentBranch)
    {
        _assignmentRepository = assignmentRepository;
        _branchRepository = branchRepository;
        _departmentRepository = departmentRepository;
        _roleRepository = roleRepository;
        _accessProvider = accessProvider;
        _branchFilter = branchFilter;
        _currentUser = currentUser;
        _currentBranch = currentBranch;
    }

    public async Task<UserBranchAccess> GetEditorAccessAsync()
    {
        if (_currentUser.Id.HasValue)
        {
            return await _accessProvider.GetAsync(_currentUser.Id.Value);
        }

        // Không có user (job nền / test) → xem như quản trị hệ thống.
        return new UserBranchAccess(
            new[] { new UserBranchAssignmentInfo { BranchId = null, RoleNames = new() { UserBranchAccess.SystemAdminRole } } },
            await _accessProvider.GetActiveBranchesAsync());
    }

    public async Task<EmployeeBranchDirectory> CreateAsync()
    {
        var editor = await GetEditorAccessAsync();

        var query = await _assignmentRepository.WithDetailsAsync(a => a.Roles);
        var assignments = query.ToList();

        var branches = (await _branchRepository.GetListAsync()).ToDictionary(b => b.Id);

        Dictionary<Guid, Department> departments;
        using (_branchFilter.Disable())
        {
            departments = (await _departmentRepository.GetListAsync()).ToDictionary(d => d.Id);
        }

        // Tên hiển thị (bỏ hậu tố chi nhánh của nhóm quyền).
        var roles = (await _roleRepository.GetListAsync()).ToDictionary(r => r.Id, r => BranchRoleNames.ToDisplayName(r.Name));

        return new EmployeeBranchDirectory(
            editor,
            _currentUser.Id,
            assignments.GroupBy(a => a.UserId).ToDictionary(g => g.Key, g => g.ToList()),
            branches,
            await _accessProvider.GetActiveBranchesAsync(),
            departments,
            roles);
    }

    /// <summary>
    /// Phạm vi theo chi nhánh đang chọn trên header. Khi đang xem "Tất cả chi nhánh"
    /// có thể lọc thêm 1 chi nhánh qua <paramref name="requestedBranchId"/>.
    /// </summary>
    public EmployeeScope ResolveScope(UserBranchAccess editor, Guid? requestedBranchId = null)
    {
        if (!_currentBranch.IsResolved || _currentBranch.IsAllBranches)
        {
            if (requestedBranchId.HasValue)
            {
                // Chi nhánh không truy cập được → phạm vi rỗng (Guid.Empty không khớp dòng nào).
                return new EmployeeScope(false, editor.CanAccess(requestedBranchId.Value) ? requestedBranchId : Guid.Empty);
            }

            return new EmployeeScope(true, null);
        }

        return new EmployeeScope(false, _currentBranch.Id);
    }
}
