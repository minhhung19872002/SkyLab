using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using LabSpecimenManagement.Common.Exceptions;
using LabSpecimenManagement.Import;
using LabSpecimenManagement.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Validation;

namespace LabSpecimenManagement.Controllers;

[RemoteService]
[Route("api/v1/import")]
[Authorize(LabSpecimenManagementPermissions.Import.Default)]
public class ImportController : LabSpecimenManagementController
{
    private readonly IImportAppService _importAppService;
    private readonly IWebHostEnvironment _webHostEnvironment;

    public ImportController(
        IImportAppService importAppService,
        IWebHostEnvironment webHostEnvironment)
    {
        _importAppService = importAppService;
        _webHostEnvironment = webHostEnvironment;
    }

    #region Preview Endpoints

    [HttpPost("test-requests/preview")]
    [Authorize(LabSpecimenManagementPermissions.Import.TestRequests)]
    public virtual async Task<ImportPreviewDto<TestRequestImportRow>> PreviewTestRequestsAsync(IFormFile file)
    {
        ValidateFile(file);
        using var stream = file.OpenReadStream();
        return await _importAppService.PreviewTestRequestsAsync(stream);
    }

    [HttpPost("specimens/preview")]
    [Authorize(LabSpecimenManagementPermissions.Import.Specimens)]
    public virtual async Task<ImportPreviewDto<SpecimenImportRow>> PreviewSpecimensAsync(IFormFile file)
    {
        ValidateFile(file);
        using var stream = file.OpenReadStream();
        return await _importAppService.PreviewSpecimensAsync(stream);
    }

    [HttpPost("customers/preview")]
    [Authorize(LabSpecimenManagementPermissions.Import.Customers)]
    public virtual async Task<ImportPreviewDto<CustomerImportRow>> PreviewCustomersAsync(IFormFile file)
    {
        ValidateFile(file);
        using var stream = file.OpenReadStream();
        return await _importAppService.PreviewCustomersAsync(stream);
    }

    [HttpPost("test-methods/preview")]
    [Authorize(LabSpecimenManagementPermissions.Import.TestMethods)]
    public virtual async Task<ImportPreviewDto<TestMethodImportRow>> PreviewTestMethodsAsync(IFormFile file)
    {
        ValidateFile(file);
        using var stream = file.OpenReadStream();
        return await _importAppService.PreviewTestMethodsAsync(stream);
    }

    #endregion

    #region Import Endpoints

    [HttpPost("test-requests")]
    [Authorize(LabSpecimenManagementPermissions.Import.TestRequests)]
    public virtual async Task<ImportResultDto> ImportTestRequestsAsync(IFormFile file)
    {
        ValidateFile(file);
        using var stream = file.OpenReadStream();
        return await _importAppService.ImportTestRequestsAsync(stream);
    }

    [HttpPost("specimens")]
    [Authorize(LabSpecimenManagementPermissions.Import.Specimens)]
    public virtual async Task<ImportResultDto> ImportSpecimensAsync(IFormFile file)
    {
        ValidateFile(file);
        using var stream = file.OpenReadStream();
        return await _importAppService.ImportSpecimensAsync(stream);
    }

    [HttpPost("customers")]
    [Authorize(LabSpecimenManagementPermissions.Import.Customers)]
    public virtual async Task<ImportResultDto> ImportCustomersAsync(IFormFile file)
    {
        ValidateFile(file);
        using var stream = file.OpenReadStream();
        return await _importAppService.ImportCustomersAsync(stream);
    }

    [HttpPost("test-methods")]
    [Authorize(LabSpecimenManagementPermissions.Import.TestMethods)]
    public virtual async Task<ImportResultDto> ImportTestMethodsAsync(IFormFile file)
    {
        ValidateFile(file);
        using var stream = file.OpenReadStream();
        return await _importAppService.ImportTestMethodsAsync(stream);
    }

    #endregion

    #region Template Endpoints

    [HttpGet("test-requests/template")]
    [Authorize(LabSpecimenManagementPermissions.Import.TestRequests)]
    public virtual IActionResult GetTestRequestTemplate()
    {
        var bytes = _importAppService.GetTestRequestTemplate();
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Template_YeuCauThuNghiem.xlsx");
    }

    [HttpGet("specimens/template")]
    [Authorize(LabSpecimenManagementPermissions.Import.Specimens)]
    public virtual IActionResult GetSpecimenTemplate()
    {
        var bytes = _importAppService.GetSpecimenTemplate();
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Template_Mau.xlsx");
    }

