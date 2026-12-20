using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;
using Volo.Abp.Validation;

namespace LabSpecimenManagement.Import;

/// <summary>
/// Service for importing data from Excel files
/// </summary>
public interface IImportAppService : IApplicationService
{
    #region Preview (Validation only)

    /// <summary>
    /// Preview TestRequest import - validates data without saving
    /// </summary>
    Task<ImportPreviewDto<TestRequestImportRow>> PreviewTestRequestsAsync(Stream fileStream);

    /// <summary>
    /// Preview Specimen import - validates data without saving
    /// </summary>
    Task<ImportPreviewDto<SpecimenImportRow>> PreviewSpecimensAsync(Stream fileStream);

    /// <summary>
    /// Preview Customer import - validates data without saving
    /// </summary>
    Task<ImportPreviewDto<CustomerImportRow>> PreviewCustomersAsync(Stream fileStream);

    /// <summary>
    /// Preview TestMethod import - validates data without saving
    /// </summary>
    Task<ImportPreviewDto<TestMethodImportRow>> PreviewTestMethodsAsync(Stream fileStream);

    #endregion

    #region Import (Save to database)

    /// <summary>
    /// Import TestRequests from Excel file
    /// </summary>
    Task<ImportResultDto> ImportTestRequestsAsync(Stream fileStream);

    /// <summary>
    /// Import Specimens from Excel file
    /// </summary>
    Task<ImportResultDto> ImportSpecimensAsync(Stream fileStream);

    /// <summary>
    /// Import Customers from Excel file
    /// </summary>
    Task<ImportResultDto> ImportCustomersAsync(Stream fileStream);

    /// <summary>
    /// Import TestMethods from Excel file
    /// </summary>
    Task<ImportResultDto> ImportTestMethodsAsync(Stream fileStream);

    #endregion

    #region Templates

    /// <summary>
    /// Get TestRequest import template
    /// </summary>
    byte[] GetTestRequestTemplate();

    /// <summary>
    /// Get Specimen import template
    /// </summary>
    byte[] GetSpecimenTemplate();

    /// <summary>
    /// Get Customer import template
    /// </summary>
    byte[] GetCustomerTemplate();

    /// <summary>
    /// Get TestMethod import template
    /// </summary>
    byte[] GetTestMethodTemplate();

    /// <summary>
    /// Get TestMethod with Indicators import template
    /// Template columns: Tên phương pháp, Mô tả, Đơn vị tính, Chỉ tiêu, Đơn giá
    /// </summary>
    Task<byte[]> GetTestMethodWithIndicatorsTemplateAsync();

    #endregion

    #region TestMethod with Indicators Import

    /// <summary>
    /// Preview TestMethod with Indicators import - validates data without saving
    /// Groups rows by TestMethodName, validates Indicators exist
    /// </summary>
    [DisableValidation]
    Task<TestMethodImportPreviewDto> PreviewTestMethodsWithIndicatorsAsync(byte[] fileBytes);

    /// <summary>
    /// Import TestMethods with Indicators from Excel file
    /// Upsert logic: match by TestMethodName (trim, case-insensitive)
    /// </summary>
    [DisableValidation]
    Task<ImportResultDto> ImportTestMethodsWithIndicatorsAsync(byte[] fileBytes);

    #endregion

    #region Standard with Indicators Import

    /// <summary>
    /// Get Standard with Indicators import template
    /// Template columns: Tên tiêu chuẩn, Chỉ tiêu, Phương pháp, Đơn vị, So sánh, Giới hạn,
    /// So sánh giới hạn dưới, Giới hạn dưới, So sánh giới hạn trên, Giới hạn trên
    /// </summary>
    Task<byte[]> GetStandardWithIndicatorsTemplateAsync();

    /// <summary>
    /// Preview Standard with Indicators import - validates data without saving
    /// Groups rows by StandardName, validates Indicators and TestMethods exist
    /// </summary>
    [DisableValidation]
    Task<StandardImportPreviewDto> PreviewStandardsWithIndicatorsAsync(byte[] fileBytes);

    /// <summary>
    /// Import Standards with Indicators from Excel file
    /// Upsert logic: match by StandardName (trim, case-insensitive)
    /// </summary>
    [DisableValidation]
    Task<ImportResultDto> ImportStandardsWithIndicatorsAsync(byte[] fileBytes);

    #endregion

    #region Organization Import (CS/DN)

