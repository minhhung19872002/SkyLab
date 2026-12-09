using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.Common;
using LabSpecimenManagement.MasterData;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using IdentityUser = Volo.Abp.Identity.IdentityUser;

namespace LabSpecimenManagement.Users;

/// <summary>
/// Tra cứu user cho các dropdown. Danh sách chọn (GetAll/Search/Phó giám đốc) chỉ gồm nhân viên của chi nhánh đang chọn
/// (kể cả người có phân công "Tất cả chi nhánh"); tra theo Id thì không lọc để vẫn hiển thị được tên người đã gán trước đó.
/// Phòng ban / chức vụ lấy theo phân công của chi nhánh đang chọn.
/// </summary>
[RemoteService(IsEnabled = false)]
public class UserLookupAppService : ApplicationService, IUserLookupAppService
{
    private readonly IIdentityUserRepository _userRepository;
    private readonly IRepository<Department, Guid> _departmentRepository;
    private readonly UserBranchProfileProvider _profileProvider;
    private readonly IDataFilter<IMultiBranch> _branchFilter;

    public UserLookupAppService(
        IIdentityUserRepository userRepository,
        IRepository<Department, Guid> departmentRepository,
        UserBranchProfileProvider profileProvider,
        IDataFilter<IMultiBranch> branchFilter)
    {
        _userRepository = userRepository;
        _departmentRepository = departmentRepository;
        _profileProvider = profileProvider;
        _branchFilter = branchFilter;
    }

    public async Task<ListResultDto<UserLookupDto>> GetAllAsync()
    {
        var users = (await _userRepository.GetListAsync()).Where(u => u.IsActive).ToList();
        return new ListResultDto<UserLookupDto>(await MapAsync(users, membersOnly: true));
    }

    public async Task<ListResultDto<UserLookupDto>> SearchAsync(string? filter)
    {
        var users = (await _userRepository.GetListAsync()).Where(u => u.IsActive);

        if (!string.IsNullOrWhiteSpace(filter))
        {
            users = users.WhereContainsIgnoreCase(
                filter,
                u => u.UserName,
                u => u.Name,
                u => u.Surname,
                u => u.Email
            );
        }

        return new ListResultDto<UserLookupDto>(await MapAsync(users.ToList(), membersOnly: true));
    }

    public async Task<UserLookupDto?> GetByIdAsync(Guid id)
    {
        var user = await _userRepository.FindAsync(id);
        if (user == null)
        {
            return null;
        }

        return (await MapAsync(new List<IdentityUser> { user }, membersOnly: false)).FirstOrDefault();
    }

    public async Task<ListResultDto<UserLookupDto>> GetByIdsAsync(List<Guid> ids)
    {
        if (ids == null || !ids.Any())
        {
            return new ListResultDto<UserLookupDto>(new List<UserLookupDto>());
        }

        var users = (await _userRepository.GetListAsync()).Where(u => ids.Contains(u.Id)).ToList();
        return new ListResultDto<UserLookupDto>(await MapAsync(users, membersOnly: false));
    }

    public async Task<ListResultDto<UserLookupDto>> GetVicePresidentsAsync()
    {
        var users = (await _userRepository.GetListAsync()).Where(u => u.IsActive).ToList();
        var dtos = (await MapAsync(users, membersOnly: true))
            .Where(u => !string.IsNullOrWhiteSpace(u.Position) &&
                        u.Position.Contains("Phó Giám đốc", StringComparison.OrdinalIgnoreCase))
            .ToList();

        return new ListResultDto<UserLookupDto>(dtos);
    }

    private async Task<List<UserLookupDto>> MapAsync(List<IdentityUser> users, bool membersOnly)
    {
        var profiles = await _profileProvider.GetManyAsync(users);

        Dictionary<Guid, string> departmentDict;
        using (_branchFilter.Disable())
        {
            departmentDict = (await _departmentRepository.GetListAsync()).ToDictionary(d => d.Id, d => d.Name);
        }

        return users
            .Where(u => !membersOnly || profiles[u.Id].IsMember)
            .Select(u => MapToLookupDto(u, profiles[u.Id], departmentDict))
            .ToList();
    }

    private static UserLookupDto MapToLookupDto(IdentityUser user, UserBranchProfile profile, Dictionary<Guid, string> departmentDict)
    {
        string? departmentName = null;
        if (profile.DepartmentId.HasValue && departmentDict.TryGetValue(profile.DepartmentId.Value, out var name))
        {
            departmentName = name;
        }

        var fullName = $"{user.Surname} {user.Name}".Trim();
        var displayName = string.IsNullOrWhiteSpace(fullName)
            ? user.UserName
            : $"{fullName} ({user.UserName})";

        return new UserLookupDto
        {
            Id = user.Id,
            UserName = user.UserName,
            Name = user.Name,
            Surname = user.Surname,
            DisplayName = displayName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            Position = profile.Position,
            DepartmentName = departmentName,
            IsActive = user.IsActive
        };
    }
}