    [HttpGet("customers/template")]
    [Authorize(LabSpecimenManagementPermissions.Import.Customers)]
    public virtual IActionResult GetCustomerTemplate()
    {
        var bytes = _importAppService.GetCustomerTemplate();
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Template_KhachHang.xlsx");
    }

    [HttpGet("test-methods/template")]
    [Authorize(LabSpecimenManagementPermissions.Import.TestMethods)]
    public virtual IActionResult GetTestMethodTemplate()
    {
        var bytes = _importAppService.GetTestMethodTemplate();
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Template_PhuongPhapThuNghiem.xlsx");
    }

    /// <summary>
    /// Get template for importing TestMethods with Indicators
    /// </summary>
    [HttpGet("test-methods-with-indicators/template")]
    [Authorize(LabSpecimenManagementPermissions.Import.TestMethods)]
    public virtual async Task<IActionResult> GetTestMethodWithIndicatorsTemplateAsync()
    {
        var bytes = await _importAppService.GetTestMethodWithIndicatorsTemplateAsync();
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Template_PhuongPhapThu.xlsx");
    }

    #endregion

    #region TestMethod with Indicators Import

    /// <summary>
    /// Preview TestMethod with Indicators import - validates data without saving
    /// </summary>
    [HttpPost("test-methods-with-indicators/preview")]
    [Authorize(LabSpecimenManagementPermissions.Import.TestMethods)]
    [DisableValidation]
    public virtual async Task<TestMethodImportPreviewDto> PreviewTestMethodsWithIndicatorsAsync(IFormFile file)
    {
        ValidateFile(file);
        // Convert to byte array to avoid ABP validation issues with Stream
        using var memoryStream = new System.IO.MemoryStream();
        await file.CopyToAsync(memoryStream);
        var fileBytes = memoryStream.ToArray();
        return await _importAppService.PreviewTestMethodsWithIndicatorsAsync(fileBytes);
    }

    /// <summary>
    /// Import TestMethods: chỉ thêm mới, tên trùng PP đã có / trùng trong file → lỗi, không ghi gì
    /// </summary>
    [HttpPost("test-methods-with-indicators")]
    [Authorize(LabSpecimenManagementPermissions.Import.TestMethods)]
    [DisableValidation]
    public virtual async Task<ImportResultDto> ImportTestMethodsWithIndicatorsAsync(IFormFile file)
    {
        ValidateFile(file);
        // Convert to byte array to avoid ABP validation issues with Stream
        using var memoryStream = new System.IO.MemoryStream();
        await file.CopyToAsync(memoryStream);
        var fileBytes = memoryStream.ToArray();
        return await _importAppService.ImportTestMethodsWithIndicatorsAsync(fileBytes);
    }

    #endregion

    #region Standard with Indicators Import

    /// <summary>
    /// Get template for importing Standards with Indicators
    /// </summary>
    [HttpGet("standards-with-indicators/template")]
    [Authorize(LabSpecimenManagementPermissions.Import.Standards)]
    public virtual async Task<IActionResult> GetStandardWithIndicatorsTemplateAsync()
    {
        var bytes = await _importAppService.GetStandardWithIndicatorsTemplateAsync();
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Template_TieuChuan.xlsx");
    }

    /// <summary>
    /// Preview Standard with Indicators import - validates data without saving
    /// </summary>
    [HttpPost("standards-with-indicators/preview")]
    [Authorize(LabSpecimenManagementPermissions.Import.Standards)]
    [DisableValidation]
    public virtual async Task<StandardImportPreviewDto> PreviewStandardsWithIndicatorsAsync(IFormFile file)
    {
        ValidateFile(file);
        using var memoryStream = new System.IO.MemoryStream();
        await file.CopyToAsync(memoryStream);
        var fileBytes = memoryStream.ToArray();
        return await _importAppService.PreviewStandardsWithIndicatorsAsync(fileBytes);
    }

    /// <summary>
    /// Import Standards with Indicators (upsert logic)
    /// </summary>
    [HttpPost("standards-with-indicators")]
    [Authorize(LabSpecimenManagementPermissions.Import.Standards)]
    [DisableValidation]
    public virtual async Task<ImportResultDto> ImportStandardsWithIndicatorsAsync(IFormFile file)
    {
        ValidateFile(file);
        using var memoryStream = new System.IO.MemoryStream();
        await file.CopyToAsync(memoryStream);
        var fileBytes = memoryStream.ToArray();
        return await _importAppService.ImportStandardsWithIndicatorsAsync(fileBytes);
    }

