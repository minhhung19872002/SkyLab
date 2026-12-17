using System;

namespace LabSpecimenManagement.SpecimenHistories;

/// <summary>
/// Mẫu đang lưu (TestRequestSample) dùng cho dropdown khi thêm Lịch sử lưu mẫu (bug #22).
/// </summary>
public class StoredSampleLookupDto
{
    public Guid Id { get; set; }
    public string SampleCode { get; set; }
    public string? SampleName { get; set; }
    public string? ContractNumber { get; set; }
}

public class GetStoredSampleLookupDto
{
    public string? Search { get; set; }
    public int MaxResultCount { get; set; } = 50;
}
