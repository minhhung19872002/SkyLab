using System;

namespace LabSpecimenManagement.MasterData.Organizations;

/// <summary>
/// Gom tham số thành DTO để ABP bind qua query string. Để rời <c>Guid? excludeId</c> thì
/// ABP đưa nó vào path (<c>duplicate-phone-names/{excludeId}</c>) → FE gọi không khớp route.
/// </summary>
public class GetDuplicatePhoneNamesInput
{
    public string? Phone { get; set; }
    public string? SecondaryPhone { get; set; }
    public Guid? ExcludeId { get; set; }
}