    #endregion

    #region Organization Import (CS/DN)

    /// <summary>
    /// Get template for importing Organization (CS/DN)
    /// </summary>
    [HttpGet("organization-test-requests/template")]
    [Authorize(LabSpecimenManagementPermissions.Import.Customers)]
    public virtual async Task<IActionResult> GetOrganizationTestRequestTemplateAsync()
    {
        var bytes = await _importAppService.GetOrganizationTestRequestTemplateAsync();
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Template_CSDN.xlsx");
    }

    /// <summary>
    /// Preview Organization import - validates data without saving
    /// Organization upsert: match by OrganizationName (trim, case-insensitive)
    /// </summary>
    [HttpPost("organization-test-requests/preview")]
    [Authorize(LabSpecimenManagementPermissions.Import.Customers)]
    [DisableValidation]
    public virtual async Task<OrganizationTestRequestImportPreviewDto> PreviewOrganizationTestRequestsAsync(IFormFile file)
    {
        ValidateFile(file);
        using var memoryStream = new System.IO.MemoryStream();
        await file.CopyToAsync(memoryStream);
        var fileBytes = memoryStream.ToArray();
        return await _importAppService.PreviewOrganizationTestRequestsAsync(fileBytes);
    }

    /// <summary>
    /// Import Organizations from Excel file
    /// Organization upsert: match by OrganizationName (trim, case-insensitive)
    /// </summary>
    [HttpPost("organization-test-requests")]
    [Authorize(LabSpecimenManagementPermissions.Import.Customers)]
    [DisableValidation]
    public virtual async Task<ImportResultDto> ImportOrganizationTestRequestsAsync(IFormFile file, [FromForm] string? codeOverrides = null)
    {
        ValidateFile(file);
        using var memoryStream = new System.IO.MemoryStream();
        await file.CopyToAsync(memoryStream);
        var fileBytes = memoryStream.ToArray();

        // Parse FE-resolved location code overrides
        List<LocationCodeOverride>? overrides = null;
        if (!string.IsNullOrWhiteSpace(codeOverrides))
        {
            overrides = System.Text.Json.JsonSerializer.Deserialize<List<LocationCodeOverride>>(codeOverrides, new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        return await _importAppService.ImportOrganizationTestRequestsAsync(fileBytes, overrides);
    }

    #endregion

    #region IndicatorGroup + Indicator Import

    /// <summary>
    /// Get template for importing IndicatorGroup + Indicator
    /// </summary>
    [HttpGet("indicator-groups/template")]
    [Authorize(LabSpecimenManagementPermissions.Import.Default)]
    public virtual async Task<IActionResult> GetIndicatorGroupTemplateAsync()
    {
        var bytes = await _importAppService.GetIndicatorGroupTemplateAsync();
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Template_NhomChiTieu.xlsx");
    }

    /// <summary>
    /// Preview IndicatorGroup + Indicator import - validates data without saving
    /// IndicatorGroup upsert: match by Name (trim, case-insensitive)
    /// Indicator upsert: match by Name (trim, case-insensitive)
    /// </summary>
    [HttpPost("indicator-groups/preview")]
    [Authorize(LabSpecimenManagementPermissions.Import.Default)]
    [DisableValidation]
    public virtual async Task<IndicatorGroupImportPreviewDto> PreviewIndicatorGroupsAsync(IFormFile file)
    {
        ValidateFile(file);
        using var memoryStream = new System.IO.MemoryStream();
        await file.CopyToAsync(memoryStream);
        var fileBytes = memoryStream.ToArray();
        return await _importAppService.PreviewIndicatorGroupsAsync(fileBytes);
    }

    /// <summary>
    /// Import IndicatorGroup + Indicator from Excel file
    /// IndicatorGroup upsert: match by Name (trim, case-insensitive)
    /// Indicator upsert: match by Name (trim, case-insensitive)
    /// </summary>
    [HttpPost("indicator-groups")]
    [Authorize(LabSpecimenManagementPermissions.Import.Default)]
    [DisableValidation]
    public virtual async Task<ImportResultDto> ImportIndicatorGroupsAsync(IFormFile file)
    {
        ValidateFile(file);
        using var memoryStream = new System.IO.MemoryStream();
        await file.CopyToAsync(memoryStream);
        var fileBytes = memoryStream.ToArray();
        return await _importAppService.ImportIndicatorGroupsAsync(fileBytes);
    }

    #endregion

    #region Admin IndicatorGroup + Indicator Import (ID-based matching)

    [HttpGet("indicator-groups/admin-template")]
    [Authorize(LabSpecimenManagementPermissions.Import.Default)]
    public virtual async Task<IActionResult> GetAdminIndicatorGroupTemplateAsync()
    {
        var bytes = await _importAppService.GetAdminIndicatorGroupTemplateAsync();
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "AdminTemplate_NhomChiTieu.xlsx");
    }

    [HttpPost("indicator-groups/admin-preview")]
    [Authorize(LabSpecimenManagementPermissions.Import.Default)]
    [DisableValidation]
    public virtual async Task<AdminIndicatorNamePreviewDto> PreviewAdminIndicatorGroupsAsync(IFormFile file)
    {
        ValidateFile(file);
        using var memoryStream = new System.IO.MemoryStream();
        await file.CopyToAsync(memoryStream);
        var fileBytes = memoryStream.ToArray();
        return await _importAppService.PreviewAdminIndicatorGroupsAsync(fileBytes);
    }

    [HttpPost("indicator-groups/admin")]
    [Authorize(LabSpecimenManagementPermissions.Import.Default)]
    [DisableValidation]
    public virtual async Task<ImportResultDto> ImportAdminIndicatorGroupsAsync(IFormFile file)
    {
        ValidateFile(file);
        using var memoryStream = new System.IO.MemoryStream();
        await file.CopyToAsync(memoryStream);
        var fileBytes = memoryStream.ToArray();
        return await _importAppService.ImportAdminIndicatorGroupsAsync(fileBytes);
    }

    #endregion

    #region Admin TestMethod Import (ID | Tên phương pháp | Action A/U/D — khớp theo ID)

    [HttpGet("test-methods/admin-template")]
    [Authorize(LabSpecimenManagementPermissions.Import.Default)]
    public virtual async Task<IActionResult> GetAdminTestMethodTemplateAsync()
    {
        var bytes = await _importAppService.GetAdminTestMethodTemplateAsync();
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "AdminTemplate_PhuongPhapThu.xlsx");
    }

