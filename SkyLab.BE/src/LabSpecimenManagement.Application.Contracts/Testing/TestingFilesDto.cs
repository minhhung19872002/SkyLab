using System;
using System.Collections.Generic;

namespace LabSpecimenManagement.Testing;

/// <summary>
/// Dữ liệu drawer "Tài liệu thử nghiệm" của 1 công việc (hợp đồng × phòng lab): tài liệu dùng chung +
/// hình trước / sau thử nghiệm theo nhóm (Chung + từng mẫu).
/// </summary>
public class TestingFilesDto
{
    public Guid LaboratoryTaskId { get; set; }

    /// <summary>Số hợp đồng / phiếu yêu cầu.</summary>
    public string? ContractNumber { get; set; }

    public int MaxImagesPerType { get; set; } = TestingFileConsts.MaxImagesPerType;

    /// <summary>Được thêm / xóa tài liệu và "Hình ảnh chung".</summary>
    public bool CanManageCommon { get; set; }

    public List<TestingFileSampleDto> Samples { get; set; } = new();

    public List<TestingDocumentDto> Documents { get; set; } = new();

    public List<TestingFileImageDto> Images { get; set; } = new();
}

public class TestingFileSampleDto
{
    public Guid SampleId { get; set; }

    public string? SampleCode { get; set; }

    public string? SampleName { get; set; }

    /// <summary>Được thêm / xóa hình của mẫu này.</summary>
    public bool CanManage { get; set; }
}

public class TestingDocumentDto
{
    public Guid Id { get; set; }

    public string FileId { get; set; } = null!;

    public string FileName { get; set; } = null!;

    public long FileSize { get; set; }

    public DateTime CreationTime { get; set; }

    public Guid? CreatorId { get; set; }

    public string? CreatorName { get; set; }
}

public class TestingFileImageDto
{
    public Guid Id { get; set; }

    /// <summary>null = Hình ảnh chung.</summary>
    public Guid? SampleId { get; set; }

    public string FileId { get; set; } = null!;

    public string FileName { get; set; } = null!;

    public long FileSize { get; set; }

    public SampleTestingImageType ImageType { get; set; }

    /// <summary>Số "Hình n".</summary>
    public int DisplayNo { get; set; }

    public DateTime CreationTime { get; set; }

    public Guid? CreatorId { get; set; }

    public string? CreatorName { get; set; }
}

public class TestingFileLogDto
{
    public Guid Id { get; set; }

    public TestingFileKind Kind { get; set; }

    public TestingFileAction Action { get; set; }

    public string Title { get; set; } = null!;

    public string? Detail { get; set; }

    public Guid? SampleId { get; set; }

    public string? UserName { get; set; }

    public DateTime CreationTime { get; set; }
}

/// <summary>1 tệp tải lên (đọc từ IFormFile ở controller).</summary>
public class TestingFileContentInput
{
    public string FileName { get; set; } = null!;

    public byte[] Content { get; set; } = Array.Empty<byte>();
}

public class DeleteTestingImagesInput
{
    public List<Guid> ImageIds { get; set; } = new();
}

/// <summary>Màn gọi xem lịch sử — quyết định quyền cần có.</summary>
public enum TestingFileHistoryScope
{
    /// <summary>Màn Chi tiết công việc (QLCV) — quyền LaboratoryTasks.ViewFileHistory.</summary>
    Task = 1,

    /// <summary>Màn Chi tiết thử nghiệm (TNV) — quyền Tests.ViewFileHistory.</summary>
    Testing = 2
}
