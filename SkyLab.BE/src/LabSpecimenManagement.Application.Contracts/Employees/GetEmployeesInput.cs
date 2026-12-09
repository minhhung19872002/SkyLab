using System;
using Volo.Abp.Application.Dtos;

namespace LabSpecimenManagement.Employees;

public class GetEmployeesInput : PagedAndSortedResultRequestDto
{
    public string? Filter { get; set; }
    public Guid? DepartmentId { get; set; }
    public string? Role { get; set; }
    public bool? IsActive { get; set; }

    /// <summary>Chỉ dùng khi đang xem "Tất cả chi nhánh": lọc thêm theo 1 chi nhánh.</summary>
    public Guid? BranchId { get; set; }
}