    [HttpPost("test-methods/admin-preview")]
    [Authorize(LabSpecimenManagementPermissions.Import.Default)]
    [DisableValidation]
    public virtual async Task<AdminTestMethodPreviewDto> PreviewAdminTestMethodsAsync(IFormFile file)
    {
        ValidateFile(file);
        using var memoryStream = new System.IO.MemoryStream();
        await file.CopyToAsync(memoryStream);
        return await _importAppService.PreviewAdminTestMethodsAsync(memoryStream.ToArray());
    }

    [HttpPost("test-methods/admin")]
    [Authorize(LabSpecimenManagementPermissions.Import.Default)]
    [DisableValidation]
    public virtual async Task<ImportResultDto> ImportAdminTestMethodsAsync(IFormFile file)
    {
        ValidateFile(file);
        using var memoryStream = new System.IO.MemoryStream();
        await file.CopyToAsync(memoryStream);
        return await _importAppService.ImportAdminTestMethodsAsync(memoryStream.ToArray());
    }

    #endregion

    #region Specimen Import for TestRequestForm

    /// <summary>
    /// Get template for importing Specimens in TestRequestForm
    /// Template columns: Loại mẫu, Tên mẫu, Lượng mẫu, Chỉ tiêu kiểm nghiệm, Tình trạng mẫu, Phương pháp, Địa chỉ lấy mẫu,
    /// Số mẫu lấy, Mã vùng trồng, Mã đóng gói, Biển số xe, Số rơ-moóc, Số container
    /// </summary>
    [HttpGet("specimens-for-test-request/template")]
    [Authorize]
    public virtual IActionResult GetSpecimenForTestRequestTemplate()
    {
        var templatePath = System.IO.Path.Combine(_webHostEnvironment.WebRootPath,
            "templates", "Meta Data Template", "Phiếu thử nghiệm.xlsx");

        if (!System.IO.File.Exists(templatePath))
        {
            return NotFound("Template file not found");
        }

        var bytes = System.IO.File.ReadAllBytes(templatePath);
        return File(bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "Template_PhieuThuNghiem.xlsx");
    }

