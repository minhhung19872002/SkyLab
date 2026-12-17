using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace LabSpecimenManagement.SpecimenHistories;

public interface ISpecimenHistoryAppService : ICrudAppService<
    SpecimenHistoryDto,
    Guid,
    PagedAndSortedResultRequestDto,
    CreateSpecimenHistoryDto,
    UpdateSpecimenHistoryDto>
{
    Task<PagedResultDto<SpecimenHistoryDto>> GetFilteredListAsync(GetSpecimenHistoryListDto input);
    Task<ListResultDto<SpecimenHistoryDto>> GetBySpecimenAsync(Guid specimenId);

    /// <summary>
    /// Mẫu đang lưu (TestRequestSample: TR Status >= SampleSent, SampleStorage = Yes, !IsCancelled)
    /// để chọn khi thêm Lịch sử lưu mẫu (bug #22).
    /// </summary>
    Task<ListResultDto<StoredSampleLookupDto>> GetStoredSampleLookupAsync(GetStoredSampleLookupDto input);
}
