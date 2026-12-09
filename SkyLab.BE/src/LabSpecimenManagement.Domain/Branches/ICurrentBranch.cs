using System;

namespace LabSpecimenManagement.Branches;

/// <summary>
/// Chi nhánh đang làm việc của request hiện tại (lấy từ header <see cref="BranchConsts.HeaderName"/>).
/// <list type="bullet">
/// <item><see cref="Id"/> có giá trị: đang làm việc tại 1 chi nhánh cụ thể.</item>
/// <item><see cref="IsAllBranches"/> = true: đang xem "Tất cả chi nhánh".</item>
/// <item>Cả hai đều trống + <see cref="IsResolved"/> = true: user chưa được phân công chi nhánh nào → không thấy dữ liệu.</item>
/// <item><see cref="IsResolved"/> = false: chưa có ngữ cảnh (job nền, request ẩn danh, seed...) → không lọc.</item>
/// </list>
/// </summary>
public interface ICurrentBranch
{
    Guid? Id { get; }

    bool IsAllBranches { get; }

    bool IsResolved { get; }

    IDisposable Change(Guid? branchId, bool isAllBranches = false);
}