    /// <summary>
    /// Preview Specimens for TestRequest import - validates data without saving
    /// Groups rows by SampleName, validates Indicators exist
    /// </summary>
    [HttpPost("specimens-for-test-request/preview")]
    [Authorize] // Any authenticated user can preview
    [DisableValidation]
    public virtual async Task<SpecimenForTestRequestImportPreviewDto> PreviewSpecimensForTestRequestAsync(IFormFile file)
    {
        ValidateFile(file);
        using var memoryStream = new System.IO.MemoryStream();
        await file.CopyToAsync(memoryStream);
        var fileBytes = memoryStream.ToArray();
        return await _importAppService.PreviewSpecimensForTestRequestAsync(fileBytes);
    }

    #endregion

    #region SampleTypeCategory Import

    /// <summary>
    /// Get template for importing SampleTypeCategory
    /// Template columns: Tên Danh mục loại, Mô tả
    /// </summary>
    [HttpGet("sample-type-categories/template")]
    [Authorize(LabSpecimenManagementPermissions.MasterData.Default)]
    public virtual async Task<IActionResult> GetSampleTypeCategoryTemplateAsync()
    {
        var bytes = await _importAppService.GetSampleTypeCategoryTemplateAsync();
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Danh_muc_loai_mau.xlsx");
    }

    /// <summary>
    /// Preview SampleTypeCategory import - validates data without saving
    /// Upsert: match by Name (normalized, case-insensitive)
    /// </summary>
    [HttpPost("sample-type-categories/preview")]
    [Authorize(LabSpecimenManagementPermissions.MasterData.Create)]
    [DisableValidation]
    public virtual async Task<SampleTypeCategoryImportPreviewDto> PreviewSampleTypeCategoriesAsync(IFormFile file)
    {
        ValidateFile(file);
        using var memoryStream = new System.IO.MemoryStream();
        await file.CopyToAsync(memoryStream);
        var fileBytes = memoryStream.ToArray();
        return await _importAppService.PreviewSampleTypeCategoriesAsync(fileBytes);
    }

    /// <summary>
    /// Import SampleTypeCategories from Excel file
    /// Upsert logic: match by Name (normalized, case-insensitive)
    /// </summary>
    [HttpPost("sample-type-categories")]
    [Authorize(LabSpecimenManagementPermissions.MasterData.Create)]
    [DisableValidation]
    public virtual async Task<ImportResultDto> ImportSampleTypeCategoriesAsync(IFormFile file)
    {
        ValidateFile(file);
        using var memoryStream = new System.IO.MemoryStream();
        await file.CopyToAsync(memoryStream);
        var fileBytes = memoryStream.ToArray();
        return await _importAppService.ImportSampleTypeCategoriesAsync(fileBytes);
    }

    #endregion

    #region SpecimenType Import

    /// <summary>
    /// Get template for importing SpecimenType
    /// Template trống, cột: Tên Danh mục nền mẫu, Nền mẫu
    /// </summary>
    [HttpGet("specimen-types/template")]
    [Authorize(LabSpecimenManagementPermissions.MasterData.Default)]
    public virtual async Task<IActionResult> GetSpecimenTypeTemplateAsync()
    {
        var bytes = await _importAppService.GetSpecimenTypeTemplateAsync();
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Nen_Mau.xlsx");
    }

    /// <summary>
    /// Preview SpecimenType import - validates data without saving
    /// Chỉ thêm mới: tên nền mẫu trùng nền mẫu đã có / trùng trong file → lỗi
    /// Auto-generate unique Code for new SpecimenTypes
    /// </summary>
    [HttpPost("specimen-types/preview")]
    [Authorize(LabSpecimenManagementPermissions.MasterData.Create)]
    [DisableValidation]
    public virtual async Task<SpecimenTypeImportPreviewDto> PreviewSpecimenTypesAsync(IFormFile file)
    {
        ValidateFile(file);
        using var memoryStream = new System.IO.MemoryStream();
        await file.CopyToAsync(memoryStream);
        var fileBytes = memoryStream.ToArray();
        return await _importAppService.PreviewSpecimenTypesAsync(fileBytes);
    }