    /// <summary>
    /// Get Organization import template
    /// Template columns: Tên cơ sở/doanh nghiệp, Địa chỉ, Tỉnh thành, Phường xã, Người liên hệ, Số điện thoại, Số điện thoại phụ, Mã số thuế
    /// </summary>
    Task<byte[]> GetOrganizationTestRequestTemplateAsync();

    /// <summary>
    /// Preview Organization import - validates data without saving
    /// Organization upsert: match by OrganizationName (trim, case-insensitive)
    /// </summary>
    [DisableValidation]
    Task<OrganizationTestRequestImportPreviewDto> PreviewOrganizationTestRequestsAsync(byte[] fileBytes);

    /// <summary>
    /// Import Organizations from Excel file
    /// Organization upsert logic: match by OrganizationName (trim, case-insensitive)
    /// </summary>
    [DisableValidation]
    Task<ImportResultDto> ImportOrganizationTestRequestsAsync(byte[] fileBytes, List<LocationCodeOverride>? codeOverrides = null);

    #endregion

    #region IndicatorGroup + Indicator Import

    /// <summary>
    /// Get IndicatorGroup + Indicator import template
    /// Template columns: Tên nhóm chỉ tiêu, Phòng thực hiện, Nền mẫu, Chỉ tiêu,
    /// Chỉ tiêu phụ, Tên phương pháp, Đơn vị tính, Đơn giá
    /// </summary>
    Task<byte[]> GetIndicatorGroupTemplateAsync();

    /// <summary>
    /// Preview IndicatorGroup + Indicator import - validates data without saving
    /// IndicatorGroup upsert: match by Name (trim, case-insensitive)
    /// Indicator upsert: match by (IndicatorGroup + IndicatorName) (trim, case-insensitive)
    /// </summary>
    [DisableValidation]
    Task<IndicatorGroupImportPreviewDto> PreviewIndicatorGroupsAsync(byte[] fileBytes);

    /// <summary>
    /// Import IndicatorGroup + Indicator from Excel file
    /// IndicatorGroup upsert: match by Name (trim, case-insensitive)
    /// Indicator upsert: match by (IndicatorGroup + IndicatorName) (trim, case-insensitive)
    /// </summary>
    [DisableValidation]
    Task<ImportResultDto> ImportIndicatorGroupsAsync(byte[] fileBytes);

    #endregion

    #region Admin Indicator Import (cột Action A/U/D — khớp theo ID)

    Task<byte[]> GetAdminIndicatorGroupTemplateAsync();

    [DisableValidation]
    Task<AdminIndicatorNamePreviewDto> PreviewAdminIndicatorGroupsAsync(byte[] fileBytes);

    [DisableValidation]
    Task<ImportResultDto> ImportAdminIndicatorGroupsAsync(byte[] fileBytes);

    #endregion

    #region Admin TestMethod Import (ID | Tên phương pháp | Action A/U/D — khớp theo ID)

    Task<byte[]> GetAdminTestMethodTemplateAsync();

    [DisableValidation]
    Task<AdminTestMethodPreviewDto> PreviewAdminTestMethodsAsync(byte[] fileBytes);

    [DisableValidation]
    Task<ImportResultDto> ImportAdminTestMethodsAsync(byte[] fileBytes);

    #endregion

    #region Specimen for TestRequest Import

    /// <summary>
    /// Preview Specimen for TestRequest import - validates data without saving
    /// Groups rows by SampleName, validates Indicators exist
    /// </summary>
    [DisableValidation]
    Task<SpecimenForTestRequestImportPreviewDto> PreviewSpecimensForTestRequestAsync(byte[] fileBytes);

    #endregion

    #region SampleTypeCategory Import

    /// <summary>
    /// Get SampleTypeCategory import template
    /// Template columns: Tên Danh mục loại, Mô tả
    /// </summary>
    Task<byte[]> GetSampleTypeCategoryTemplateAsync();

    /// <summary>
    /// Preview SampleTypeCategory import - validates data without saving
    /// Upsert: match by Name (normalized, case-insensitive)
    /// </summary>
    [DisableValidation]
    Task<SampleTypeCategoryImportPreviewDto> PreviewSampleTypeCategoriesAsync(byte[] fileBytes);

    /// <summary>
    /// Import SampleTypeCategories from Excel file
    /// Upsert logic: match by Name (normalized, case-insensitive)
    /// </summary>
    [DisableValidation]
    Task<ImportResultDto> ImportSampleTypeCategoriesAsync(byte[] fileBytes);

    #endregion

    #region SpecimenType Import

