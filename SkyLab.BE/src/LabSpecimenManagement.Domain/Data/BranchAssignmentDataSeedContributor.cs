using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.MasterData;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Identity;

namespace LabSpecimenManagement.Data;

/// <summary>
/// Đảm bảo mọi tài khoản đều có ít nhất 1 dòng phân công chi nhánh (chạy lặp lại an toàn,
/// chỉ tạo cho user chưa có dòng nào):
/// <list type="bullet">
/// <item>User có nhóm quyền "admin" → 1 dòng "Tất cả chi nhánh" mang các nhóm quyền hiện có.</item>
/// <item>User khác → 1 dòng tại chi nhánh khởi tạo (nếu còn), kèm phòng ban/chức vụ đang lưu trên tài khoản.</item>
/// </list>
/// Sau đó tách nhóm quyền dùng chung còn sót thành nhóm quyền riêng của từng chi nhánh (<see cref="BranchRoleSplitter"/>),
/// rồi chuyển quyền riêng / lịch trực dùng chung sang từng chi nhánh (<see cref="BranchUserPermissionSplitter"/>).
/// </summary>
public class BranchAssignmentDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly IdentityUserManager _userManager;
    private readonly IIdentityUserRepository _userRepository;
    private readonly IIdentityRoleRepository _roleRepository;
    private readonly IRepository<UserBranchAssignment, Guid> _assignmentRepository;
    private readonly IRepository<Branch, Guid> _branchRepository;
    private readonly IRepository<Department, Guid> _departmentRepository;
    private readonly IGuidGenerator _guidGenerator;
    private readonly BranchRoleSplitter _roleSplitter;
    private readonly BranchUserPermissionSplitter _userPermissionSplitter;

    public BranchAssignmentDataSeedContributor(
        IdentityUserManager userManager,
        IIdentityUserRepository userRepository,
        IIdentityRoleRepository roleRepository,
        IRepository<UserBranchAssignment, Guid> assignmentRepository,
        IRepository<Branch, Guid> branchRepository,
        IRepository<Department, Guid> departmentRepository,
        IGuidGenerator guidGenerator,
        BranchRoleSplitter roleSplitter,
        BranchUserPermissionSplitter userPermissionSplitter)
    {
        _userManager = userManager;
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _assignmentRepository = assignmentRepository;
        _branchRepository = branchRepository;
        _departmentRepository = departmentRepository;
        _guidGenerator = guidGenerator;
        _roleSplitter = roleSplitter;
        _userPermissionSplitter = userPermissionSplitter;
    }

    public async Task SeedAsync(DataSeedContext context)
    {
        await SeedMissingAssignmentsAsync();

        // Nhóm quyền tách riêng theo chi nhánh: chuyển nhóm dùng chung còn sót (dữ liệu cũ, user mẫu...).
        await _roleSplitter.SplitAsync();

        // Quyền riêng của nhân viên + lịch trực: dữ liệu cũ dùng chung → riêng từng chi nhánh.
        await _userPermissionSplitter.SplitAsync();
    }

    private async Task SeedMissingAssignmentsAsync()
    {
        var users = await _userRepository.GetListAsync();
        if (users.Count == 0)
        {
            return;
        }

        var assignedUserIds = (await _assignmentRepository.GetQueryableAsync())
            .Select(a => a.UserId)
            .Distinct()
            .ToHashSet();

        var unassigned = users.Where(u => !assignedUserIds.Contains(u.Id)).ToList();
        if (unassigned.Count == 0)
        {
            return;
        }

        var allRoles = await _roleRepository.GetListAsync();
        var roleIdByName = allRoles.ToDictionary(r => r.Name, r => r.Id, StringComparer.OrdinalIgnoreCase);
        var initialBranch = await _branchRepository.FindAsync(BranchConsts.InitialBranchId);
        var departmentIds = (await _departmentRepository.GetQueryableAsync()).Select(d => d.Id).ToHashSet();

        foreach (var user in unassigned)
        {
            var roleNames = await _userManager.GetRolesAsync(user);

            var assignment = BuildAssignment(user, roleNames, initialBranch?.Id, departmentIds);
            if (assignment == null)
            {
                continue;
            }

            // Chỉ giữ nhóm dùng được ở dòng này (nhóm hệ thống/dùng chung, hoặc nhóm của đúng chi nhánh).
            var roleIds = roleNames
                .Where(n => roleIdByName.ContainsKey(n) && BranchRoleNames.BelongsTo(n, assignment.BranchId))
                .Select(n => roleIdByName[n])
                .ToList();
            assignment.SetRoles(roleIds);
            await _assignmentRepository.InsertAsync(assignment, autoSave: true);
        }
    }

    private UserBranchAssignment? BuildAssignment(IdentityUser user, IList<string> roleNames, Guid? initialBranchId, HashSet<Guid> departmentIds)
    {
        var isAdmin = roleNames.Any(r => string.Equals(r, UserBranchAccess.SystemAdminRole, StringComparison.OrdinalIgnoreCase));
        if (isAdmin)
        {
            return new UserBranchAssignment(_guidGenerator.Create(), user.Id, branchId: null);
        }

        if (initialBranchId == null)
        {
            return null;
        }

        return new UserBranchAssignment(_guidGenerator.Create(), user.Id, initialBranchId)
        {
            // Chỉ giữ phòng ban còn tồn tại (tránh lỗi khoá ngoại với dữ liệu cũ).
            DepartmentId = user.GetProperty<Guid?>("DepartmentId") is { } departmentId && departmentIds.Contains(departmentId) ? departmentId : null,
            Position = user.GetProperty<string?>("Position")
        };
    }
}
