using Volo.Abp.Application.Dtos;

namespace LabSpecimenManagement.MasterData.MeasureUnits;

/// <summary>
/// DTO lọc / tìm kiếm Đơn vị tính
/// </summary>
public class MeasureUnitFilterDto : PagedAndSortedResultRequestDto
{
    /// <summary>Từ khoá tìm theo mã hoặc tên</summary>
    public string? Search { get; set; }

    /// <summary>Lọc theo trạng thái hoạt động</summary>
    public bool? IsActive { get; set; }
}
