using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.Common;
using LabSpecimenManagement.LaboratoryTasks;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;

namespace LabSpecimenManagement.MasterData;

[RemoteService(IsEnabled = false)]
public class LaboratoryAppService :
    CrudAppService<
        Laboratory,
        LaboratoryDto,
        Guid,
        PagedAndSortedResultRequestDto,
        CreateUpdateLaboratoryDto>,
    ILaboratoryAppService
{
    private readonly IUserNameProvider _userNameProvider;
    private readonly IEntityValidationService _validationService;
    private readonly IRepository<Department, Guid> _departmentRepository;
    private readonly IRepository<LaboratoryTask, Guid> _laboratoryTaskRepository;

    public LaboratoryAppService(
        IRepository<Laboratory, Guid> repository,
        IRepository<Department, Guid> departmentRepository,
        IRepository<LaboratoryTask, Guid> laboratoryTaskRepository,
        IUserNameProvider userNameProvider,
        IEntityValidationService validationService)
        : base(repository)
    {
        _departmentRepository = departmentRepository;
        _laboratoryTaskRepository = laboratoryTaskRepository;
        _userNameProvider = userNameProvider;
        _validationService = validationService;
    }

    public async Task<ListResultDto<LaboratoryDto>> GetActiveLaboratoriesAsync()
    {
        var labQuery = await Repository.GetQueryableAsync();
        var deptQuery = await _departmentRepository.GetQueryableAsync();

        var query = from lab in labQuery.WhereActive()
                    join dept in deptQuery on lab.DepartmentId equals dept.Id
                    orderby lab.SortOrder, dept.Name
                    select new LaboratoryDto
                    {
                        Id = lab.Id,
                        Code = lab.Code,
                        Name = dept.Name,
                        DepartmentId = lab.DepartmentId,
                        IsActive = lab.IsActive,
                        SortOrder = lab.SortOrder,
                        CreationTime = lab.CreationTime,
                        CreatorId = lab.CreatorId,
                        LastModificationTime = lab.LastModificationTime,
                        LastModifierId = lab.LastModifierId,
                        TechnicalManagerIds = lab.TechnicalManagerIds,
                    };

        var items = query.ToList();
        await EnrichWithTechnicalManagerNamesAsync(items);

        return new ListResultDto<LaboratoryDto>(items);
    }

    public async Task<ListResultDto<LaboratoryDto>> GetAllAsync()
    {
        var labQuery = await Repository.GetQueryableAsync();
        var deptQuery = await _departmentRepository.GetQueryableAsync();

        var query = from lab in labQuery
                    join dept in deptQuery on lab.DepartmentId equals dept.Id
                    orderby lab.SortOrder, dept.Name
                    select new LaboratoryDto
                    {
                        Id = lab.Id,
                        Code = lab.Code,
                        Name = dept.Name,
                        DepartmentId = lab.DepartmentId,
                        IsActive = lab.IsActive,
                        SortOrder = lab.SortOrder,
                        CreationTime = lab.CreationTime,
                        CreatorId = lab.CreatorId,
                        LastModificationTime = lab.LastModificationTime,
                        LastModifierId = lab.LastModifierId,
                        TechnicalManagerIds = lab.TechnicalManagerIds,
                    };

        var items = query.ToList();
        await EnrichWithTechnicalManagerNamesAsync(items);

        return new ListResultDto<LaboratoryDto>(items);
    }

    public override async Task<LaboratoryDto> GetAsync(Guid id)
    {
        var lab = await Repository.GetAsync(id);
        var dept = await _departmentRepository.GetAsync(lab.DepartmentId);

        var dto = new LaboratoryDto
        {
            Id = lab.Id,
            Code = lab.Code,
            Name = dept.Name,
            DepartmentId = lab.DepartmentId,
            IsActive = lab.IsActive,
            SortOrder = lab.SortOrder,
            CreationTime = lab.CreationTime,
            CreatorId = lab.CreatorId,
            LastModificationTime = lab.LastModificationTime,
            LastModifierId = lab.LastModifierId,
            TechnicalManagerIds = lab.TechnicalManagerIds,
        };

        await EnrichWithTechnicalManagerNamesAsync(new List<LaboratoryDto> { dto });

        return dto;
    }

    public override async Task<PagedResultDto<LaboratoryDto>> GetListAsync(PagedAndSortedResultRequestDto input)
    {
        var labQuery = await Repository.GetQueryableAsync();
        var deptQuery = await _departmentRepository.GetQueryableAsync();

        var totalCount = labQuery.Count();

        var query = from lab in labQuery
                    join dept in deptQuery on lab.DepartmentId equals dept.Id
                    orderby lab.SortOrder, dept.Name
                    select new LaboratoryDto
                    {
                        Id = lab.Id,
                        Code = lab.Code,
                        Name = dept.Name,
                        DepartmentId = lab.DepartmentId,
                        IsActive = lab.IsActive,
                        SortOrder = lab.SortOrder,
                        CreationTime = lab.CreationTime,
                        CreatorId = lab.CreatorId,
                        LastModificationTime = lab.LastModificationTime,
                        LastModifierId = lab.LastModifierId,
                        TechnicalManagerIds = lab.TechnicalManagerIds,
                    };

        var items = query
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount)
            .ToList();

        await EnrichWithTechnicalManagerNamesAsync(items);

        return new PagedResultDto<LaboratoryDto>(totalCount, items);
    }

    public override async Task<LaboratoryDto> CreateAsync(CreateUpdateLaboratoryDto input)
    {
        // Validate Code unique
        await _validationService.ValidateUniqueAsync(
            Repository,
            x => x.Code == input.Code,
            "code",
            $"Mã khoa phòng '{input.Code}' đã tồn tại");

        // Validate Department exists
        var department = await _departmentRepository.FindAsync(input.DepartmentId);
        if (department == null)
        {
            throw new UserFriendlyException("Phòng ban không tồn tại");
        }

        var entity = await Repository.InsertAsync(
            new Laboratory(GuidGenerator.Create(), input.Code, input.DepartmentId)
            {
                TechnicalManagerIds = NormalizeIds(input.TechnicalManagerIds),
                IsActive = input.IsActive,
            },
            autoSave: true);

        return await GetAsync(entity.Id);
    }

    public override async Task<LaboratoryDto> UpdateAsync(Guid id, CreateUpdateLaboratoryDto input)
    {
        // Validate Code unique (exclude current)
        await _validationService.ValidateUniqueAsync(
            Repository,
            x => x.Code == input.Code,
            "code",
            $"Mã khoa phòng '{input.Code}' đã tồn tại",
            excludeId: id);

        // Validate Department exists
        var department = await _departmentRepository.FindAsync(input.DepartmentId);
        if (department == null)
        {
            throw new UserFriendlyException("Phòng ban không tồn tại");
        }

        var entity = await Repository.GetAsync(id);
        var newManagerIds = NormalizeIds(input.TechnicalManagerIds);
        var managersChanged = !entity.TechnicalManagerIds.SequenceEqual(newManagerIds);

        entity.Code = input.Code;
        entity.DepartmentId = input.DepartmentId;
        // Gán list mới (không sửa tại chỗ) để EF nhận thay đổi cột mảng
        entity.TechnicalManagerIds = newManagerIds;
        entity.IsActive = input.IsActive;

        await Repository.UpdateAsync(entity);

        if (managersChanged)
        {
            await CascadeTechnicalManagersToActiveTasksAsync(id, newManagerIds);
        }

        return await GetAsync(id);
    }

    private static List<Guid> NormalizeIds(IEnumerable<Guid>? ids)
        => ids?.Where(x => x != Guid.Empty).Distinct().ToList() ?? new List<Guid>();

    /// <summary>
    /// Đồng bộ danh sách QLKT xuống các nhiệm vụ chưa gửi QA; nhiệm vụ đã gửi QA giữ nguyên QLKT tại thời điểm đó.
    /// </summary>
    private async Task CascadeTechnicalManagersToActiveTasksAsync(Guid laboratoryId, List<Guid> newManagerIds)
    {
        var activeTasks = await _laboratoryTaskRepository.GetListAsync(
            t => t.LaboratoryId == laboratoryId
                 && t.Status != LaboratoryTaskStatus.SentToQuality);
        foreach (var task in activeTasks)
        {
            task.TechnicalManagerIds = newManagerIds.ToList();
            await _laboratoryTaskRepository.UpdateAsync(task);
        }
    }

    private async Task EnrichWithTechnicalManagerNamesAsync(List<LaboratoryDto> dtos)
    {
        var names = await _userNameProvider.GetUserNamesAsync(
            dtos.SelectMany(d => d.TechnicalManagerIds).Select(id => (Guid?)id));
        foreach (var dto in dtos)
        {
            dto.TechnicalManagerName = names.JoinNames(dto.TechnicalManagerIds);
            dto.TechnicalManagerNames = dto.TechnicalManagerIds
                .Where(names.ContainsKey)
                .ToDictionary(id => id, id => names[id]);
        }
    }
}
