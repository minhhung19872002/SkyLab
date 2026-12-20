using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.MasterData.SampleTypeCategories;
using Microsoft.AspNetCore.Hosting;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;

namespace LabSpecimenManagement.MasterData;

[RemoteService(IsEnabled = false)]
public class MasterDataStatisticsAppService : ApplicationService, IMasterDataStatisticsAppService
{
    private readonly IRepository<Department, Guid> _departmentRepository;
    private readonly IRepository<Laboratory, Guid> _laboratoryRepository;
    private readonly IRepository<SampleTypeCategory, Guid> _sampleTypeCategoryRepository;
    private readonly IRepository<SampleCondition, Guid> _sampleConditionRepository;
    private readonly IRepository<SpecimenType, Guid> _specimenTypeRepository;
    private readonly IRepository<TestMethod, Guid> _testMethodRepository;
    private readonly IRepository<Standard, Guid> _standardRepository;
    private readonly IRepository<StorageLocation, Guid> _storageLocationRepository;
    private readonly IRepository<Customer, Guid> _customerRepository;
    private readonly IRepository<IndicatorGroup, Guid> _indicatorGroupRepository;
    private readonly IRepository<Indicator, Guid> _indicatorRepository;
    private readonly IRepository<TestResultValue, Guid> _testResultValueRepository;
    private readonly IRepository<Note, Guid> _noteRepository;
    private readonly IRepository<MeasureUnit, Guid> _measureUnitRepository;
    private readonly IWebHostEnvironment _environment;

    public MasterDataStatisticsAppService(
        IRepository<Department, Guid> departmentRepository,
        IRepository<Laboratory, Guid> laboratoryRepository,
        IRepository<SampleTypeCategory, Guid> sampleTypeCategoryRepository,
        IRepository<SampleCondition, Guid> sampleConditionRepository,
        IRepository<SpecimenType, Guid> specimenTypeRepository,
        IRepository<TestMethod, Guid> testMethodRepository,
        IRepository<Standard, Guid> standardRepository,
        IRepository<StorageLocation, Guid> storageLocationRepository,
        IRepository<Customer, Guid> customerRepository,
        IRepository<IndicatorGroup, Guid> indicatorGroupRepository,
        IRepository<Indicator, Guid> indicatorRepository,
        IRepository<TestResultValue, Guid> testResultValueRepository,
        IRepository<Note, Guid> noteRepository,
        IRepository<MeasureUnit, Guid> measureUnitRepository,
        IWebHostEnvironment environment)
    {
        _departmentRepository = departmentRepository;
        _laboratoryRepository = laboratoryRepository;
        _sampleTypeCategoryRepository = sampleTypeCategoryRepository;
        _sampleConditionRepository = sampleConditionRepository;
        _specimenTypeRepository = specimenTypeRepository;
        _testMethodRepository = testMethodRepository;
        _standardRepository = standardRepository;
        _storageLocationRepository = storageLocationRepository;
        _customerRepository = customerRepository;
        _indicatorGroupRepository = indicatorGroupRepository;
        _indicatorRepository = indicatorRepository;
        _testResultValueRepository = testResultValueRepository;
        _noteRepository = noteRepository;
        _measureUnitRepository = measureUnitRepository;
        _environment = environment;
    }

    public async Task<MasterDataStatisticsDto> GetStatisticsAsync()
    {
        var departmentCount = await _departmentRepository.CountAsync();
        // Bug #50: LaboratoryAppService.GetAllAsync JOIN Phòng ban → khoa phòng trỏ tới
        // phòng ban đã xóa không hiện trong bảng; đếm cùng điều kiện để số trên menu khớp số dòng.
        var labQuery = await _laboratoryRepository.GetQueryableAsync();
        var deptQuery = await _departmentRepository.GetQueryableAsync();
        var laboratoryCount = await AsyncExecuter.CountAsync(
            from lab in labQuery
            join dept in deptQuery on lab.DepartmentId equals dept.Id
            select lab.Id);
        var sampleTypeCategoryCount = await _sampleTypeCategoryRepository.CountAsync();
        var sampleConditionCount = await _sampleConditionRepository.CountAsync();
        var specimenTypeCount = await _specimenTypeRepository.CountAsync();
        var testMethodCount = await _testMethodRepository.CountAsync();
        var standardCount = await _standardRepository.CountAsync();
        var storageLocationCount = await _storageLocationRepository.CountAsync();
        var customerCount = await _customerRepository.CountAsync();
        var indicatorGroupCount = await _indicatorGroupRepository.CountAsync();
        var indicatorCount = await _indicatorRepository.CountAsync();
        var testResultValueCount = await _testResultValueRepository.CountAsync();
        var noteCount = await _noteRepository.CountAsync();
        var measureUnitCount = await _measureUnitRepository.CountAsync();

        // Count form templates from file system
        var formTemplateCount = 0;
        var templatesPath = Path.Combine(_environment.WebRootPath ?? "", "templates");
        if (Directory.Exists(templatesPath))
        {
            formTemplateCount = Directory.GetFiles(templatesPath)
                .Count(f =>
                {
                    var fn = Path.GetFileName(f);
                    return fn.Contains(".template.", StringComparison.OrdinalIgnoreCase)
                        || fn.Contains(".template_", StringComparison.OrdinalIgnoreCase);
                });
        }

        return new MasterDataStatisticsDto
        {
            DepartmentCount = (int)departmentCount,
            LaboratoryCount = (int)laboratoryCount,
            SampleTypeCategoryCount = (int)sampleTypeCategoryCount,
            SampleConditionCount = (int)sampleConditionCount,
            SpecimenTypeCount = (int)specimenTypeCount,
            TestMethodCount = (int)testMethodCount,
            StandardCount = (int)standardCount,
            StorageLocationCount = (int)storageLocationCount,
            CustomerCount = (int)customerCount,
            IndicatorGroupCount = (int)indicatorGroupCount,
            IndicatorCount = (int)indicatorCount,
            FormTemplateCount = formTemplateCount,
            TestResultValueCount = (int)testResultValueCount,
            NoteCount = (int)noteCount,
            MeasureUnitCount = (int)measureUnitCount
        };
    }
}