    /// <summary>
    /// Get template for importing SpecimenType
    /// Template trống, cột: Tên Danh mục nền mẫu, Nền mẫu
    /// </summary>
    Task<byte[]> GetSpecimenTypeTemplateAsync();

    /// <summary>
    /// Preview SpecimenType import - validates data without saving
    /// Chỉ thêm mới: tên nền mẫu trùng nền mẫu đã có / trùng trong file → lỗi
    /// Auto-generate unique Code for new SpecimenTypes
    /// </summary>
    [DisableValidation]
    Task<SpecimenTypeImportPreviewDto> PreviewSpecimenTypesAsync(byte[] fileBytes);

    /// <summary>
    /// Import SpecimenTypes from Excel file
    /// Chỉ thêm mới: có dòng lỗi thì không ghi gì
    /// Auto-generate unique Code for new SpecimenTypes
    /// </summary>
    [DisableValidation]
    Task<ImportResultDto> ImportSpecimenTypesAsync(byte[] fileBytes);

    #endregion

    #region SampleCondition Import

    /// <summary>
    /// Template import Tình trạng mẫu: 2 cột Tình trạng mẫu | Mô tả, đổ sẵn tình trạng mẫu đang có
    /// </summary>
    Task<byte[]> GetSampleConditionTemplateAsync();

    /// <summary>
    /// Xem trước import Tình trạng mẫu (không ghi). Chỉ thêm mới: trùng tình trạng đã có / trùng trong file → lỗi
    /// </summary>
    [DisableValidation]
    Task<SampleConditionImportPreviewDto> PreviewSampleConditionsAsync(byte[] fileBytes);

    /// <summary>
    /// Import Tình trạng mẫu từ Excel. Có dòng lỗi thì không ghi gì
    /// </summary>
    [DisableValidation]
    Task<ImportResultDto> ImportSampleConditionsAsync(byte[] fileBytes);

    #endregion

    #region MeasureUnit Import

    /// <summary>
    /// Template import Đơn vị tính: 1 cột Tên đơn vị tính, đổ sẵn ĐVT đang có của chi nhánh
    /// </summary>
    Task<byte[]> GetMeasureUnitTemplateAsync();

    /// <summary>
    /// Xem trước import Đơn vị tính (không ghi). Chỉ thêm mới: trùng ĐVT đã có / trùng trong file → lỗi
    /// </summary>
    [DisableValidation]
    Task<MeasureUnitImportPreviewDto> PreviewMeasureUnitsAsync(byte[] fileBytes);

    /// <summary>
    /// Import Đơn vị tính từ Excel (mã DVT-XXXX tự sinh). Có dòng lỗi thì không ghi gì
    /// </summary>
    [DisableValidation]
    Task<ImportResultDto> ImportMeasureUnitsAsync(byte[] fileBytes);

    #endregion

    #region Note Import

    /// <summary>
    /// Get Note import template
    /// Template columns: Ghi chú
    /// </summary>
    Task<byte[]> GetNoteTemplateAsync();

    /// <summary>
    /// Preview Note import - validates data without saving
    /// Upsert: match by Content (normalized, case-insensitive)
    /// </summary>
    [DisableValidation]
    Task<NoteImportPreviewDto> PreviewNotesAsync(byte[] fileBytes);

    /// <summary>
    /// Import Notes from Excel file
    /// Upsert logic: match by Content (normalized, case-insensitive)
    /// </summary>
    [DisableValidation]
    Task<ImportResultDto> ImportNotesAsync(byte[] fileBytes);

    #endregion

    #region TestResultValue Import

    /// <summary>
    /// Get TestResultValue import template
    /// Template columns: Tên kết quả, Mô tả, Nền mẫu, Chỉ tiêu
    /// </summary>
    Task<byte[]> GetTestResultValueTemplateAsync();

    /// <summary>
    /// Preview TestResultValue import - validates data without saving
    /// Upsert: match by ResultName (normalized, case-insensitive)
    /// If SpecimenType and Indicator provided, they must exist and Indicator must belong to SpecimenType
    /// </summary>
    [DisableValidation]
    Task<TestResultValueImportPreviewDto> PreviewTestResultValuesAsync(byte[] fileBytes);

    /// <summary>
    /// Import TestResultValues from Excel file
    /// Upsert logic: match by ResultName (normalized, case-insensitive)
    /// Creates/updates TestResultValue and links to Indicators via TestResultValueIndicator
    /// </summary>
    [DisableValidation]
    Task<ImportResultDto> ImportTestResultValuesAsync(byte[] fileBytes);

    #endregion

}