    /// <summary>
    /// Import SpecimenTypes from Excel file
    /// Chỉ thêm mới: có dòng lỗi thì không ghi gì
    /// Auto-generate unique Code for new SpecimenTypes
    /// </summary>
    [HttpPost("specimen-types")]
    [Authorize(LabSpecimenManagementPermissions.MasterData.Create)]
    [DisableValidation]
    public virtual async Task<ImportResultDto> ImportSpecimenTypesAsync(IFormFile file)
    {
        ValidateFile(file);
        using var memoryStream = new System.IO.MemoryStream();
        await file.CopyToAsync(memoryStream);
        var fileBytes = memoryStream.ToArray();
        return await _importAppService.ImportSpecimenTypesAsync(fileBytes);
    }

    #endregion

    #region SampleCondition Import

    /// <summary>
    /// Template import Tình trạng mẫu: 2 cột Tình trạng mẫu | Mô tả, đổ sẵn tình trạng mẫu đang có
    /// </summary>
    [HttpGet("sample-conditions/template")]
    [Authorize(LabSpecimenManagementPermissions.MasterData.Default)]
    public virtual async Task<IActionResult> GetSampleConditionTemplateAsync()
    {
        var bytes = await _importAppService.GetSampleConditionTemplateAsync();
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Tinh_Trang_Mau.xlsx");
    }

    /// <summary>
    /// Xem trước import Tình trạng mẫu (không ghi). Chỉ thêm mới: trùng tình trạng đã có / trùng trong file → lỗi
    /// </summary>
    [HttpPost("sample-conditions/preview")]
    [Authorize(LabSpecimenManagementPermissions.MasterData.Create)]
    [DisableValidation]
    public virtual async Task<SampleConditionImportPreviewDto> PreviewSampleConditionsAsync(IFormFile file)
    {
        ValidateFile(file);
        using var memoryStream = new System.IO.MemoryStream();
        await file.CopyToAsync(memoryStream);
        return await _importAppService.PreviewSampleConditionsAsync(memoryStream.ToArray());
    }

    /// <summary>
    /// Import Tình trạng mẫu từ Excel. Có dòng lỗi thì không ghi gì
    /// </summary>
    [HttpPost("sample-conditions")]
    [Authorize(LabSpecimenManagementPermissions.MasterData.Create)]
    [DisableValidation]
    public virtual async Task<ImportResultDto> ImportSampleConditionsAsync(IFormFile file)
    {
        ValidateFile(file);
        using var memoryStream = new System.IO.MemoryStream();
        await file.CopyToAsync(memoryStream);
        return await _importAppService.ImportSampleConditionsAsync(memoryStream.ToArray());
    }

    #endregion

    #region MeasureUnit Import

    /// <summary>
    /// Template import Đơn vị tính: 1 cột Tên đơn vị tính, đổ sẵn ĐVT đang có của chi nhánh
    /// </summary>
    [HttpGet("measure-units/template")]
    [Authorize(LabSpecimenManagementPermissions.MasterData.Default)]
    public virtual async Task<IActionResult> GetMeasureUnitTemplateAsync()
    {
        var bytes = await _importAppService.GetMeasureUnitTemplateAsync();
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Don_Vi_Tinh.xlsx");
    }

    /// <summary>
    /// Xem trước import Đơn vị tính (không ghi). Chỉ thêm mới: trùng ĐVT đã có / trùng trong file → lỗi
    /// </summary>
    [HttpPost("measure-units/preview")]
    [Authorize(LabSpecimenManagementPermissions.MasterData.Create)]
    [DisableValidation]
    public virtual async Task<MeasureUnitImportPreviewDto> PreviewMeasureUnitsAsync(IFormFile file)
    {
        ValidateFile(file);
        using var memoryStream = new System.IO.MemoryStream();
        await file.CopyToAsync(memoryStream);
        return await _importAppService.PreviewMeasureUnitsAsync(memoryStream.ToArray());
    }

    /// <summary>
    /// Import Đơn vị tính từ Excel (mã DVT-XXXX tự sinh). Có dòng lỗi thì không ghi gì
    /// </summary>
    [HttpPost("measure-units")]
    [Authorize(LabSpecimenManagementPermissions.MasterData.Create)]
    [DisableValidation]
    public virtual async Task<ImportResultDto> ImportMeasureUnitsAsync(IFormFile file)
    {
        ValidateFile(file);
        using var memoryStream = new System.IO.MemoryStream();
        await file.CopyToAsync(memoryStream);
        return await _importAppService.ImportMeasureUnitsAsync(memoryStream.ToArray());
    }

    #endregion

    #region Note Import

    /// <summary>
    /// Get template for importing Note
    /// Template columns: Ghi chú
    /// </summary>
    [HttpGet("notes/template")]
    [Authorize(LabSpecimenManagementPermissions.MasterData.Default)]
    public virtual async Task<IActionResult> GetNoteTemplateAsync()
    {
        var bytes = await _importAppService.GetNoteTemplateAsync();
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Ghi_chu.xlsx");
    }

    /// <summary>
    /// Preview Note import - validates data without saving
    /// Upsert: match by Content (normalized, case-insensitive)
    /// </summary>
    [HttpPost("notes/preview")]
    [Authorize(LabSpecimenManagementPermissions.MasterData.Create)]
    [DisableValidation]
    public virtual async Task<NoteImportPreviewDto> PreviewNotesAsync(IFormFile file)
    {
        ValidateFile(file);
        using var memoryStream = new System.IO.MemoryStream();
        await file.CopyToAsync(memoryStream);
        var fileBytes = memoryStream.ToArray();
        return await _importAppService.PreviewNotesAsync(fileBytes);
    }

    /// <summary>
    /// Import Notes from Excel file
    /// Upsert logic: match by Content (normalized, case-insensitive)
    /// </summary>
    [HttpPost("notes")]
    [Authorize(LabSpecimenManagementPermissions.MasterData.Create)]
    [DisableValidation]
    public virtual async Task<ImportResultDto> ImportNotesAsync(IFormFile file)
    {
        ValidateFile(file);
        using var memoryStream = new System.IO.MemoryStream();
        await file.CopyToAsync(memoryStream);
        var fileBytes = memoryStream.ToArray();
        return await _importAppService.ImportNotesAsync(fileBytes);
    }

    #endregion

    #region TestResultValue Import

    /// <summary>
    /// Get template for importing TestResultValue
    /// Template columns: Tên kết quả, Mô tả, Nền mẫu, Chỉ tiêu
    /// </summary>
    [HttpGet("test-result-values/template")]
    [Authorize(LabSpecimenManagementPermissions.MasterData.Default)]
    public virtual async Task<IActionResult> GetTestResultValueTemplateAsync()
    {
        var bytes = await _importAppService.GetTestResultValueTemplateAsync();
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Ket_Qua.xlsx");
    }

    /// <summary>
    /// Preview TestResultValue import - validates data without saving
    /// Upsert: match by ResultName (normalized, case-insensitive)
    /// </summary>
    [HttpPost("test-result-values/preview")]
    [Authorize(LabSpecimenManagementPermissions.MasterData.Create)]
    [DisableValidation]
    public virtual async Task<TestResultValueImportPreviewDto> PreviewTestResultValuesAsync(IFormFile file)
    {
        ValidateFile(file);
        using var memoryStream = new System.IO.MemoryStream();
        await file.CopyToAsync(memoryStream);
        var fileBytes = memoryStream.ToArray();
        return await _importAppService.PreviewTestResultValuesAsync(fileBytes);
    }

    /// <summary>
    /// Import TestResultValues from Excel file
    /// Upsert logic: match by ResultName (normalized, case-insensitive)
    /// </summary>
    [HttpPost("test-result-values")]
    [Authorize(LabSpecimenManagementPermissions.MasterData.Create)]
    [DisableValidation]
    public virtual async Task<ImportResultDto> ImportTestResultValuesAsync(IFormFile file)
    {
        ValidateFile(file);
        using var memoryStream = new System.IO.MemoryStream();
        await file.CopyToAsync(memoryStream);
        var fileBytes = memoryStream.ToArray();
        return await _importAppService.ImportTestResultValuesAsync(fileBytes);
    }

    #endregion

    #region Helper Methods

    private void ValidateFile(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            throw new ValidationException("file", "Vui lòng chọn file Excel để import.");
        }

        var allowedExtensions = new[] { ".xlsx", ".xls" };
        var extension = System.IO.Path.GetExtension(file.FileName).ToLowerInvariant();

        if (!allowedExtensions.Contains(extension))
        {
            throw new ValidationException("file", "Chỉ hỗ trợ file Excel (.xlsx, .xls).");
        }

        // Max 10MB
        if (file.Length > 10 * 1024 * 1024)
        {
            throw new ValidationException("file", "File không được vượt quá 10MB.");
        }
    }

    #endregion
}
