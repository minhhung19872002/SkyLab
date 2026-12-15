using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ClosedXML.Excel;
using System.Text;
using System.Text.Json;
using LabSpecimenManagement.Common;
using LabSpecimenManagement.Helpers;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.Specimens;
using LabSpecimenManagement.TestRequests;
using Microsoft.AspNetCore.Hosting;
using MiniExcelLibs;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;

namespace LabSpecimenManagement.Import;

[RemoteService(IsEnabled = false)]
public partial class ImportAppService : ApplicationService, IImportAppService
{
    private readonly IRepository<TestRequest, Guid> _testRequestRepository;
    private readonly IRepository<Specimen, Guid> _specimenRepository;
    private readonly IRepository<Customer, Guid> _customerRepository;
    private readonly IRepository<TestMethod, Guid> _testMethodRepository;
    private readonly IRepository<TestMethodIndicator, Guid> _testMethodIndicatorRepository;
    private readonly IRepository<Indicator, Guid> _indicatorRepository;
    private readonly IRepository<Department, Guid> _departmentRepository;
    private readonly IRepository<Standard, Guid> _standardRepository;
    private readonly IRepository<StandardIndicator, Guid> _standardIndicatorRepository;
    private readonly IRepository<TestRequestSample, Guid> _testRequestSampleRepository;
    private readonly IRepository<TestRequestSampleIndicator, Guid> _testRequestSampleIndicatorRepository;
    private readonly IRepository<Organization, Guid> _organizationRepository;
    private readonly IRepository<IndicatorGroup, Guid> _indicatorGroupRepository;
    private readonly IRepository<SampleTypeCategory, Guid> _sampleTypeCategoryRepository;
    private readonly IRepository<SpecimenType, Guid> _specimenTypeRepository;
    private readonly IRepository<SpecimenTypeIndicator, Guid> _specimenTypeIndicatorRepository;
    private readonly IRepository<Laboratory, Guid> _laboratoryRepository;
    private readonly IRepository<Note, Guid> _noteRepository;
    private readonly IRepository<TestResultValue, Guid> _testResultValueRepository;
    private readonly IRepository<TestResultValueIndicator, Guid> _testResultValueIndicatorRepository;
    private readonly IGuidGenerator _guidGenerator;
    private readonly ICodeGeneratorService _codeGenerator;
    private readonly IWebHostEnvironment _webHostEnvironment;
    private readonly IDataFilter _dataFilter;

    public ImportAppService(
        IRepository<TestRequest, Guid> testRequestRepository,
        IRepository<Specimen, Guid> specimenRepository,
        IRepository<Customer, Guid> customerRepository,
        IRepository<TestMethod, Guid> testMethodRepository,
        IRepository<TestMethodIndicator, Guid> testMethodIndicatorRepository,
        IRepository<Indicator, Guid> indicatorRepository,
        IRepository<Department, Guid> departmentRepository,
        IRepository<Standard, Guid> standardRepository,
        IRepository<StandardIndicator, Guid> standardIndicatorRepository,
        IRepository<TestRequestSample, Guid> testRequestSampleRepository,
        IRepository<TestRequestSampleIndicator, Guid> testRequestSampleIndicatorRepository,
        IRepository<Organization, Guid> organizationRepository,
        IRepository<IndicatorGroup, Guid> indicatorGroupRepository,
        IRepository<SampleTypeCategory, Guid> sampleTypeCategoryRepository,
        IRepository<SpecimenType, Guid> specimenTypeRepository,
        IRepository<SpecimenTypeIndicator, Guid> specimenTypeIndicatorRepository,
        IRepository<Laboratory, Guid> laboratoryRepository,
        IRepository<Note, Guid> noteRepository,
        IRepository<TestResultValue, Guid> testResultValueRepository,
        IRepository<TestResultValueIndicator, Guid> testResultValueIndicatorRepository,
        IGuidGenerator guidGenerator,
        ICodeGeneratorService codeGenerator,
        IWebHostEnvironment webHostEnvironment,
        IDataFilter dataFilter)
    {
        _testRequestRepository = testRequestRepository;
        _specimenRepository = specimenRepository;
        _customerRepository = customerRepository;
        _testMethodRepository = testMethodRepository;
        _testMethodIndicatorRepository = testMethodIndicatorRepository;
        _indicatorRepository = indicatorRepository;
        _departmentRepository = departmentRepository;
        _standardRepository = standardRepository;
        _standardIndicatorRepository = standardIndicatorRepository;
        _testRequestSampleRepository = testRequestSampleRepository;
        _testRequestSampleIndicatorRepository = testRequestSampleIndicatorRepository;
        _organizationRepository = organizationRepository;
        _indicatorGroupRepository = indicatorGroupRepository;
        _sampleTypeCategoryRepository = sampleTypeCategoryRepository;
        _specimenTypeRepository = specimenTypeRepository;
        _specimenTypeIndicatorRepository = specimenTypeIndicatorRepository;
        _laboratoryRepository = laboratoryRepository;
        _noteRepository = noteRepository;
        _testResultValueRepository = testResultValueRepository;
        _testResultValueIndicatorRepository = testResultValueIndicatorRepository;
        _guidGenerator = guidGenerator;
        _codeGenerator = codeGenerator;
        _webHostEnvironment = webHostEnvironment;
        _dataFilter = dataFilter;
    }

    #region Preview Methods

    public async Task<ImportPreviewDto<TestRequestImportRow>> PreviewTestRequestsAsync(Stream fileStream)
    {
        var rows = ReadExcelRows<TestRequestImportRow>(fileStream);
        var validationResult = await ValidateTestRequestRowsAsync(rows);

        return new ImportPreviewDto<TestRequestImportRow>
        {
            ValidationResult = validationResult,
            ValidData = rows.Where((_, i) => !validationResult.Errors.Any(e => e.RowNumber == i + 2)).ToList()
        };
    }

    public async Task<ImportPreviewDto<SpecimenImportRow>> PreviewSpecimensAsync(Stream fileStream)
    {
        var rows = ReadExcelRows<SpecimenImportRow>(fileStream);
        var validationResult = await ValidateSpecimenRowsAsync(rows);

        return new ImportPreviewDto<SpecimenImportRow>
        {
            ValidationResult = validationResult,
            ValidData = rows.Where((_, i) => !validationResult.Errors.Any(e => e.RowNumber == i + 2)).ToList()
        };
    }

    public Task<ImportPreviewDto<CustomerImportRow>> PreviewCustomersAsync(Stream fileStream)
    {
        var rows = ReadExcelRows<CustomerImportRow>(fileStream);
        var validationResult = ValidateRows(rows);

        return Task.FromResult(new ImportPreviewDto<CustomerImportRow>
        {
            ValidationResult = validationResult,
            ValidData = rows.Where((_, i) => !validationResult.Errors.Any(e => e.RowNumber == i + 2)).ToList()
        });
    }

    public async Task<ImportPreviewDto<TestMethodImportRow>> PreviewTestMethodsAsync(Stream fileStream)
    {
        var rows = ReadExcelRows<TestMethodImportRow>(fileStream);
        var validationResult = await ValidateTestMethodRowsAsync(rows);

        return new ImportPreviewDto<TestMethodImportRow>
        {
            ValidationResult = validationResult,
            ValidData = rows.Where((_, i) => !validationResult.Errors.Any(e => e.RowNumber == i + 2)).ToList()
        };
    }

    #endregion

    #region Import Methods

    public async Task<ImportResultDto> ImportTestRequestsAsync(Stream fileStream)
    {
        var rows = ReadExcelRows<TestRequestImportRow>(fileStream);
        var validationResult = await ValidateTestRequestRowsAsync(rows);

        if (!validationResult.IsValid)
        {
            return new ImportResultDto
            {
                Success = false,
                TotalRows = validationResult.TotalRows,
                ImportedRows = 0,
                FailedRows = validationResult.InvalidRows,
                Errors = validationResult.Errors,
                Message = "Dữ liệu không hợp lệ. Vui lòng kiểm tra và sửa lỗi."
            };
        }

        var importedCount = 0;
        var errors = new List<ImportRowError>();

        for (var i = 0; i < rows.Count; i++)
        {
            try
            {
                var row = rows[i];
                var requestNumber = await GenerateRequestNumberAsync();

                var entity = new TestRequest(
                    _guidGenerator.Create(),
                    requestNumber,
                    DateTime.Now,
                    row.CustomerName
                );

                entity.Phone = row.CustomerPhone;
                entity.Address = row.CustomerAddress;
                entity.Notes = row.Notes;
                entity.Subcontractor = row.Subcontractor;

                if (row.TatDays.HasValue)
                {
                    entity.ExpectedCompletionDate = DateTime.Now.AddDays(row.TatDays.Value);
                }

                await _testRequestRepository.InsertAsync(entity);
                importedCount++;
            }
            catch (Exception ex)
            {
                errors.Add(new ImportRowError
                {
                    RowNumber = i + 2,
                    ColumnName = "General",
                    ErrorMessage = $"Lỗi khi import: {ex.Message}"
                });
            }
        }

        return new ImportResultDto
        {
            Success = errors.Count == 0,
            TotalRows = rows.Count,
            ImportedRows = importedCount,
            FailedRows = errors.Count,
            Errors = errors,
            Message = errors.Count == 0
                ? $"Import thành công {importedCount} yêu cầu thử nghiệm."
                : $"Import thành công {importedCount}/{rows.Count} yêu cầu. Có {errors.Count} lỗi."
        };
    }

    public async Task<ImportResultDto> ImportSpecimensAsync(Stream fileStream)
    {
        var rows = ReadExcelRows<SpecimenImportRow>(fileStream);
        var validationResult = await ValidateSpecimenRowsAsync(rows);

        if (!validationResult.IsValid)
        {
            return new ImportResultDto
            {
                Success = false,
                TotalRows = validationResult.TotalRows,
                ImportedRows = 0,
                FailedRows = validationResult.InvalidRows,
                Errors = validationResult.Errors,
                Message = "Dữ liệu không hợp lệ. Vui lòng kiểm tra và sửa lỗi."
            };
        }

        var importedCount = 0;
        var errors = new List<ImportRowError>();

        // Cache test requests
        var testRequests = await _testRequestRepository.GetListAsync();
        var testRequestDict = testRequests.ToDictionary(x => x.RequestNumber, x => x.Id);

        for (var i = 0; i < rows.Count; i++)
        {
            try
            {
                var row = rows[i];

                if (!testRequestDict.TryGetValue(row.TestRequestNumber, out var testRequestId))
                {
                    errors.Add(new ImportRowError
                    {
                        RowNumber = i + 2,
                        ColumnName = "TestRequestNumber",
                        ErrorMessage = $"Không tìm thấy yêu cầu '{row.TestRequestNumber}'",
                        Value = row.TestRequestNumber
                    });
                    continue;
                }

                var specimenCode = await GenerateSpecimenCodeAsync();

                var entity = new Specimen(
                    _guidGenerator.Create(),
                    testRequestId,
                    specimenCode,
                    row.Name,
                    row.Type,
                    row.ReceivedDate ?? DateTime.Now
                );

                entity.StorageLocation = row.StorageLocation;
                entity.Quantity = row.Quantity;
                entity.Unit = row.Unit;
                entity.Deviation = row.Deviation;
                entity.Notes = row.Notes;

                await _specimenRepository.InsertAsync(entity);
                importedCount++;
            }
            catch (Exception ex)
            {
                errors.Add(new ImportRowError
                {
                    RowNumber = i + 2,
                    ColumnName = "General",
                    ErrorMessage = $"Lỗi khi import: {ex.Message}"
                });
            }
        }

        return new ImportResultDto
        {
            Success = errors.Count == 0,
            TotalRows = rows.Count,
            ImportedRows = importedCount,
            FailedRows = errors.Count,
            Errors = errors,
            Message = errors.Count == 0
                ? $"Import thành công {importedCount} mẫu."
                : $"Import thành công {importedCount}/{rows.Count} mẫu. Có {errors.Count} lỗi."
        };
    }

    public async Task<ImportResultDto> ImportCustomersAsync(Stream fileStream)
    {
        var rows = ReadExcelRows<CustomerImportRow>(fileStream);
        var validationResult = ValidateRows(rows);

        if (!validationResult.IsValid)
        {
            return new ImportResultDto
            {
                Success = false,
                TotalRows = validationResult.TotalRows,
                ImportedRows = 0,
                FailedRows = validationResult.InvalidRows,
                Errors = validationResult.Errors,
                Message = "Dữ liệu không hợp lệ. Vui lòng kiểm tra và sửa lỗi."
            };
        }

        var importedCount = 0;
        var skippedCount = 0;
        var errors = new List<ImportRowError>();

        // Check for existing customers by name
        var existingCustomers = await _customerRepository.GetListAsync();
        var existingNames = existingCustomers.Select(x => x.Name.ToLower()).ToHashSet();

        for (var i = 0; i < rows.Count; i++)
        {
            try
            {
                var row = rows[i];

                // Skip if customer already exists
                if (existingNames.Contains(row.Name.ToLower()))
                {
                    skippedCount++;
                    continue;
                }

                var code = await GenerateCustomerCodeAsync();

                var entity = new Customer(_guidGenerator.Create(), code, row.Name);
                entity.Email = row.Email;
                entity.Phone = row.Phone;
                entity.Address = row.Address;
                entity.TaxCode = row.TaxCode;
                entity.ContactPerson = row.ContactPerson;
                entity.ContactPhone = row.ContactPhone;

                await _customerRepository.InsertAsync(entity);
                existingNames.Add(row.Name.ToLower());
                importedCount++;
            }
            catch (Exception ex)
            {
                errors.Add(new ImportRowError
                {
                    RowNumber = i + 2,
                    ColumnName = "General",
                    ErrorMessage = $"Lỗi khi import: {ex.Message}"
                });
            }
        }

        return new ImportResultDto
        {
            Success = errors.Count == 0,
            TotalRows = rows.Count,
            ImportedRows = importedCount,
            SkippedRows = skippedCount,
            FailedRows = errors.Count,
            Errors = errors,
            Message = errors.Count == 0
                ? $"Import thành công {importedCount} khách hàng. Bỏ qua {skippedCount} khách hàng đã tồn tại."
                : $"Import thành công {importedCount}/{rows.Count} khách hàng. Có {errors.Count} lỗi."
        };
    }

    public async Task<ImportResultDto> ImportTestMethodsAsync(Stream fileStream)
    {
        var rows = ReadExcelRows<TestMethodImportRow>(fileStream);
        var validationResult = await ValidateTestMethodRowsAsync(rows);

        if (!validationResult.IsValid)
        {
            return new ImportResultDto
            {
                Success = false,
                TotalRows = validationResult.TotalRows,
                ImportedRows = 0,
                FailedRows = validationResult.InvalidRows,
                Errors = validationResult.Errors,
                Message = "Dữ liệu không hợp lệ. Vui lòng kiểm tra và sửa lỗi."
            };
        }

        var importedCount = 0;
        var skippedCount = 0;
        var errors = new List<ImportRowError>();

        // Cache existing methods
        var existingMethods = await _testMethodRepository.GetListAsync();
        var existingCodes = existingMethods.Select(x => x.Code.ToLower()).ToHashSet();

        for (var i = 0; i < rows.Count; i++)
        {
            try
            {
                var row = rows[i];

                // Skip if method code already exists
                if (existingCodes.Contains(row.Code.ToLower()))
                {
                    skippedCount++;
                    continue;
                }

                var entity = new TestMethod(_guidGenerator.Create(), row.Code, row.Name, row.Unit ?? "");

                await _testMethodRepository.InsertAsync(entity);
                existingCodes.Add(row.Code.ToLower());
                importedCount++;
            }
            catch (Exception ex)
            {
                errors.Add(new ImportRowError
                {
                    RowNumber = i + 2,
                    ColumnName = "General",
                    ErrorMessage = $"Lỗi khi import: {ex.Message}"
                });
            }
        }

        return new ImportResultDto
        {
            Success = errors.Count == 0,
            TotalRows = rows.Count,
            ImportedRows = importedCount,
            SkippedRows = skippedCount,
            FailedRows = errors.Count,
            Errors = errors,
            Message = errors.Count == 0
                ? $"Import thành công {importedCount} phương pháp. Bỏ qua {skippedCount} phương pháp đã tồn tại."
                : $"Import thành công {importedCount}/{rows.Count} phương pháp. Có {errors.Count} lỗi."
        };
    }

    #endregion

    #region Helper Methods

    private List<T> ReadExcelRows<T>(Stream fileStream) where T : class, new()
    {
        return fileStream.Query<T>().ToList();
    }

    private ImportValidationResult ValidateRows<T>(List<T> rows) where T : class
    {
        var result = new ImportValidationResult
        {
            TotalRows = rows.Count
        };

        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var rowNumber = i + 2; // Excel row (1-based, header = row 1)

            var validationContext = new ValidationContext(row);
            var validationResults = new List<ValidationResult>();

            if (!Validator.TryValidateObject(row, validationContext, validationResults, true))
            {
                foreach (var validationResult in validationResults)
                {
                    result.Errors.Add(new ImportRowError
                    {
                        RowNumber = rowNumber,
                        ColumnName = validationResult.MemberNames.FirstOrDefault() ?? "Unknown",
                        ErrorMessage = validationResult.ErrorMessage ?? "Lỗi không xác định"
                    });
                }
            }
        }

        result.ValidRows = rows.Count - result.Errors.Select(e => e.RowNumber).Distinct().Count();
        return result;
    }

    private async Task<ImportValidationResult> ValidateTestRequestRowsAsync(List<TestRequestImportRow> rows)
    {
        var result = ValidateRows(rows);

        // Additional business validation
        var duplicateNames = rows
            .GroupBy(x => x.CustomerName?.ToLower())
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();

        if (duplicateNames.Any())
        {
            for (var i = 0; i < rows.Count; i++)
            {
                if (duplicateNames.Contains(rows[i].CustomerName?.ToLower()))
                {
                    // This is just a warning - we allow duplicate customer names
                }
            }
        }

        return await Task.FromResult(result);
    }

    private async Task<ImportValidationResult> ValidateSpecimenRowsAsync(List<SpecimenImportRow> rows)
    {
        var result = ValidateRows(rows);

        // Validate TestRequestNumber exists
        var testRequests = await _testRequestRepository.GetListAsync();
        var validRequestNumbers = testRequests.Select(x => x.RequestNumber).ToHashSet();

        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            if (!string.IsNullOrWhiteSpace(row.TestRequestNumber) &&
                !validRequestNumbers.Contains(row.TestRequestNumber))
            {
                result.Errors.Add(new ImportRowError
                {
                    RowNumber = i + 2,
                    ColumnName = "TestRequestNumber",
                    ErrorMessage = $"Mã yêu cầu '{row.TestRequestNumber}' không tồn tại trong hệ thống",
                    Value = row.TestRequestNumber
                });
            }
        }

        result.ValidRows = rows.Count - result.Errors.Select(e => e.RowNumber).Distinct().Count();
        return result;
    }

    private Task<ImportValidationResult> ValidateTestMethodRowsAsync(List<TestMethodImportRow> rows)
    {
        var result = ValidateRows(rows);

        // Check for duplicate codes in the file
        var duplicateCodes = rows
            .GroupBy(x => x.Code?.ToLower())
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();

        for (var i = 0; i < rows.Count; i++)
        {
            if (duplicateCodes.Contains(rows[i].Code?.ToLower()))
            {
                result.Errors.Add(new ImportRowError
                {
                    RowNumber = i + 2,
                    ColumnName = "Code",
                    ErrorMessage = $"Mã phương pháp '{rows[i].Code}' bị trùng trong file",
                    Value = rows[i].Code
                });
            }
        }

        result.ValidRows = rows.Count - result.Errors.Select(e => e.RowNumber).Distinct().Count();
        return Task.FromResult(result);
    }

    private async Task<string> GenerateRequestNumberAsync()
    {
        // Disable soft delete filter to include deleted records (avoid duplicate codes)
        using (_dataFilter.Disable<ISoftDelete>())
        {
            var prefix = _codeGenerator.GetTodayPrefix("REQ");
            var count = await _testRequestRepository.CountAsync(x => x.RequestNumber.StartsWith(prefix));
            return _codeGenerator.GenerateCodeWithDate("REQ", count);
        }
    }

    private async Task<string> GenerateSpecimenCodeAsync()
    {
        // Disable soft delete filter to include deleted records (avoid duplicate codes)
        using (_dataFilter.Disable<ISoftDelete>())
        {
            var prefix = _codeGenerator.GetTodayPrefix("SPE");
            var count = await _specimenRepository.CountAsync(x => x.Code.StartsWith(prefix));
            return _codeGenerator.GenerateCodeWithDate("SPE", count);
        }
    }

    private async Task<string> GenerateCustomerCodeAsync()
    {
        // Disable soft delete filter to include deleted records (avoid duplicate codes)
        using (_dataFilter.Disable<ISoftDelete>())
        {
            var count = await _customerRepository.CountAsync();
            return _codeGenerator.GenerateCode("CUST", count);
        }
    }

    #endregion

    #region Template Methods

    public byte[] GetTestRequestTemplate()
    {
        var templateData = new List<Dictionary<string, object>>
        {
            new()
            {
                { "CustomerName", "Công ty ABC" },
                { "CustomerEmail", "abc@example.com" },
                { "CustomerPhone", "0901234567" },
                { "CustomerAddress", "123 Đường XYZ, TP.HCM" },
                { "TatDays", 7 },
                { "Subcontractor", "" },
                { "Notes", "Ghi chú mẫu" }
            }
        };

        using var stream = new MemoryStream();
        stream.SaveAs(templateData);
        return stream.ToArray();
    }

    public byte[] GetSpecimenTemplate()
    {
        var templateData = new List<Dictionary<string, object>>
        {
            new()
            {
                { "TestRequestNumber", "REQ-20241201-0001" },
                { "Name", "Mẫu nước thải" },
                { "Type", "Nước thải công nghiệp" },
                { "ReceivedDate", DateTime.Now.ToString("yyyy-MM-dd") },
                { "StorageLocation", "Kho A - Tầng 1" },
                { "Quantity", 1.5 },
                { "Unit", "lít" },
                { "Deviation", "" },
                { "Notes", "Ghi chú mẫu" }
            }
        };

        using var stream = new MemoryStream();
        stream.SaveAs(templateData);
        return stream.ToArray();
    }

    public byte[] GetCustomerTemplate()
    {
        var templateData = new List<Dictionary<string, object>>
        {
            new()
            {
                { "Name", "Công ty TNHH ABC" },
                { "Email", "contact@abc.com" },
                { "Phone", "0281234567" },
                { "Address", "456 Đường DEF, Quận 1, TP.HCM" },
                { "TaxCode", "0123456789" },
                { "ContactPerson", "Nguyễn Văn A" },
                { "ContactPhone", "0901234567" }
            }
        };

        using var stream = new MemoryStream();
        stream.SaveAs(templateData);
        return stream.ToArray();
    }

    public byte[] GetTestMethodTemplate()
    {
        var templateData = new List<Dictionary<string, object>>
        {
            new()
            {
                { "Code", "PM-001" },
                { "Name", "Phương pháp đo pH" },
                { "Standard", "TCVN 6492:2011" },
                { "DepartmentCode", "DEPT-001" }
            }
        };

        using var stream = new MemoryStream();
        stream.SaveAs(templateData);
        return stream.ToArray();
    }

    // Template BA 02/12 (Template_PhuongPhapThu.xlsx): file trống, sheet "Data", 1 cột "Tên phương pháp".
    // Import chỉ thêm mới; sửa/xóa phương pháp đã có dùng template Admin (ID | Tên phương pháp | Action).
    public Task<byte[]> GetTestMethodWithIndicatorsTemplateAsync()
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Data");
        worksheet.Cell(1, 1).Value = "Tên phương pháp";
        worksheet.Cell(1, 1).Style.Font.Bold = true;
        worksheet.Column(1).Width = 78;
        worksheet.SheetView.FreezeRows(1);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return Task.FromResult(stream.ToArray());
    }

    #endregion

    #region TestMethod with Indicators Import

    public async Task<TestMethodImportPreviewDto> PreviewTestMethodsWithIndicatorsAsync(byte[] fileBytes)
    {
        using var memoryStream = new MemoryStream(fileBytes);
        return await PreviewTestMethodsWithIndicatorsInternalAsync(memoryStream);
    }

    private async Task<TestMethodImportPreviewDto> PreviewTestMethodsWithIndicatorsInternalAsync(MemoryStream memoryStream)
    {
        var rows = ReadExcelRowsWithVietnameseHeaders(memoryStream);

        // Store row errors for error file generation
        var rowErrors = new Dictionary<int, List<string>>();

        // Mọi phương pháp chưa xóa (kể cả đang ngừng) → tên trùng là lỗi, không cập nhật
        var testMethods = await _testMethodRepository.GetListAsync();
        var existingByKey = testMethods
            .GroupBy(x => AdminKey(x.Name))
            .ToDictionary(g => g.Key, g => g.First());

        var result = new TestMethodImportPreviewDto();
        var validationResult = new ImportValidationResult { TotalRows = rows.Count };
        var firstRowByKey = new Dictionary<string, int>();

        void AddError(TestMethodImportPreviewGroup group, string error)
        {
            group.Errors.Add(error);
            group.IsValid = false;
            validationResult.Errors.Add(new ImportRowError
            {
                RowNumber = group.RowNumber,
                ColumnName = "Tên phương pháp",
                ErrorMessage = error,
                Value = group.TestMethodName
            });
            AddRowError(rowErrors, group.RowNumber, error);
        }

        // Each row = one TestMethod (no grouping needed)
        foreach (var row in rows)
        {
            var testMethodKey = AdminKey(row.TestMethodName);
            var previewGroup = new TestMethodImportPreviewGroup
            {
                RowNumber = row.RowNumber,
                TestMethodName = StringHelper.NormalizeAndTrim(row.TestMethodName),
                FormattedName = row.FormattedName,
                Description = row.Description?.Trim(),
                IsNew = true
            };
            result.Groups.Add(previewGroup);

            if (string.IsNullOrWhiteSpace(testMethodKey))
            {
                AddError(previewGroup, "Tên phương pháp không được để trống");
                continue;
            }

            if (previewGroup.TestMethodName.Length > MasterDataNameMaxLength)
                AddError(previewGroup, $"Tên phương pháp tối đa {MasterDataNameMaxLength} ký tự (hiện {previewGroup.TestMethodName.Length})");

            if (firstRowByKey.TryGetValue(testMethodKey, out var firstRow))
                AddError(previewGroup, $"Trùng tên với dòng {firstRow} trong file");
            else
                firstRowByKey[testMethodKey] = row.RowNumber;

            if (existingByKey.TryGetValue(testMethodKey, out var existing))
            {
                previewGroup.ExistingId = existing.Id;
                AddError(previewGroup, existing.IsActive
                    ? $"Tên phương pháp đã tồn tại ({existing.Code})"
                    : $"Tên phương pháp đã tồn tại ({existing.Code}, đang ngừng sử dụng)");
            }
        }

        result.ValidationResult = validationResult;
        result.ValidationResult.ValidRows = rows.Count - validationResult.Errors.Select(e => e.RowNumber).Distinct().Count();
        result.TotalTestMethods = result.Groups.Count;
        result.NewTestMethods = result.Groups.Count(g => g.IsValid);
        result.UpdateTestMethods = 0;

        // Generate error file if there are errors
        if (!validationResult.IsValid && rowErrors.Count > 0)
        {
            var errorFileBytes = GenerateErrorFile(rows, rowErrors, validationResult.Errors);
            result.ErrorFileBase64 = Convert.ToBase64String(errorFileBytes);
            result.ErrorFileName = $"Loi_Import_PhuongPhap_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
        }

        return result;
    }

    public async Task<ImportResultDto> ImportTestMethodsWithIndicatorsAsync(byte[] fileBytes)
    {
        using var memoryStream = new MemoryStream(fileBytes);
        var preview = await PreviewTestMethodsWithIndicatorsInternalAsync(memoryStream);

        if (!preview.ValidationResult.IsValid)
        {
            return new ImportResultDto
            {
                Success = false,
                TotalRows = preview.ValidationResult.TotalRows,
                Errors = preview.ValidationResult.Errors,
                Message = "Dữ liệu không hợp lệ. Vui lòng kiểm tra và sửa lỗi."
            };
        }

        if (preview.Groups.Count == 0)
        {
            return new ImportResultDto
            {
                Success = false,
                TotalRows = 0,
                Message = "File không có dòng dữ liệu nào."
            };
        }

        // Không bắt exception: lỗi giữa chừng → UoW rollback, không lưu nửa vời
        var codeOffset = 0;
        foreach (var group in preview.Groups)
        {
            var code = await GenerateTestMethodCodeAsync(codeOffset);
            codeOffset++;
            var testMethod = new TestMethod(
                _guidGenerator.Create(),
                code,
                group.TestMethodName,
                null // Unit is now nullable
            )
            {
                FormattedName = group.FormattedName,
                ExtraProperties = { ["Description"] = group.Description ?? "" }
            };
            await _testMethodRepository.InsertAsync(testMethod);
        }

        return new ImportResultDto
        {
            Success = true,
            TotalRows = preview.ValidationResult.TotalRows,
            ImportedRows = preview.Groups.Count,
            Message = $"Import thành công: {preview.Groups.Count} phương pháp mới."
        };
    }

    private List<TestMethodWithIndicatorImportRow> ReadExcelRowsWithVietnameseHeaders(Stream fileStream)
    {
        using var workbook = OpenUploadedWorkbook(fileStream);
        var worksheet = workbook.Worksheet(1);
        var result = new List<TestMethodWithIndicatorImportRow>();

        // Find header row and column indices
        var headerRow = worksheet.Row(1);
        var columnMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var cell in headerRow.CellsUsed())
        {
            var headerName = AdminKey(cell.GetString());
            if (!string.IsNullOrEmpty(headerName))
            {
                columnMap[headerName] = cell.Address.ColumnNumber;
            }
        }

        // Find column indices for each field
        int testMethodCol = FindColumnIndex(columnMap, "tên phương pháp", "tenpp", "ten phuong phap", "tên pp", "ten pp");
        int descriptionCol = FindColumnIndex(columnMap, "mô tả", "mo ta", "mota", "description");

        if (testMethodCol <= 0)
            throw new UserFriendlyException("File không đúng template: thiếu cột 'Tên phương pháp'. Vui lòng tải lại template.");

        // Read data rows (starting from row 2)
        var lastRowUsed = worksheet.LastRowUsed()?.RowNumber() ?? 1;
        for (int rowNum = 2; rowNum <= lastRowUsed; rowNum++)
        {
            var row = worksheet.Row(rowNum);

            // Skip empty rows
            if (!row.CellsUsed().Any())
                continue;

            var importRow = new TestMethodWithIndicatorImportRow
            {
                RowNumber = rowNum,
                TestMethodName = testMethodCol > 0 ? row.Cell(testMethodCol).GetString()?.Trim() ?? "" : "",
                FormattedName = testMethodCol > 0 ? GetCellRichTextAsHtml(row.Cell(testMethodCol)) : null,
                Description = descriptionCol > 0 ? row.Cell(descriptionCol).GetString()?.Trim() : null,
            };

            result.Add(importRow);
        }

        return result;
    }

    private int FindColumnIndex(Dictionary<string, int> columnMap, params string[] possibleNames)
    {
        foreach (var name in possibleNames)
        {
            if (columnMap.TryGetValue(name.ToLowerInvariant(), out var index))
            {
                return index;
            }
        }
        return 0;
    }

    private decimal GetCellDecimalValue(IXLCell cell)
    {
        if (cell.IsEmpty()) return 0;

        if (cell.DataType == XLDataType.Number)
        {
            return (decimal)cell.GetDouble();
        }

        var strValue = cell.GetString()?.Trim() ?? "";
        if (decimal.TryParse(strValue, out var result))
        {
            return result;
        }
        return 0;
    }

    /// <summary>
    /// Convert Excel cell rich text to HTML (bold, italic, underline, subscript, superscript)
    /// </summary>
    private string? GetCellRichTextAsHtml(IXLCell cell)
    {
        if (cell.IsEmpty()) return null;

        // Check if cell has rich text
        if (!cell.HasRichText)
        {
            // Plain text cell - check cell-level formatting
            var font = cell.Style.Font;
            var text = cell.GetString()?.Trim() ?? "";

            if (string.IsNullOrEmpty(text)) return null;

            var hasFormatting = font.Bold || font.Italic || font.Underline != XLFontUnderlineValues.None ||
                               font.VerticalAlignment == XLFontVerticalTextAlignmentValues.Subscript ||
                               font.VerticalAlignment == XLFontVerticalTextAlignmentValues.Superscript;

            if (!hasFormatting) return text;

            return ApplyHtmlFormatting(text, font.Bold, font.Italic,
                font.Underline != XLFontUnderlineValues.None,
                font.VerticalAlignment == XLFontVerticalTextAlignmentValues.Subscript,
                font.VerticalAlignment == XLFontVerticalTextAlignmentValues.Superscript);
        }

        if (cell.GetRichText().Count <= 1)
        {
            // Single rich text run — formatting is on the RUN, not cell.Style.Font
            var singleRun = cell.GetRichText().FirstOrDefault();
            if (singleRun == null)
            {
                var text = cell.GetString()?.Trim() ?? "";
                return string.IsNullOrEmpty(text) ? null : text;
            }

            var runText = singleRun.Text?.Trim() ?? "";
            if (string.IsNullOrEmpty(runText)) return null;

            var runHasFormatting = singleRun.Bold || singleRun.Italic ||
                                  singleRun.Underline != XLFontUnderlineValues.None ||
                                  singleRun.VerticalAlignment == XLFontVerticalTextAlignmentValues.Subscript ||
                                  singleRun.VerticalAlignment == XLFontVerticalTextAlignmentValues.Superscript;

            if (!runHasFormatting) return runText;

            return ApplyHtmlFormatting(runText, singleRun.Bold, singleRun.Italic,
                singleRun.Underline != XLFontUnderlineValues.None,
                singleRun.VerticalAlignment == XLFontVerticalTextAlignmentValues.Subscript,
                singleRun.VerticalAlignment == XLFontVerticalTextAlignmentValues.Superscript);
        }

        // Multiple rich text runs
        var sb = new System.Text.StringBuilder();
        foreach (var richText in cell.GetRichText())
        {
            var text = richText.Text;
            if (string.IsNullOrEmpty(text)) continue;

            var formatted = ApplyHtmlFormatting(text,
                richText.Bold,
                richText.Italic,
                richText.Underline != XLFontUnderlineValues.None,
                richText.VerticalAlignment == XLFontVerticalTextAlignmentValues.Subscript,
                richText.VerticalAlignment == XLFontVerticalTextAlignmentValues.Superscript);

            sb.Append(formatted);
        }

        var result = sb.ToString().Trim();
        return string.IsNullOrEmpty(result) ? null : result;
    }

    private string ApplyHtmlFormatting(string text, bool bold, bool italic, bool underline, bool subscript, bool superscript)
    {
        // Escape HTML special characters
        text = System.Web.HttpUtility.HtmlEncode(text);

        if (subscript) text = $"<sub>{text}</sub>";
        if (superscript) text = $"<sup>{text}</sup>";
        if (underline) text = $"<u>{text}</u>";
        if (italic) text = $"<em>{text}</em>";
        if (bold) text = $"<strong>{text}</strong>";

        return text;
    }

    private string NormalizeHtmlTags(string html)
    {
        return html
            .Replace("<i>", "<em>").Replace("</i>", "</em>")
            .Replace("<b>", "<strong>").Replace("</b>", "</strong>");
    }

    private string NormalizeForComparison(string html)
    {
        return System.Web.HttpUtility.HtmlDecode(NormalizeHtmlTags(html))
            .Normalize(System.Text.NormalizationForm.FormC);
    }

    /// <summary>
    /// Write HTML-formatted text to Excel cell as rich text.
    /// Reverse of GetCellRichTextAsHtml: converts HTML tags (b, i, u, sub, sup) to Excel formatting.
    /// If html is null/empty or has no tags, writes plain text.
    /// </summary>
    private void WriteHtmlToCell(IXLCell cell, string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            cell.Value = "";
            return;
        }

        // Check if there are any HTML tags
        if (!html.Contains('<'))
        {
            cell.Value = System.Web.HttpUtility.HtmlDecode(html);
            return;
        }

        // Parse HTML into segments with formatting
        var richText = cell.CreateRichText();
        ParseHtmlToRichText(richText, html, false, false, false, false, false);
    }

    private void ParseHtmlToRichText(IXLRichText richText, string html,
        bool bold, bool italic, bool underline, bool subscript, bool superscript)
    {
        var pos = 0;
        while (pos < html.Length)
        {
            var tagStart = html.IndexOf('<', pos);
            if (tagStart < 0)
            {
                // Remaining plain text
                var remaining = System.Web.HttpUtility.HtmlDecode(html.Substring(pos));
                if (!string.IsNullOrEmpty(remaining))
                {
                    var run = richText.AddText(remaining);
                    ApplyRunFormatting(run, bold, italic, underline, subscript, superscript);
                }
                break;
            }

            // Text before tag
            if (tagStart > pos)
            {
                var text = System.Web.HttpUtility.HtmlDecode(html.Substring(pos, tagStart - pos));
                if (!string.IsNullOrEmpty(text))
                {
                    var run = richText.AddText(text);
                    ApplyRunFormatting(run, bold, italic, underline, subscript, superscript);
                }
            }

            var tagEnd = html.IndexOf('>', tagStart);
            if (tagEnd < 0) break;

            var tag = html.Substring(tagStart + 1, tagEnd - tagStart - 1).Trim().ToLower();
            pos = tagEnd + 1;

            // Find closing tag and recurse
            string? closingTag = null;
            bool newBold = bold, newItalic = italic, newUnderline = underline, newSub = subscript, newSup = superscript;

            switch (tag)
            {
                case "b": case "strong": closingTag = tag == "b" ? "</b>" : "</strong>"; newBold = true; break;
                case "i": case "em": closingTag = tag == "i" ? "</i>" : "</em>"; newItalic = true; break;
                case "u": closingTag = "</u>"; newUnderline = true; break;
                case "sub": closingTag = "</sub>"; newSub = true; break;
                case "sup": closingTag = "</sup>"; newSup = true; break;
                case "br": case "br/": case "br /":
                    richText.AddText("\n");
                    continue;
                default:
                    if (tag.StartsWith("/")) continue; // skip closing tags handled below
                    continue;
            }

            if (closingTag != null)
            {
                var closeIdx = html.IndexOf(closingTag, pos, StringComparison.OrdinalIgnoreCase);
                if (closeIdx >= 0)
                {
                    var innerHtml = html.Substring(pos, closeIdx - pos);
                    ParseHtmlToRichText(richText, innerHtml, newBold, newItalic, newUnderline, newSub, newSup);
                    pos = closeIdx + closingTag.Length;
                }
            }
        }
    }

    private void ApplyRunFormatting(IXLRichString run, bool bold, bool italic, bool underline, bool subscript, bool superscript)
    {
        if (bold) run.Bold = true;
        if (italic) run.Italic = true;
        if (underline) run.Underline = XLFontUnderlineValues.Single;
        if (subscript) run.VerticalAlignment = XLFontVerticalTextAlignmentValues.Subscript;
        if (superscript) run.VerticalAlignment = XLFontVerticalTextAlignmentValues.Superscript;
    }

    /// <summary>
    /// Read static template file from wwwroot/templates/Meta Data Template/.
    /// Used as fallback when no data exists to export.
    /// </summary>
    private byte[] ReadStaticTemplate(string filename)
    {
        var templatePath = Path.Combine(_webHostEnvironment.WebRootPath,
            "templates", "Meta Data Template", filename);

        if (File.Exists(templatePath))
            return File.ReadAllBytes(templatePath);

        // If static file also missing, return empty Excel with headers
        using var stream = new MemoryStream();
        MiniExcelLibs.MiniExcel.SaveAs(stream, new List<Dictionary<string, object>>());
        return stream.ToArray();
    }

    private Dictionary<string, object> NormalizeKeys(IDictionary<string, object> dict)
    {
        var normalized = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        foreach (var kvp in dict)
        {
            var normalizedKey = kvp.Key?.Trim().ToLowerInvariant() ?? "";
            if (!string.IsNullOrEmpty(normalizedKey) && !normalized.ContainsKey(normalizedKey))
            {
                normalized[normalizedKey] = kvp.Value;
            }
        }
        return normalized;
    }

    private string GetStringValueNormalized(Dictionary<string, object> dict, params string[] possibleKeys)
    {
        foreach (var key in possibleKeys)
        {
            if (dict.TryGetValue(key.ToLowerInvariant(), out var value) && value != null)
            {
                return value.ToString()?.Trim() ?? "";
            }
        }
        return "";
    }

    private decimal GetDecimalValueNormalized(Dictionary<string, object> dict, params string[] possibleKeys)
    {
        foreach (var key in possibleKeys)
        {
            if (dict.TryGetValue(key.ToLowerInvariant(), out var value) && value != null)
            {
                if (value is decimal d) return d;
                if (value is double dbl) return (decimal)dbl;
                if (value is int i) return i;
                if (value is long l) return l;
                if (decimal.TryParse(value.ToString(), out var parsed)) return parsed;
            }
        }
        return 0;
    }

    private string GetStringValue(IDictionary<string, object> dict, string key)
    {
        if (dict.TryGetValue(key, out var value) && value != null)
        {
            return value.ToString()?.Trim() ?? "";
        }
        return "";
    }

    private decimal GetDecimalValue(IDictionary<string, object> dict, string key)
    {
        if (dict.TryGetValue(key, out var value) && value != null)
        {
            if (value is decimal d) return d;
            if (value is double dbl) return (decimal)dbl;
            if (value is int i) return i;
            if (value is long l) return l;
            if (decimal.TryParse(value.ToString(), out var parsed)) return parsed;
        }
        return 0;
    }

    private async Task<string> GenerateTestMethodCodeAsync(int offset = 0)
    {
        var today = DateTime.Now;
        var datePrefix = $"PP{today:ddMMyyyy}";

        // Disable soft delete filter to include deleted records (avoid duplicate codes)
        using (_dataFilter.Disable<ISoftDelete>())
        {
            var query = await _testMethodRepository.GetQueryableAsync();
            var maxCode = query
                .Where(x => x.Code.StartsWith(datePrefix))
                .Select(x => x.Code)
                .OrderByDescending(x => x)
                .FirstOrDefault();

            int nextNumber = 1;
            if (maxCode != null)
            {
                var numberPart = maxCode.Substring(datePrefix.Length);
                if (int.TryParse(numberPart, out var num))
                {
                    nextNumber = num + 1;
                }
            }

            // Add offset to handle multiple inserts in the same batch/session
            return $"{datePrefix}{(nextNumber + offset):D3}";
        }
    }

    private void AddRowError(Dictionary<int, List<string>> rowErrors, int rowNumber, string error)
    {
        if (!rowErrors.ContainsKey(rowNumber))
        {
            rowErrors[rowNumber] = new List<string>();
        }
        rowErrors[rowNumber].Add(error);
    }

    private byte[] GenerateErrorFile(
        List<TestMethodWithIndicatorImportRow> rows,
        Dictionary<int, List<string>> rowErrors,
        List<ImportRowError> allErrors)
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Import Errors");

        var columns = new[] { "Dòng", "Tên phương pháp", "Lỗi" };
        for (int col = 0; col < columns.Length; col++)
        {
            var cell = worksheet.Cell(1, col + 1);
            cell.Value = columns[col];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.LightGray;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }

        var errorColumnsByRow = allErrors
            .GroupBy(e => e.RowNumber)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ColumnName).ToHashSet());

        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var excelRowNumber = i + 2;
            var hasError = rowErrors.TryGetValue(row.RowNumber, out var errors) && errors.Count > 0;

            worksheet.Cell(excelRowNumber, 1).Value = row.RowNumber;

            var nameCell = worksheet.Cell(excelRowNumber, 2);
            if (!string.IsNullOrEmpty(row.FormattedName) && row.FormattedName.Contains('<'))
                WriteHtmlToCell(nameCell, row.FormattedName);
            else
                nameCell.Value = row.TestMethodName ?? "";
            if (errorColumnsByRow.GetValueOrDefault(row.RowNumber)?.Contains("Tên phương pháp") == true)
                ApplyErrorStyle(nameCell);

            if (hasError)
            {
                var errorCell = worksheet.Cell(excelRowNumber, 3);
                errorCell.Value = string.Join("; ", errors!);
                errorCell.Style.Font.FontColor = XLColor.Red;
                errorCell.Style.Font.Bold = true;

                var rowRange = worksheet.Range(excelRowNumber, 1, excelRowNumber, 3);
                rowRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                rowRange.Style.Border.OutsideBorderColor = XLColor.Red;
            }
        }

        worksheet.Columns().AdjustToContents();
        if (worksheet.Column(3).Width < 50)
            worksheet.Column(3).Width = 50;

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private void ApplyErrorStyle(IXLCell cell)
    {
        cell.Style.Fill.BackgroundColor = XLColor.LightPink;
        cell.Style.Font.FontColor = XLColor.DarkRed;
        cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        cell.Style.Border.OutsideBorderColor = XLColor.Red;
    }

    #endregion

    #region Standard with Indicators Import

    // Valid comparison operators
    private static readonly HashSet<string> ValidComparisonOperators = new(StringComparer.OrdinalIgnoreCase)
    {
        "<", ">", "<=", ">=", "=", "Khoảng", "khoảng", "KHOẢNG"
    };

    private static readonly HashSet<string> ValidLowerOperators = new(StringComparer.OrdinalIgnoreCase)
    {
        ">", ">="
    };

    private static readonly HashSet<string> ValidUpperOperators = new(StringComparer.OrdinalIgnoreCase)
    {
        "<", "<="
    };

    public async Task<byte[]> GetStandardWithIndicatorsTemplateAsync()
    {
        var standardQuery = await _standardRepository.GetQueryableAsync();
        var siQuery = await _standardIndicatorRepository.GetQueryableAsync();
        var indicatorQuery = await _indicatorRepository.GetQueryableAsync();
        var methodQuery = await _testMethodRepository.GetQueryableAsync();
        var specimenTypeQuery = await _specimenTypeRepository.GetQueryableAsync();

        var query = from si in siQuery
                    join std in standardQuery on si.StandardId equals std.Id
                    join ind in indicatorQuery on si.IndicatorId equals ind.Id
                    join tm in methodQuery on si.TestMethodId equals tm.Id into tmj
                    from tm in tmj.DefaultIfEmpty()
                    join st in specimenTypeQuery on si.SpecimenTypeId equals st.Id into stj
                    from st in stj.DefaultIfEmpty()
                    where std.IsActive
                    orderby std.Name, ind.Name
                    select new
                    {
                        StandardName = std.Name,
                        SpecimenTypeName = st != null ? st.Name : "",
                        IndicatorName = ind.Name,
                        SubIndicatorName = "",
                        TestMethodName = tm != null ? tm.Name : "",
                        si.Unit,
                        si.ComparisonOperator,
                        si.AllowedLimit,
                        si.LowerOperator,
                        si.LowerLimit,
                        si.UpperOperator,
                        si.UpperLimit
                    };

        var rows = await AsyncExecuter.ToListAsync(query);

        if (rows.Count == 0)
            return ReadStaticTemplate("Tiêu chuẩn.xlsx");

        // Use ClosedXML to preserve rich text in limit fields (AllowedLimit, LowerLimit, UpperLimit)
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Data");

        var headers = new[] { "Tên tiêu chuẩn", "Nền mẫu", "Chỉ tiêu", "Chỉ tiêu phụ", "Phương pháp", "Đơn vị",
            "So sánh", "Giới hạn", "So sánh giới hạn dưới", "Giới hạn dưới", "So sánh giới hạn trên", "Giới hạn trên" };
        for (int i = 0; i < headers.Length; i++)
            worksheet.Cell(1, i + 1).Value = headers[i];

        for (int r = 0; r < rows.Count; r++)
        {
            var row = rows[r];
            var rowNum = r + 2;

            worksheet.Cell(rowNum, 1).Value = row.StandardName ?? "";
            worksheet.Cell(rowNum, 2).Value = row.SpecimenTypeName ?? "";
            worksheet.Cell(rowNum, 3).Value = row.IndicatorName ?? "";
            worksheet.Cell(rowNum, 4).Value = row.SubIndicatorName ?? "";
            worksheet.Cell(rowNum, 5).Value = row.TestMethodName ?? "";
            worksheet.Cell(rowNum, 6).Value = row.Unit ?? "";
            worksheet.Cell(rowNum, 7).Value = row.ComparisonOperator ?? "";
            WriteHtmlToCell(worksheet.Cell(rowNum, 8), row.AllowedLimit);
            worksheet.Cell(rowNum, 9).Value = row.LowerOperator ?? "";
            WriteHtmlToCell(worksheet.Cell(rowNum, 10), row.LowerLimit);
            worksheet.Cell(rowNum, 11).Value = row.UpperOperator ?? "";
            WriteHtmlToCell(worksheet.Cell(rowNum, 12), row.UpperLimit);
        }

        worksheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public async Task<StandardImportPreviewDto> PreviewStandardsWithIndicatorsAsync(byte[] fileBytes)
    {
        using var memoryStream = new MemoryStream(fileBytes);
        return await PreviewStandardsWithIndicatorsInternalAsync(memoryStream);
    }

    private async Task<StandardImportPreviewDto> PreviewStandardsWithIndicatorsInternalAsync(MemoryStream memoryStream)
    {
        var rows = ReadStandardExcelRows(memoryStream);

        // Store row errors for error file generation
        var rowErrors = new Dictionary<int, List<string>>();

        // Load existing data for validation (use GroupBy to handle duplicate names after normalization)
        var indicators = await _indicatorRepository.GetListAsync();
        var indicatorDict = indicators
            .GroupBy(x => StringHelper.NormalizeAndTrim(x.Name).ToLowerInvariant())
            .ToDictionary(g => g.Key, g => g.First());

        var testMethods = await _testMethodRepository.GetListAsync();
        var testMethodDict = testMethods
            .GroupBy(x => StringHelper.NormalizeAndTrim(x.Name).ToLowerInvariant())
            .ToDictionary(g => g.Key, g => g.First());

        var standards = await _standardRepository.GetListAsync();
        var standardDict = standards
            .GroupBy(x => StringHelper.NormalizeAndTrim(x.Name).ToLowerInvariant())
            .ToDictionary(g => g.Key, g => g.First().Id);

        // Load SpecimenTypes for validation
        var specimenTypes = await _specimenTypeRepository.GetListAsync();
        var specimenTypeDict = specimenTypes
            .GroupBy(x => StringHelper.NormalizeAndTrim(x.Name).ToLowerInvariant())
            .ToDictionary(g => g.Key, g => g.First());

        // Load SpecimenTypeIndicators for validating Indicator belongs to SpecimenType
        var specimenTypeIndicators = await _specimenTypeIndicatorRepository.GetListAsync();

        // Load TestMethodIndicators for validating TestMethod has the Indicator
        var testMethodIndicators = await _testMethodIndicatorRepository.GetListAsync();

        var result = new StandardImportPreviewDto();
        var validationResult = new ImportValidationResult { TotalRows = rows.Count };

        // Group by StandardName
        var groups = rows
            .Select((row, idx) => (Row: row, RowNumber: idx + 2))
            .GroupBy(x => x.Row.StandardName?.Trim().ToLowerInvariant() ?? "")
            .ToList();

        foreach (var group in groups)
        {
            var firstRow = group.First().Row;
            var standardKey = group.Key;

            // Validate StandardName not empty
            if (string.IsNullOrWhiteSpace(standardKey))
            {
                foreach (var (row, rowNumber) in group)
                {
                    var error = "Tên tiêu chuẩn không được để trống";
                    validationResult.Errors.Add(new ImportRowError
                    {
                        RowNumber = rowNumber,
                        ColumnName = "Tên tiêu chuẩn",
                        ErrorMessage = error
                    });
                    AddRowError(rowErrors, rowNumber, error);
                }
                continue;
            }

            var previewGroup = new StandardImportPreviewGroup
            {
                StandardName = firstRow.StandardName?.Trim() ?? "",
                IsNew = !standardDict.ContainsKey(standardKey)
            };

            if (!previewGroup.IsNew)
            {
                previewGroup.ExistingId = standardDict[standardKey];
            }

            // Check for duplicate indicators within the group (same SpecimenType + Indicator/SubIndicator + TestMethod)
            var indicatorMethodPairs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var (row, rowNumber) in group)
            {
                var specimenTypeKey = StringHelper.NormalizeAndTrim(row.SpecimenTypeName).ToLowerInvariant();
                var indicatorKey = StringHelper.NormalizeAndTrim(row.IndicatorName).ToLowerInvariant();
                var subIndicatorKey = !string.IsNullOrWhiteSpace(row.SubIndicatorName)
                    ? StringHelper.NormalizeAndTrim(row.SubIndicatorName).ToLowerInvariant()
                    : null;
                var testMethodKey = StringHelper.NormalizeAndTrim(row.TestMethodName).ToLowerInvariant();

                // Duplicate key: if SubIndicator provided, use SubIndicator; otherwise use Indicator
                var effectiveIndicatorKey = subIndicatorKey ?? indicatorKey;
                var pairKey = $"{specimenTypeKey}||{effectiveIndicatorKey}||{testMethodKey}";

                var item = new StandardIndicatorImportItem
                {
                    RowNumber = rowNumber,
                    SpecimenTypeName = row.SpecimenTypeName?.Trim() ?? "",
                    IndicatorName = row.IndicatorName?.Trim() ?? "",
                    SubIndicatorName = row.SubIndicatorName?.Trim(),
                    TestMethodName = row.TestMethodName?.Trim() ?? "",
                    Unit = row.Unit?.Trim() ?? "",
                    ComparisonOperator = row.ComparisonOperator?.Trim() ?? "",
                    AllowedLimit = row.AllowedLimit?.Trim(),
                    LowerOperator = row.LowerOperator?.Trim(),
                    LowerLimit = row.LowerLimit?.Trim(),
                    UpperOperator = row.UpperOperator?.Trim(),
                    UpperLimit = row.UpperLimit?.Trim(),
                    IsValid = true
                };

                var rowErrorMessages = new List<string>();

                // 1. Validate SpecimenType not empty and exists
                if (string.IsNullOrWhiteSpace(specimenTypeKey))
                {
                    item.IsValid = false;
                    var error = "Nền mẫu không được để trống";
                    rowErrorMessages.Add(error);
                    validationResult.Errors.Add(new ImportRowError
                    {
                        RowNumber = rowNumber,
                        ColumnName = "Nền mẫu",
                        ErrorMessage = error
                    });
                    AddRowError(rowErrors, rowNumber, error);
                }
                else if (!specimenTypeDict.TryGetValue(specimenTypeKey, out var specimenType))
                {
                    item.IsValid = false;
                    var error = $"Nền mẫu '{row.SpecimenTypeName}' không tồn tại trong hệ thống";
                    rowErrorMessages.Add(error);
                    validationResult.Errors.Add(new ImportRowError
                    {
                        RowNumber = rowNumber,
                        ColumnName = "Nền mẫu",
                        ErrorMessage = error,
                        Value = row.SpecimenTypeName
                    });
                    AddRowError(rowErrors, rowNumber, error);
                }
                else
                {
                    item.SpecimenTypeId = specimenType.Id;
                }

                // 2. Validate indicator name not empty and exists
                if (string.IsNullOrWhiteSpace(indicatorKey))
                {
                    item.IsValid = false;
                    var error = "Tên chỉ tiêu không được để trống";
                    rowErrorMessages.Add(error);
                    validationResult.Errors.Add(new ImportRowError
                    {
                        RowNumber = rowNumber,
                        ColumnName = "Chỉ tiêu",
                        ErrorMessage = error
                    });
                    AddRowError(rowErrors, rowNumber, error);
                }
                else if (!indicatorDict.TryGetValue(indicatorKey, out var indicator))
                {
                    item.IsValid = false;
                    var error = $"Chỉ tiêu '{row.IndicatorName}' không tồn tại trong hệ thống";
                    rowErrorMessages.Add(error);
                    validationResult.Errors.Add(new ImportRowError
                    {
                        RowNumber = rowNumber,
                        ColumnName = "Chỉ tiêu",
                        ErrorMessage = error,
                        Value = row.IndicatorName
                    });
                    AddRowError(rowErrors, rowNumber, error);
                }
                else
                {
                    item.IndicatorId = indicator.Id;

                    // 3. Validate Indicator belongs to SpecimenType
                    if (item.SpecimenTypeId.HasValue)
                    {
                        var belongsToSpecimenType = specimenTypeIndicators.Any(sti =>
                            sti.SpecimenTypeId == item.SpecimenTypeId &&
                            sti.IndicatorId == item.IndicatorId &&
                            sti.IsActive);

                        if (!belongsToSpecimenType)
                        {
                            item.IsValid = false;
                            var error = $"Chỉ tiêu '{row.IndicatorName}' không thuộc nền mẫu '{row.SpecimenTypeName}'";
                            rowErrorMessages.Add(error);
                            validationResult.Errors.Add(new ImportRowError
                            {
                                RowNumber = rowNumber,
                                ColumnName = "Chỉ tiêu",
                                ErrorMessage = error,
                                Value = row.IndicatorName
                            });
                            AddRowError(rowErrors, rowNumber, error);
                        }
                    }
                }

                // 4. Validate SubIndicator (if provided)
                if (!string.IsNullOrWhiteSpace(subIndicatorKey))
                {
                    if (!indicatorDict.TryGetValue(subIndicatorKey, out var subIndicator))
                    {
                        item.IsValid = false;
                        var error = $"Chỉ tiêu phụ '{row.SubIndicatorName}' không tồn tại trong hệ thống";
                        rowErrorMessages.Add(error);
                        validationResult.Errors.Add(new ImportRowError
                        {
                            RowNumber = rowNumber,
                            ColumnName = "Chỉ tiêu phụ",
                            ErrorMessage = error,
                            Value = row.SubIndicatorName
                        });
                        AddRowError(rowErrors, rowNumber, error);
                    }
                    else
                    {
                        // Validate SubIndicator belongs to parent Indicator
                        if (item.IndicatorId.HasValue && subIndicator.ParentIndicatorId != item.IndicatorId)
                        {
                            item.IsValid = false;
                            var error = $"Chỉ tiêu phụ '{row.SubIndicatorName}' không thuộc chỉ tiêu '{row.IndicatorName}'";
                            rowErrorMessages.Add(error);
                            validationResult.Errors.Add(new ImportRowError
                            {
                                RowNumber = rowNumber,
                                ColumnName = "Chỉ tiêu phụ",
                                ErrorMessage = error,
                                Value = row.SubIndicatorName
                            });
                            AddRowError(rowErrors, rowNumber, error);
                        }
                        else
                        {
                            item.SubIndicatorId = subIndicator.Id;
                        }
                    }
                }

                // 5. Validate test method name not empty and exists
                if (string.IsNullOrWhiteSpace(testMethodKey))
                {
                    item.IsValid = false;
                    var error = "Tên phương pháp không được để trống";
                    rowErrorMessages.Add(error);
                    validationResult.Errors.Add(new ImportRowError
                    {
                        RowNumber = rowNumber,
                        ColumnName = "Phương pháp",
                        ErrorMessage = error
                    });
                    AddRowError(rowErrors, rowNumber, error);
                }
                else if (!testMethodDict.TryGetValue(testMethodKey, out var testMethod))
                {
                    item.IsValid = false;
                    var error = $"Phương pháp '{row.TestMethodName}' không tồn tại trong hệ thống";
                    rowErrorMessages.Add(error);
                    validationResult.Errors.Add(new ImportRowError
                    {
                        RowNumber = rowNumber,
                        ColumnName = "Phương pháp",
                        ErrorMessage = error,
                        Value = row.TestMethodName
                    });
                    AddRowError(rowErrors, rowNumber, error);
                }
                else
                {
                    item.TestMethodId = testMethod.Id;

                    // 6. Validate TestMethod has the PARENT Indicator (not SubIndicator)
                    // TestMethodIndicator only stores parent indicators, sub-indicators are children
                    if (item.IndicatorId.HasValue)
                    {
                        var testMethodIndicator = testMethodIndicators.FirstOrDefault(tmi =>
                            tmi.TestMethodId == item.TestMethodId &&
                            tmi.IndicatorId == item.IndicatorId && // Always use parent indicator
                            (!item.SpecimenTypeId.HasValue || tmi.SpecimenTypeId == item.SpecimenTypeId));

                        if (testMethodIndicator == null)
                        {
                            item.IsValid = false;
                            var error = $"Phương pháp '{row.TestMethodName}' không có chỉ tiêu '{row.IndicatorName}'" +
                                (item.SpecimenTypeId.HasValue ? $" với nền mẫu '{row.SpecimenTypeName}'" : "");
                            rowErrorMessages.Add(error);
                            validationResult.Errors.Add(new ImportRowError
                            {
                                RowNumber = rowNumber,
                                ColumnName = "Phương pháp",
                                ErrorMessage = error,
                                Value = row.TestMethodName
                            });
                            AddRowError(rowErrors, rowNumber, error);
                        }
                        else
                        {
                            // 7. Validate Unit matches TestMethod's Unit
                            var expectedUnit = testMethod.Unit ?? "";
                            var inputUnit = row.Unit?.Trim() ?? "";
                            if (!string.Equals(expectedUnit, inputUnit, StringComparison.OrdinalIgnoreCase))
                            {
                                item.IsValid = false;
                                var error = $"Đơn vị '{inputUnit}' không khớp với đơn vị của phương pháp '{row.TestMethodName}' (đơn vị đúng: '{expectedUnit}')";
                                rowErrorMessages.Add(error);
                                validationResult.Errors.Add(new ImportRowError
                                {
                                    RowNumber = rowNumber,
                                    ColumnName = "Đơn vị",
                                    ErrorMessage = error,
                                    Value = inputUnit
                                });
                                AddRowError(rowErrors, rowNumber, error);
                            }
                        }
                    }
                }

                // Validate Unit not empty (keep as fallback check)
                if (string.IsNullOrWhiteSpace(row.Unit))
                {
                    item.IsValid = false;
                    var error = "Đơn vị không được để trống";
                    rowErrorMessages.Add(error);
                    validationResult.Errors.Add(new ImportRowError
                    {
                        RowNumber = rowNumber,
                        ColumnName = "Đơn vị",
                        ErrorMessage = error
                    });
                    AddRowError(rowErrors, rowNumber, error);
                }

                // Validate duplicate SpecimenType + Indicator/SubIndicator + TestMethod in same Standard
                if (!string.IsNullOrWhiteSpace(specimenTypeKey) && !string.IsNullOrWhiteSpace(effectiveIndicatorKey) && !string.IsNullOrWhiteSpace(testMethodKey))
                {
                    if (!indicatorMethodPairs.Add(pairKey))
                    {
                        var indicatorDisplay = subIndicatorKey != null ? row.SubIndicatorName : row.IndicatorName;
                        item.IsValid = false;
                        var error = $"Nền mẫu '{row.SpecimenTypeName}' + Chỉ tiêu '{indicatorDisplay}' + Phương pháp '{row.TestMethodName}' bị trùng trong tiêu chuẩn này";
                        rowErrorMessages.Add(error);
                        validationResult.Errors.Add(new ImportRowError
                        {
                            RowNumber = rowNumber,
                            ColumnName = "Chỉ tiêu",
                            ErrorMessage = error,
                            Value = $"{row.SpecimenTypeName} | {indicatorDisplay} | {row.TestMethodName}"
                        });
                        AddRowError(rowErrors, rowNumber, error);
                    }
                }

                // Validate ComparisonOperator - optional, only validate format if provided
                var comparison = row.ComparisonOperator?.Trim() ?? "";
                if (!string.IsNullOrWhiteSpace(comparison))
                {
                    if (!ValidComparisonOperators.Contains(comparison))
                    {
                        item.IsValid = false;
                        var error = $"Ký hiệu so sánh '{comparison}' không hợp lệ. Chỉ được: <, >, <=, >=, =, Khoảng";
                        rowErrorMessages.Add(error);
                        validationResult.Errors.Add(new ImportRowError
                        {
                            RowNumber = rowNumber,
                            ColumnName = "So sánh",
                            ErrorMessage = error,
                            Value = comparison
                        });
                        AddRowError(rowErrors, rowNumber, error);
                    }
                    else
                    {
                        // Validate based on comparison type
                        var isRange = comparison.Equals("Khoảng", StringComparison.OrdinalIgnoreCase);

                        if (isRange)
                        {
                            // Range validation - only validate format if provided
                            ValidateRangeFields(row, rowNumber, item, rowErrorMessages, validationResult, rowErrors);
                        }
                        // Note: AllowedLimit is now optional for single comparison
                    }
                }

                // Set combined error message for display
                if (rowErrorMessages.Count > 0)
                {
                    item.ErrorMessage = string.Join("; ", rowErrorMessages);
                }

                previewGroup.Indicators.Add(item);
            }

            result.Groups.Add(previewGroup);
        }

        result.ValidationResult = validationResult;
        result.ValidationResult.ValidRows = rows.Count - validationResult.Errors.Select(e => e.RowNumber).Distinct().Count();
        result.TotalStandards = result.Groups.Count;
        result.NewStandards = result.Groups.Count(g => g.IsNew);
        result.UpdateStandards = result.Groups.Count(g => !g.IsNew);
        result.TotalIndicators = result.Groups.Sum(g => g.Indicators.Count);

        // Generate error file if there are errors
        if (!validationResult.IsValid && rowErrors.Count > 0)
        {
            var errorFileBytes = GenerateStandardErrorFile(rows, rowErrors, validationResult.Errors);
            result.ErrorFileBase64 = Convert.ToBase64String(errorFileBytes);
            result.ErrorFileName = $"Loi_Import_TieuChuan_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
        }

        return result;
    }

    private void ValidateRangeFields(
        StandardWithIndicatorImportRow row,
        int rowNumber,
        StandardIndicatorImportItem item,
        List<string> rowErrorMessages,
        ImportValidationResult validationResult,
        Dictionary<int, List<string>> rowErrors)
    {
        // LowerOperator - optional, only validate format if provided
        var lowerOp = row.LowerOperator?.Trim() ?? "";
        if (!string.IsNullOrWhiteSpace(lowerOp) && !ValidLowerOperators.Contains(lowerOp))
        {
            item.IsValid = false;
            var error = $"So sánh giới hạn dưới '{lowerOp}' không hợp lệ. Chỉ được: >, >=";
            rowErrorMessages.Add(error);
            validationResult.Errors.Add(new ImportRowError
            {
                RowNumber = rowNumber,
                ColumnName = "So sánh giới hạn dưới",
                ErrorMessage = error,
                Value = lowerOp
            });
            AddRowError(rowErrors, rowNumber, error);
        }

        // UpperOperator - optional, only validate format if provided
        var upperOp = row.UpperOperator?.Trim() ?? "";
        if (!string.IsNullOrWhiteSpace(upperOp) && !ValidUpperOperators.Contains(upperOp))
        {
            item.IsValid = false;
            var error = $"So sánh giới hạn trên '{upperOp}' không hợp lệ. Chỉ được: <, <=";
            rowErrorMessages.Add(error);
            validationResult.Errors.Add(new ImportRowError
            {
                RowNumber = rowNumber,
                ColumnName = "So sánh giới hạn trên",
                ErrorMessage = error,
                Value = upperOp
            });
            AddRowError(rowErrors, rowNumber, error);
        }

        // Validate LowerLimit < UpperLimit (if both are numbers)
        if (!string.IsNullOrWhiteSpace(row.LowerLimit) && !string.IsNullOrWhiteSpace(row.UpperLimit))
        {
            if (decimal.TryParse(row.LowerLimit, out var lowerVal) && decimal.TryParse(row.UpperLimit, out var upperVal))
            {
                if (lowerVal >= upperVal)
                {
                    item.IsValid = false;
                    var error = $"Giới hạn dưới ({lowerVal}) phải nhỏ hơn Giới hạn trên ({upperVal})";
                    rowErrorMessages.Add(error);
                    validationResult.Errors.Add(new ImportRowError
                    {
                        RowNumber = rowNumber,
                        ColumnName = "Giới hạn",
                        ErrorMessage = error,
                        Value = $"{lowerVal} - {upperVal}"
                    });
                    AddRowError(rowErrors, rowNumber, error);
                }
            }
        }
    }

    public async Task<ImportResultDto> ImportStandardsWithIndicatorsAsync(byte[] fileBytes)
    {
        using var memoryStream = new MemoryStream(fileBytes);
        var preview = await PreviewStandardsWithIndicatorsInternalAsync(memoryStream);

        if (!preview.ValidationResult.IsValid)
        {
            return new ImportResultDto
            {
                Success = false,
                TotalRows = preview.ValidationResult.TotalRows,
                Errors = preview.ValidationResult.Errors,
                ErrorFileBase64 = preview.ErrorFileBase64,
                ErrorFileName = preview.ErrorFileName,
                Message = "Dữ liệu không hợp lệ. Vui lòng kiểm tra và sửa lỗi."
            };
        }

        var importedCount = 0;
        var updatedCount = 0;
        var codeOffset = 0;

        try
        {
            foreach (var group in preview.Groups)
            {
                Standard standard;

                if (group.IsNew)
                {
                    // Create new Standard
                    var code = await GenerateStandardCodeAsync(codeOffset);
                    codeOffset++;
                    standard = new Standard(
                        _guidGenerator.Create(),
                        code,
                        group.StandardName
                    );
                    await _standardRepository.InsertAsync(standard);
                    importedCount++;
                }
                else
                {
                    // Update existing Standard (just update LastModificationTime by touching it)
                    standard = await _standardRepository.GetAsync(group.ExistingId!.Value);
                    await _standardRepository.UpdateAsync(standard);
                    updatedCount++;
                }

                // Remove existing indicators
                var existingIndicators = await _standardIndicatorRepository
                    .GetListAsync(x => x.StandardId == standard.Id);
                if (existingIndicators.Any())
                {
                    await _standardIndicatorRepository.DeleteManyAsync(existingIndicators);
                }

                // Add indicators from import
                var sortOrder = 0;
                var validItems = group.Indicators
                    .Where(i => i.IsValid && i.IndicatorId.HasValue && i.TestMethodId.HasValue)
                    .ToList();

                // Step 1: Create parent indicators for items that have sub-indicators
                // Collect unique parent keys (IndicatorId + TestMethodId + SpecimenTypeId)
                var parentKeys = new HashSet<string>();
                foreach (var item in validItems.Where(i => i.SubIndicatorId.HasValue))
                {
                    var parentKey = $"{item.IndicatorId}|{item.TestMethodId}|{item.SpecimenTypeId}";
                    if (parentKeys.Add(parentKey))
                    {
                        // Create parent indicator record (no limits, just placeholder for grouping)
                        var parentIndicator = new StandardIndicator(
                            _guidGenerator.Create(),
                            standard.Id,
                            item.IndicatorId!.Value,  // Parent indicator ID
                            item.TestMethodId!.Value,
                            item.Unit
                        )
                        {
                            SpecimenTypeId = item.SpecimenTypeId,
                            ComparisonOperator = null,
                            AllowedLimit = null,
                            LowerOperator = null,
                            LowerLimit = null,
                            UpperOperator = null,
                            UpperLimit = null,
                            IsActive = true,
                            SortOrder = sortOrder++
                        };
                        await _standardIndicatorRepository.InsertAsync(parentIndicator);
                    }
                }

                // Step 2: Create indicator records
                foreach (var item in validItems)
                {
                    var isRange = item.ComparisonOperator?.Equals("Khoảng", StringComparison.OrdinalIgnoreCase) == true;

                    // If SubIndicator is provided, save SubIndicatorId; otherwise save IndicatorId
                    var indicatorIdToSave = item.SubIndicatorId ?? item.IndicatorId!.Value;

                    // Skip if this is a parent indicator that was already created above
                    if (!item.SubIndicatorId.HasValue)
                    {
                        // Check if this indicator is a parent that has sub-indicators in this group
                        var hasSubInGroup = validItems.Any(i =>
                            i.SubIndicatorId.HasValue &&
                            i.IndicatorId == item.IndicatorId &&
                            i.TestMethodId == item.TestMethodId &&
                            i.SpecimenTypeId == item.SpecimenTypeId);

                        if (hasSubInGroup)
                        {
                            // Skip - parent was already created in Step 1
                            continue;
                        }
                    }

                    var standardIndicator = new StandardIndicator(
                        _guidGenerator.Create(),
                        standard.Id,
                        indicatorIdToSave,
                        item.TestMethodId!.Value,
                        item.Unit
                    )
                    {
                        SpecimenTypeId = item.SpecimenTypeId,
                        ComparisonOperator = isRange ? null : item.ComparisonOperator,
                        AllowedLimit = isRange ? null : item.AllowedLimit,
                        LowerOperator = isRange ? item.LowerOperator : null,
                        LowerLimit = isRange ? item.LowerLimit : null,
                        UpperOperator = isRange ? item.UpperOperator : null,
                        UpperLimit = isRange ? item.UpperLimit : null,
                        IsActive = true,
                        SortOrder = sortOrder++
                    };
                    await _standardIndicatorRepository.InsertAsync(standardIndicator);
                }
            }

            return new ImportResultDto
            {
                Success = true,
                TotalRows = preview.ValidationResult.TotalRows,
                ImportedRows = importedCount,
                SkippedRows = updatedCount,
                Message = $"Import thành công: {importedCount} tiêu chuẩn mới, {updatedCount} tiêu chuẩn cập nhật."
            };
        }
        catch (Exception ex)
        {
            return new ImportResultDto
            {
                Success = false,
                TotalRows = preview.ValidationResult.TotalRows,
                Message = $"Lỗi khi import: {ex.Message}. Đã rollback tất cả thay đổi."
            };
        }
    }

    private List<StandardWithIndicatorImportRow> ReadStandardExcelRows(Stream fileStream)
    {
        using var workbook = new XLWorkbook(fileStream);
        var worksheet = workbook.Worksheet(1);
        var result = new List<StandardWithIndicatorImportRow>();

        // Find header row and column indices
        var headerRow = worksheet.Row(1);
        var columnMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var cell in headerRow.CellsUsed())
        {
            var headerName = cell.GetString()?.Trim().ToLowerInvariant() ?? "";
            if (!string.IsNullOrEmpty(headerName))
            {
                columnMap[headerName] = cell.Address.ColumnNumber;
            }
        }

        // Find column indices for each field
        int standardNameCol = FindColumnIndex(columnMap, "tên tiêu chuẩn", "tiêu chuẩn", "ten tieu chuan", "tieu chuan", "standard");
        int specimenTypeCol = FindColumnIndex(columnMap, "nền mẫu", "nen mau", "loại mẫu", "loai mau", "specimen type");
        int indicatorCol = FindColumnIndex(columnMap, "chỉ tiêu", "chi tieu", "chitieu", "indicator", "tên chỉ tiêu");
        int subIndicatorCol = FindColumnIndex(columnMap, "chỉ tiêu phụ", "chi tieu phu", "sub indicator", "subindicator");
        int testMethodCol = FindColumnIndex(columnMap, "phương pháp", "phuong phap", "pp", "test method", "method");
        int unitCol = FindColumnIndex(columnMap, "đơn vị", "don vi", "đvt", "dvt", "unit");
        int comparisonCol = FindColumnIndex(columnMap, "so sánh", "so sanh", "comparison", "operator");
        int limitCol = FindColumnIndex(columnMap, "giới hạn", "gioi han", "limit", "allowed limit");
        int lowerOpCol = FindColumnIndex(columnMap, "so sánh giới hạn dưới", "so sanh gioi han duoi", "lower operator", "lower op");
        int lowerLimitCol = FindColumnIndex(columnMap, "giới hạn dưới", "gioi han duoi", "lower limit");
        int upperOpCol = FindColumnIndex(columnMap, "so sánh giới hạn trên", "so sanh gioi han tren", "upper operator", "upper op");
        int upperLimitCol = FindColumnIndex(columnMap, "giới hạn trên", "gioi han tren", "upper limit");

        // Read data rows (starting from row 2)
        var lastRowUsed = worksheet.LastRowUsed()?.RowNumber() ?? 1;
        for (int rowNum = 2; rowNum <= lastRowUsed; rowNum++)
        {
            var row = worksheet.Row(rowNum);

            // Skip empty rows
            if (!row.CellsUsed().Any())
                continue;

            var importRow = new StandardWithIndicatorImportRow
            {
                StandardName = standardNameCol > 0 ? row.Cell(standardNameCol).GetString()?.Trim() ?? "" : "",
                SpecimenTypeName = specimenTypeCol > 0 ? row.Cell(specimenTypeCol).GetString()?.Trim() ?? "" : "",
                IndicatorName = indicatorCol > 0 ? row.Cell(indicatorCol).GetString()?.Trim() ?? "" : "",
                SubIndicatorName = subIndicatorCol > 0 ? row.Cell(subIndicatorCol).GetString()?.Trim() : null,
                TestMethodName = testMethodCol > 0 ? row.Cell(testMethodCol).GetString()?.Trim() ?? "" : "",
                Unit = unitCol > 0 ? row.Cell(unitCol).GetString()?.Trim() ?? "" : "",
                ComparisonOperator = comparisonCol > 0 ? row.Cell(comparisonCol).GetString()?.Trim() ?? "" : "",
                AllowedLimit = limitCol > 0 ? GetCellRichTextAsHtml(row.Cell(limitCol)) : null,
                LowerOperator = lowerOpCol > 0 ? row.Cell(lowerOpCol).GetString()?.Trim() : null,
                LowerLimit = lowerLimitCol > 0 ? GetCellRichTextAsHtml(row.Cell(lowerLimitCol)) : null,
                UpperOperator = upperOpCol > 0 ? row.Cell(upperOpCol).GetString()?.Trim() : null,
                UpperLimit = upperLimitCol > 0 ? GetCellRichTextAsHtml(row.Cell(upperLimitCol)) : null
            };

            result.Add(importRow);
        }

        return result;
    }

    private async Task<string> GenerateStandardCodeAsync(int offset = 0)
    {
        var today = DateTime.Now;
        var datePrefix = $"TC{today:ddMMyyyy}";

        using (_dataFilter.Disable<ISoftDelete>())
        {
            var query = await _standardRepository.GetQueryableAsync();
            var maxCode = query
                .Where(x => x.Code.StartsWith(datePrefix))
                .Select(x => x.Code)
                .OrderByDescending(x => x)
                .FirstOrDefault();

            int nextNumber = 1;
            if (maxCode != null)
            {
                var numberPart = maxCode.Substring(datePrefix.Length);
                if (int.TryParse(numberPart, out var num))
                {
                    nextNumber = num + 1;
                }
            }

            return $"{datePrefix}{(nextNumber + offset):D3}";
        }
    }

    private byte[] GenerateStandardErrorFile(
        List<StandardWithIndicatorImportRow> rows,
        Dictionary<int, List<string>> rowErrors,
        List<ImportRowError> allErrors)
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Import Errors");

        // Column headers (added Nền mẫu and Chỉ tiêu phụ)
        var columns = new[] {
            "Tên tiêu chuẩn", "Nền mẫu", "Chỉ tiêu", "Chỉ tiêu phụ", "Phương pháp", "Đơn vị", "So sánh",
            "Giới hạn", "So sánh giới hạn dưới", "Giới hạn dưới",
            "So sánh giới hạn trên", "Giới hạn trên", "Lỗi"
        };

        // Write header row with styling
        for (int col = 0; col < columns.Length; col++)
        {
            var cell = worksheet.Cell(1, col + 1);
            cell.Value = columns[col];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.LightGray;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }

        // Build error lookup
        var errorColumnsByRow = new Dictionary<int, HashSet<string>>();
        foreach (var error in allErrors)
        {
            if (!errorColumnsByRow.ContainsKey(error.RowNumber))
            {
                errorColumnsByRow[error.RowNumber] = new HashSet<string>();
            }
            errorColumnsByRow[error.RowNumber].Add(error.ColumnName);
        }

        // Write data rows
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var excelRowNumber = i + 2;
            var dataRowNumber = i + 2;

            var hasError = rowErrors.ContainsKey(dataRowNumber);

            worksheet.Cell(excelRowNumber, 1).Value = row.StandardName ?? "";
            worksheet.Cell(excelRowNumber, 2).Value = row.SpecimenTypeName ?? "";
            worksheet.Cell(excelRowNumber, 3).Value = row.IndicatorName ?? "";
            worksheet.Cell(excelRowNumber, 4).Value = row.SubIndicatorName ?? "";
            worksheet.Cell(excelRowNumber, 5).Value = row.TestMethodName ?? "";
            worksheet.Cell(excelRowNumber, 6).Value = row.Unit ?? "";
            worksheet.Cell(excelRowNumber, 7).Value = row.ComparisonOperator ?? "";
            worksheet.Cell(excelRowNumber, 8).Value = row.AllowedLimit ?? "";
            worksheet.Cell(excelRowNumber, 9).Value = row.LowerOperator ?? "";
            worksheet.Cell(excelRowNumber, 10).Value = row.LowerLimit ?? "";
            worksheet.Cell(excelRowNumber, 11).Value = row.UpperOperator ?? "";
            worksheet.Cell(excelRowNumber, 12).Value = row.UpperLimit ?? "";

            // Error column (now column 13)
            var errorCell = worksheet.Cell(excelRowNumber, 13);
            if (rowErrors.TryGetValue(dataRowNumber, out var errors) && errors.Count > 0)
            {
                errorCell.Value = string.Join("; ", errors);
                errorCell.Style.Font.FontColor = XLColor.Red;
                errorCell.Style.Font.Bold = true;
            }

            // Highlight row if has errors
            if (hasError)
            {
                var rowRange = worksheet.Range(excelRowNumber, 1, excelRowNumber, 13);
                rowRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                rowRange.Style.Border.OutsideBorderColor = XLColor.Red;
            }
        }

        // Auto-fit columns
        worksheet.Columns().AdjustToContents();

        // Make error column wider
        if (worksheet.Column(13).Width < 50)
        {
            worksheet.Column(13).Width = 50;
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    #endregion

    #region Organization Import (CS/DN)

    public async Task<byte[]> GetOrganizationTestRequestTemplateAsync()
    {
        var orgs = await _organizationRepository.GetListAsync();
        var activeOrgs = orgs.Where(o => o.IsActive).ToList();

        if (activeOrgs.Count == 0)
            return ReadStaticTemplate("CNDN.xlsx");

        var templateData = activeOrgs
            .OrderBy(o => o.Name)
            .Select(o => new Dictionary<string, object>
            {
                { "Tên cơ sở/doanh nghiệp", o.Name ?? "" },
                { "Địa chỉ", o.Address ?? "" },
                { "Tỉnh/thành", o.ProvinceCode ?? "" },
                { "Phường/xã", o.WardCode ?? "" },
                { "Người liên hệ", o.ContactPerson ?? "" },
                { "Số điện thoại", o.Phone ?? "" },
                { "Số điện thoại phụ", o.SecondaryPhone ?? "" },
                { "Mã số thuế", o.TaxCode ?? "" }
            }).ToList();

        using var stream = new MemoryStream();
        MiniExcelLibs.MiniExcel.SaveAs(stream, templateData);
        return stream.ToArray();
    }

    public async Task<OrganizationTestRequestImportPreviewDto> PreviewOrganizationTestRequestsAsync(byte[] fileBytes)
    {
        using var memoryStream = new MemoryStream(fileBytes);
        return await PreviewOrganizationTestRequestsInternalAsync(memoryStream);
    }

    // Giữ đồng bộ với CreateUpdateOrganizationDto.
    private const string OrganizationPhonePattern = @"^(0|\+84)[0-9]{9,10}$";
    private const string OrganizationTaxCodePattern = @"^[0-9]+(-[0-9]+)*$";

    private async Task<OrganizationTestRequestImportPreviewDto> PreviewOrganizationTestRequestsInternalAsync(MemoryStream memoryStream)
    {
        var rows = ReadOrganizationTestRequestExcelRows(memoryStream);

        // Store row errors for error file generation
        var rowErrors = new Dictionary<int, List<string>>();

        // Load existing organizations for validation
        var organizations = await _organizationRepository.GetListAsync();
        var organizationDict = organizations
            .GroupBy(x => StringHelper.NormalizeAndTrim(x.Name).ToLowerInvariant())
            .ToDictionary(g => g.Key, g => g.First());

        var result = new OrganizationTestRequestImportPreviewDto();
        var validationResult = new ImportValidationResult { TotalRows = rows.Count };

        var newOrgNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var updateOrgNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var rowNumber = i + 2; // Excel row (1-based, header = 1)

            // Try to find Province/Ward code from name
            var provinceName = row.Province?.Trim() ?? "";
            var wardName = row.Ward?.Trim() ?? "";
            var provinceCode = VietnamLocationHelper.FindProvinceCode(provinceName);
            var wardCode = provinceCode != null
                ? VietnamLocationHelper.FindWardCode(wardName, provinceCode)
                : VietnamLocationHelper.FindWardCode(wardName);

            var item = new OrganizationTestRequestPreviewItem
            {
                RowNumber = rowNumber,
                OrganizationName = row.OrganizationName?.Trim() ?? "",
                ContactPerson = row.ContactPerson?.Trim() ?? "",
                Phone = row.Phone?.Trim(),
                SecondaryPhone = row.SecondaryPhone?.Trim(),
                Address = row.Address?.Trim() ?? "",
                Province = provinceName,
                ProvinceCode = provinceCode,
                Ward = wardName,
                WardCode = wardCode,
                TaxCode = row.TaxCode?.Trim() ?? "",
                IsValid = true
            };

            var rowErrorMessages = new List<string>();

            // Validate required fields
            if (string.IsNullOrWhiteSpace(row.OrganizationName))
            {
                item.IsValid = false;
                var error = "Tên cơ sở không được để trống";
                rowErrorMessages.Add(error);
                validationResult.Errors.Add(new ImportRowError
                {
                    RowNumber = rowNumber,
                    ColumnName = "Tên cơ sở",
                    ErrorMessage = error
                });
                AddRowError(rowErrors, rowNumber, error);
            }

            if (string.IsNullOrWhiteSpace(row.ContactPerson))
            {
                item.IsValid = false;
                var error = "Người liên hệ không được để trống";
                rowErrorMessages.Add(error);
                validationResult.Errors.Add(new ImportRowError
                {
                    RowNumber = rowNumber,
                    ColumnName = "Người liên hệ",
                    ErrorMessage = error
                });
                AddRowError(rowErrors, rowNumber, error);
            }

            if (string.IsNullOrWhiteSpace(row.Address))
            {
                item.IsValid = false;
                var error = "Địa chỉ không được để trống";
                rowErrorMessages.Add(error);
                validationResult.Errors.Add(new ImportRowError
                {
                    RowNumber = rowNumber,
                    ColumnName = "Địa chỉ",
                    ErrorMessage = error
                });
                AddRowError(rowErrors, rowNumber, error);
            }

            // Định dạng SĐT / SĐT phụ / MST: cùng quy tắc với form Cơ sở/Doanh nghiệp (trống thì bỏ qua).
            var formatChecks = new (string? Value, string Pattern, string ColumnName, string Error)[]
            {
                (item.Phone, OrganizationPhonePattern, "Số điện thoại", "Số điện thoại không hợp lệ"),
                (item.SecondaryPhone, OrganizationPhonePattern, "Số điện thoại phụ", "Số điện thoại phụ không hợp lệ"),
                (item.TaxCode, OrganizationTaxCodePattern, "Mã số thuế", "Mã số thuế không hợp lệ"),
            };
            foreach (var check in formatChecks)
            {
                if (string.IsNullOrEmpty(check.Value)
                    || System.Text.RegularExpressions.Regex.IsMatch(check.Value, check.Pattern))
                    continue;

                item.IsValid = false;
                rowErrorMessages.Add(check.Error);
                validationResult.Errors.Add(new ImportRowError
                {
                    RowNumber = rowNumber,
                    ColumnName = check.ColumnName,
                    ErrorMessage = check.Error
                });
                AddRowError(rowErrors, rowNumber, check.Error);
            }

            // Check if organization exists
            var organizationKey = StringHelper.NormalizeAndTrim(row.OrganizationName).ToLowerInvariant();
            if (!string.IsNullOrWhiteSpace(organizationKey))
            {
                if (organizationDict.TryGetValue(organizationKey, out var existingOrg))
                {
                    item.IsNewOrganization = false;
                    item.ExistingOrganizationId = existingOrg.Id;
                    updateOrgNames.Add(organizationKey);
                }
                else
                {
                    item.IsNewOrganization = true;
                    newOrgNames.Add(organizationKey);
                }
            }

            // Set combined error message
            if (rowErrorMessages.Count > 0)
            {
                item.Errors = rowErrorMessages;
            }

            result.Items.Add(item);
        }

        result.ValidationResult = validationResult;
        result.ValidationResult.ValidRows = rows.Count - validationResult.Errors.Select(e => e.RowNumber).Distinct().Count();
        result.TotalRows = rows.Count;
        result.ValidRows = result.ValidationResult.ValidRows;
        result.InvalidRows = result.ValidationResult.InvalidRows;
        result.NewOrganizations = newOrgNames.Count;
        result.UpdateOrganizations = updateOrgNames.Count;

        // Generate error file if there are errors
        if (!validationResult.IsValid && rowErrors.Count > 0)
        {
            var errorFileBytes = GenerateOrganizationTestRequestErrorFile(rows, rowErrors, validationResult.Errors);
            result.ErrorFileBase64 = Convert.ToBase64String(errorFileBytes);
            result.ErrorFileName = $"Loi_Import_CoSo_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
        }

        return result;
    }

    public async Task<ImportResultDto> ImportOrganizationTestRequestsAsync(byte[] fileBytes, List<LocationCodeOverride>? codeOverrides = null)
    {
        using var memoryStream = new MemoryStream(fileBytes);
        var preview = await PreviewOrganizationTestRequestsInternalAsync(memoryStream);

        if (!preview.ValidationResult.IsValid)
        {
            return new ImportResultDto
            {
                Success = false,
                TotalRows = preview.ValidationResult.TotalRows,
                Errors = preview.ValidationResult.Errors,
                ErrorFileBase64 = preview.ErrorFileBase64,
                ErrorFileName = preview.ErrorFileName,
                Message = "Dữ liệu không hợp lệ. Vui lòng kiểm tra và sửa lỗi."
            };
        }

        // Apply FE-resolved location code overrides (from new-vn-provinces library)
        if (codeOverrides != null && codeOverrides.Count > 0)
        {
            var overrideDict = codeOverrides.ToDictionary(o => o.RowNumber);
            foreach (var item in preview.Items)
            {
                if (overrideDict.TryGetValue(item.RowNumber, out var ovr))
                {
                    if (!string.IsNullOrWhiteSpace(ovr.ProvinceCode))
                        item.ProvinceCode = ovr.ProvinceCode;
                    if (!string.IsNullOrWhiteSpace(ovr.WardCode))
                        item.WardCode = ovr.WardCode;
                }
            }
        }

        var newOrgCount = 0;
        var updatedOrgCount = 0;

        // Track processed organizations to avoid duplicate operations in same batch
        var processedOrganizations = new Dictionary<string, Organization>(StringComparer.OrdinalIgnoreCase);

        try
        {
            // Load existing organizations
            var existingOrganizations = await _organizationRepository.GetListAsync();
            foreach (var org in existingOrganizations)
            {
                var key = StringHelper.NormalizeAndTrim(org.Name).ToLowerInvariant();
                if (!processedOrganizations.ContainsKey(key))
                {
                    processedOrganizations[key] = org;
                }
            }

            var validItems = preview.Items.Where(i => i.IsValid).ToList();

            // Process all organizations (upsert)
            var processedOrgKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in validItems)
            {
                var organizationKey = StringHelper.NormalizeAndTrim(item.OrganizationName).ToLowerInvariant();

                // Skip if already processed in this batch
                if (processedOrgKeys.Contains(organizationKey))
                    continue;

                processedOrgKeys.Add(organizationKey);

                // Use ProvinceCode/WardCode if found, otherwise fallback to Province/Ward name
                var orgProvinceCode = item.ProvinceCode ?? item.Province;
                var orgWardCode = item.WardCode ?? item.Ward;

                if (processedOrganizations.TryGetValue(organizationKey, out var existingOrg))
                {
                    // Update existing organization
                    existingOrg.ContactPerson = item.ContactPerson;
                    existingOrg.Phone = item.Phone ?? "";
                    existingOrg.SecondaryPhone = item.SecondaryPhone;
                    existingOrg.Address = item.Address;
                    existingOrg.ProvinceCode = orgProvinceCode;
                    existingOrg.WardCode = orgWardCode;
                    existingOrg.TaxCode = item.TaxCode;
                    await _organizationRepository.UpdateAsync(existingOrg);
                    updatedOrgCount++;
                }
                else
                {
                    // Create new organization
                    var organization = new Organization(_guidGenerator.Create(), item.OrganizationName)
                    {
                        ContactPerson = item.ContactPerson,
                        Phone = item.Phone ?? "",
                        SecondaryPhone = item.SecondaryPhone,
                        Address = item.Address,
                        ProvinceCode = orgProvinceCode,
                        WardCode = orgWardCode,
                        TaxCode = item.TaxCode,
                        IsActive = true
                    };
                    await _organizationRepository.InsertAsync(organization);
                    processedOrganizations[organizationKey] = organization;
                    newOrgCount++;
                }
            }

            return new ImportResultDto
            {
                Success = true,
                TotalRows = preview.ValidationResult.TotalRows,
                ImportedRows = newOrgCount + updatedOrgCount,
                Message = $"Import thành công: {newOrgCount} cơ sở mới, {updatedOrgCount} cơ sở cập nhật."
            };
        }
        catch (Exception ex)
        {
            return new ImportResultDto
            {
                Success = false,
                TotalRows = preview.ValidationResult.TotalRows,
                Message = $"Lỗi khi import: {ex.Message}. Đã rollback tất cả thay đổi."
            };
        }
    }

    private List<OrganizationTestRequestImportRow> ReadOrganizationTestRequestExcelRows(Stream fileStream)
    {
        using var workbook = new XLWorkbook(fileStream);
        var worksheet = workbook.Worksheet(1);
        var result = new List<OrganizationTestRequestImportRow>();

        // Find header row and column indices
        var headerRow = worksheet.Row(1);
        var columnMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var cell in headerRow.CellsUsed())
        {
            var headerName = cell.GetString()?.Trim().ToLowerInvariant() ?? "";
            if (!string.IsNullOrEmpty(headerName))
            {
                columnMap[headerName] = cell.Address.ColumnNumber;
            }
        }

        // Find column indices for each field (Organization only)
        int orgNameCol = FindColumnIndex(columnMap, "tên cơ sở/doanh nghiệp", "tên cơ sở", "ten co so", "cơ sở", "co so", "organization", "tên khách hàng", "ten khach hang");
        int contactPersonCol = FindColumnIndex(columnMap, "người liên hệ", "nguoi lien he", "contact person", "contact", "liên hệ", "lien he");
        int phoneCol = FindColumnIndex(columnMap, "số điện thoại", "điện thoại", "dien thoai", "phone", "sđt", "sdt");
        int secondaryPhoneCol = FindColumnIndex(columnMap, "số điện thoại phụ", "sđt phụ", "sdt phu", "secondary phone");
        int addressCol = FindColumnIndex(columnMap, "địa chỉ", "dia chi", "address");
        int provinceCol = FindColumnIndex(columnMap, "tỉnh/thành", "tỉnh/ thành", "tinh/thanh", "tinh/ thanh", "tỉnh thành", "tinh thanh", "province", "tỉnh", "tinh");
        int wardCol = FindColumnIndex(columnMap, "phường/xã", "phường/ xã", "phuong/xa", "phuong/ xa", "phường xã", "phuong xa", "ward", "xã", "xa", "phường", "phuong");
        int taxCodeCol = FindColumnIndex(columnMap, "mã số thuế", "ma so thue", "mst", "tax code", "taxcode");

        // Read data rows (starting from row 2)
        var lastRowUsed = worksheet.LastRowUsed()?.RowNumber() ?? 1;
        for (int rowNum = 2; rowNum <= lastRowUsed; rowNum++)
        {
            var row = worksheet.Row(rowNum);

            // Skip empty rows
            if (!row.CellsUsed().Any())
                continue;

            var importRow = new OrganizationTestRequestImportRow
            {
                OrganizationName = orgNameCol > 0 ? row.Cell(orgNameCol).GetString()?.Trim() ?? "" : "",
                ContactPerson = contactPersonCol > 0 ? row.Cell(contactPersonCol).GetString()?.Trim() ?? "" : "",
                Phone = phoneCol > 0 ? row.Cell(phoneCol).GetString()?.Trim() : null,
                SecondaryPhone = secondaryPhoneCol > 0 ? row.Cell(secondaryPhoneCol).GetString()?.Trim() : null,
                Address = addressCol > 0 ? row.Cell(addressCol).GetString()?.Trim() ?? "" : "",
                Province = provinceCol > 0 ? row.Cell(provinceCol).GetString()?.Trim() ?? "" : "",
                Ward = wardCol > 0 ? row.Cell(wardCol).GetString()?.Trim() ?? "" : "",
                TaxCode = taxCodeCol > 0 ? row.Cell(taxCodeCol).GetString()?.Trim() ?? "" : ""
            };

            result.Add(importRow);
        }

        return result;
    }

    private async Task<string> GenerateCustomerCodeForImportAsync(int offset = 0)
    {
        var today = DateTime.Now;
        var datePrefix = $"CS{today:ddMMyyyy}";

        using (_dataFilter.Disable<ISoftDelete>())
        {
            var query = await _customerRepository.GetQueryableAsync();
            var maxCode = query
                .Where(x => x.Code.StartsWith(datePrefix))
                .Select(x => x.Code)
                .OrderByDescending(x => x)
                .FirstOrDefault();

            int nextNumber = 1;
            if (maxCode != null)
            {
                var numberPart = maxCode.Substring(datePrefix.Length);
                if (int.TryParse(numberPart, out var num))
                {
                    nextNumber = num + 1;
                }
            }

            return $"{datePrefix}{(nextNumber + offset):D3}";
        }
    }

    private async Task<string> GenerateRequestNumberForImportAsync(int offset = 0)
    {
        var today = DateTime.Now;
        var datePrefix = $"YC{today:ddMMyyyy}";

        using (_dataFilter.Disable<ISoftDelete>())
        {
            var query = await _testRequestRepository.GetQueryableAsync();
            var maxCode = query
                .Where(x => x.RequestNumber.StartsWith(datePrefix))
                .Select(x => x.RequestNumber)
                .OrderByDescending(x => x)
                .FirstOrDefault();

            int nextNumber = 1;
            if (maxCode != null)
            {
                var numberPart = maxCode.Substring(datePrefix.Length);
                if (int.TryParse(numberPart, out var num))
                {
                    nextNumber = num + 1;
                }
            }

            return $"{datePrefix}{(nextNumber + offset):D3}";
        }
    }

    private byte[] GenerateOrganizationTestRequestErrorFile(
        List<OrganizationTestRequestImportRow> rows,
        Dictionary<int, List<string>> rowErrors,
        List<ImportRowError> allErrors)
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Import Errors");

        // Column headers
        var columns = new[] {
            "Tên cơ sở/doanh nghiệp", "Địa chỉ", "Tỉnh thành", "Phường xã", "Người liên hệ", "Số điện thoại", "Số điện thoại phụ", "Mã số thuế", "Lỗi"
        };

        // Write header row with styling
        for (int col = 0; col < columns.Length; col++)
        {
            var cell = worksheet.Cell(1, col + 1);
            cell.Value = columns[col];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.LightGray;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }

        // Build error lookup
        var errorColumnsByRow = new Dictionary<int, HashSet<string>>();
        foreach (var error in allErrors)
        {
            if (!errorColumnsByRow.ContainsKey(error.RowNumber))
            {
                errorColumnsByRow[error.RowNumber] = new HashSet<string>();
            }
            errorColumnsByRow[error.RowNumber].Add(error.ColumnName);
        }

        // Write data rows
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var excelRowNumber = i + 2;
            var dataRowNumber = i + 2;

            var hasError = rowErrors.ContainsKey(dataRowNumber);
            var errorColumnsForRow = errorColumnsByRow.GetValueOrDefault(dataRowNumber, new HashSet<string>());

            // Write cells
            WriteCellWithErrorHighlight(worksheet, excelRowNumber, 1, row.OrganizationName ?? "", errorColumnsForRow.Contains("Tên cơ sở"));
            WriteCellWithErrorHighlight(worksheet, excelRowNumber, 2, row.Address ?? "", errorColumnsForRow.Contains("Địa chỉ"));
            WriteCellWithErrorHighlight(worksheet, excelRowNumber, 3, row.Province ?? "", false);
            WriteCellWithErrorHighlight(worksheet, excelRowNumber, 4, row.Ward ?? "", false);
            WriteCellWithErrorHighlight(worksheet, excelRowNumber, 5, row.ContactPerson ?? "", errorColumnsForRow.Contains("Người liên hệ"));
            WriteCellWithErrorHighlight(worksheet, excelRowNumber, 6, row.Phone ?? "", false);
            WriteCellWithErrorHighlight(worksheet, excelRowNumber, 7, row.SecondaryPhone ?? "", false);
            WriteCellWithErrorHighlight(worksheet, excelRowNumber, 8, row.TaxCode ?? "", false);

            // Error column
            var errorCell = worksheet.Cell(excelRowNumber, 9);
            if (rowErrors.TryGetValue(dataRowNumber, out var errors) && errors.Count > 0)
            {
                errorCell.Value = string.Join("; ", errors);
                errorCell.Style.Font.FontColor = XLColor.Red;
                errorCell.Style.Font.Bold = true;
            }

            // Highlight row if has errors
            if (hasError)
            {
                var rowRange = worksheet.Range(excelRowNumber, 1, excelRowNumber, 9);
                rowRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                rowRange.Style.Border.OutsideBorderColor = XLColor.Red;
            }
        }

        // Auto-fit columns
        worksheet.Columns().AdjustToContents();

        // Make error column wider
        if (worksheet.Column(13).Width < 50)
        {
            worksheet.Column(13).Width = 50;
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private void WriteCellWithErrorHighlight(IXLWorksheet worksheet, int row, int col, string value, bool hasError)
    {
        var cell = worksheet.Cell(row, col);
        cell.Value = value;
        if (hasError)
        {
            ApplyErrorStyle(cell);
        }
    }

    #endregion

    #region IndicatorGroup + Indicator Import

    // Template BA 02/12 (Template_NhomChiTieu.xlsx): 4 cột
    //   Tên nhóm chỉ tiêu | Khoa phòng thực hiện (bắt buộc) | Chỉ tiêu (bắt buộc) | Chỉ tiêu phụ
    // Tải template = đổ sẵn dữ liệu hiện có để người nhập biết cái gì đã có.
    // Import CHỈ THÊM MỚI, có lỗi bất kỳ → không ghi gì:
    //   - Tên chỉ tiêu trùng toàn hệ thống (cả chỉ tiêu phụ) / trùng trong file → lỗi.
    //   - Riêng chỉ tiêu ĐÃ CÓ + chỉ tiêu phụ MỚI (đúng nhóm/khoa phòng) → thêm chỉ tiêu phụ cho chỉ tiêu đó.
    private static readonly string[] IndicatorGroupTemplateHeaders =
    {
        "Tên nhóm chỉ tiêu",
        "Khoa phòng thực hiện",
        "Chỉ tiêu",
        "Chỉ tiêu phụ"
    };

    public async Task<byte[]> GetIndicatorGroupTemplateAsync()
    {
        var groups = await _indicatorGroupRepository.GetListAsync();
        var groupNameById = groups.ToDictionary(g => g.Id, g => g.Name);

        var labs = await _laboratoryRepository.GetListAsync();
        var labNameById = await GetAdminLaboratoryNamesAsync(labs);

        // Cả chỉ tiêu đang ngừng cũng xuất — import so trùng với toàn bộ chỉ tiêu chưa xóa
        var indicators = await _indicatorRepository.GetListAsync();
        var subsByParent = indicators
            .Where(i => i.ParentIndicatorId.HasValue)
            .GroupBy(i => i.ParentIndicatorId!.Value)
            .ToDictionary(g => g.Key, g => g.OrderBy(i => i.SortOrder).ThenBy(i => i.Name).ToList());

        string GroupName(Indicator ind)
            => ind.IndicatorGroupId.HasValue && groupNameById.TryGetValue(ind.IndicatorGroupId.Value, out var n) ? n : "";

        var parents = indicators
            .Where(i => !i.ParentIndicatorId.HasValue)
            .OrderBy(i => string.IsNullOrEmpty(GroupName(i)) ? 1 : 0) // chỉ tiêu chưa phân nhóm xuống cuối
            .ThenBy(GroupName)
            .ThenBy(i => labNameById.GetValueOrDefault(i.LaboratoryId) ?? "")
            .ThenBy(i => i.SortOrder)
            .ThenBy(i => i.Name)
            .ToList();

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Data");

        for (int i = 0; i < IndicatorGroupTemplateHeaders.Length; i++)
            worksheet.Cell(1, i + 1).Value = IndicatorGroupTemplateHeaders[i];
        // Cột bắt buộc chữ đỏ như template BA
        worksheet.Cell(1, 2).Style.Font.FontColor = XLColor.Red;
        worksheet.Cell(1, 3).Style.Font.FontColor = XLColor.Red;

        void WriteName(IXLCell cell, Indicator ind)
        {
            if (!string.IsNullOrEmpty(ind.FormattedName) && ind.FormattedName.Contains('<'))
                WriteHtmlToCell(cell, ind.FormattedName);
            else
                cell.Value = ind.Name ?? "";
        }

        var rowNum = 2;
        foreach (var parent in parents)
        {
            var groupName = GroupName(parent);
            var deptName = labNameById.GetValueOrDefault(parent.LaboratoryId) ?? "";
            var subs = subsByParent.GetValueOrDefault(parent.Id);

            // Chỉ tiêu có chỉ tiêu phụ: mỗi chỉ tiêu phụ 1 dòng (lặp lại tên cha), giống template cũ
            var subRows = subs is { Count: > 0 } ? subs.Cast<Indicator?>().ToList() : new List<Indicator?> { null };
            foreach (var sub in subRows)
            {
                worksheet.Cell(rowNum, 1).Value = groupName;
                worksheet.Cell(rowNum, 2).Value = deptName;
                WriteName(worksheet.Cell(rowNum, 3), parent);
                if (sub != null)
                    WriteName(worksheet.Cell(rowNum, 4), sub);
                rowNum++;
            }
        }

        worksheet.Column(1).Width = 45;
        worksheet.Column(2).Width = 22;
        worksheet.Column(3).Width = 60;
        worksheet.Column(4).Width = 30;
        worksheet.SheetView.FreezeRows(1);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public async Task<IndicatorGroupImportPreviewDto> PreviewIndicatorGroupsAsync(byte[] fileBytes)
    {
        using var memoryStream = new MemoryStream(fileBytes);
        return await PreviewIndicatorGroupsInternalAsync(memoryStream);
    }

    private async Task<IndicatorGroupImportPreviewDto> PreviewIndicatorGroupsInternalAsync(MemoryStream memoryStream)
    {
        var rows = ReadIndicatorGroupExcelRows(memoryStream);

        var rowErrors = new Dictionary<int, List<string>>();
        var validationResult = new ImportValidationResult { TotalRows = rows.Count };

        var groups = await _indicatorGroupRepository.GetListAsync();
        var groupByKey = groups
            .GroupBy(g => AdminKey(g.Name))
            .ToDictionary(g => g.Key, g => g.First());

        var labs = await _laboratoryRepository.GetListAsync();
        var labNameById = await GetAdminLaboratoryNamesAsync(labs);
        var labIdByKey = labNameById
            .GroupBy(x => AdminKey(x.Value))
            .ToDictionary(g => g.Key, g => g.First().Key);

        // Trùng tên: so với TOÀN BỘ chỉ tiêu chưa xóa trong hệ thống (cả cha lẫn phụ), kể cả đang ngừng
        var indicators = await _indicatorRepository.GetListAsync();
        var indicatorById = indicators.ToDictionary(i => i.Id);
        var existingParentsByKey = indicators
            .Where(i => !i.ParentIndicatorId.HasValue)
            .GroupBy(i => AdminKey(i.Name))
            .ToDictionary(g => g.Key, g => g.ToList());
        // Tên chỉ tiêu phụ đang có → tên chỉ tiêu cha của nó (để báo lỗi rõ ràng)
        var existingSubParentNameByKey = indicators
            .Where(i => i.ParentIndicatorId.HasValue)
            .GroupBy(i => AdminKey(i.Name))
            .ToDictionary(g => g.Key, g => indicatorById.TryGetValue(g.First().ParentIndicatorId!.Value, out var p) ? p.Name : "");
        var existingSubKeysByParent = indicators
            .Where(i => i.ParentIndicatorId.HasValue)
            .GroupBy(i => i.ParentIndicatorId!.Value)
            .ToDictionary(g => g.Key, g => g.Select(s => AdminKey(s.Name)).ToHashSet());

        string ExistingGroupKey(Indicator ind)
            => ind.IndicatorGroupId.HasValue
                ? AdminKey(groups.FirstOrDefault(g => g.Id == ind.IndicatorGroupId.Value)?.Name)
                : "";
        string ExistingLabKey(Indicator ind) => AdminKey(labNameById.GetValueOrDefault(ind.LaboratoryId));

        // Theo dõi chỉ tiêu cha đã khai báo trong file (nhiều dòng cùng cha = nhiều chỉ tiêu phụ)
        var parentInFile = new Dictionary<string, (int RowNumber, string GroupKey, string LabKey, bool HasSub, Dictionary<string, int> SubRows)>();

        var result = new IndicatorGroupImportPreviewDto();
        var newParentKeys = new HashSet<string>();
        var newSubKeys = new HashSet<string>();

        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var rowNumber = row.RowNumber;

            var item = new IndicatorGroupImportPreviewItem
            {
                RowNumber = rowNumber,
                IndicatorGroupName = CleanImportName(row.IndicatorGroupName),
                DepartmentName = CleanImportName(row.DepartmentName),
                IndicatorName = CleanImportName(row.IndicatorName),
                FormattedIndicatorName = CleanImportFormattedName(row.FormattedIndicatorName),
                SubIndicatorName = string.IsNullOrWhiteSpace(row.SubIndicatorName) ? null : CleanImportName(row.SubIndicatorName),
                FormattedSubIndicatorName = string.IsNullOrWhiteSpace(row.SubIndicatorName) ? null : CleanImportFormattedName(row.FormattedSubIndicatorName),
                HasSubIndicator = !string.IsNullOrWhiteSpace(row.SubIndicatorName),
                IsNewIndicator = true,
                IsValid = true
            };

            void AddError(string columnName, string message, string? value = null)
            {
                item.IsValid = false;
                item.Errors.Add(message);
                validationResult.Errors.Add(new ImportRowError
                {
                    RowNumber = rowNumber,
                    ColumnName = columnName,
                    ErrorMessage = message,
                    Value = value
                });
                AddRowError(rowErrors, rowNumber, message);
            }

            // Nhóm chỉ tiêu: không bắt buộc, nhưng có nhập thì phải có trong danh mục (không tự tạo)
            var groupKey = AdminKey(row.IndicatorGroupName);
            if (!string.IsNullOrEmpty(groupKey))
            {
                if (groupByKey.TryGetValue(groupKey, out var group))
                {
                    item.ExistingIndicatorGroupId = group.Id;
                    item.IsNewIndicatorGroup = false;
                }
                else
                {
                    AddError("Tên nhóm chỉ tiêu", $"Nhóm chỉ tiêu '{item.IndicatorGroupName}' không tồn tại trong danh mục", item.IndicatorGroupName);
                }
            }

            // Khoa phòng thực hiện: bắt buộc
            var deptKey = AdminKey(row.DepartmentName);
            if (string.IsNullOrEmpty(deptKey))
            {
                AddError("Khoa phòng thực hiện", "Khoa phòng thực hiện không được để trống");
            }
            else if (labIdByKey.TryGetValue(deptKey, out var labId))
            {
                item.DepartmentId = labId;
            }
            else
            {
                item.IsDepartmentInvalid = true;
                AddError("Khoa phòng thực hiện", $"Khoa phòng '{item.DepartmentName}' không tồn tại trong hệ thống", item.DepartmentName);
            }

            // Chỉ tiêu: bắt buộc + không trùng
            var parentKey = AdminKey(row.IndicatorName);
            var subKey = AdminKey(row.SubIndicatorName);

            // Độ dài tối đa theo DB (Name varchar(256), FormattedName varchar(1000)) — báo ngay, tránh lỗi 500 khi lưu
            CheckNameLength("Chỉ tiêu", "Tên chỉ tiêu", item.IndicatorName, item.FormattedIndicatorName);
            if (item.HasSubIndicator)
                CheckNameLength("Chỉ tiêu phụ", "Tên chỉ tiêu phụ", item.SubIndicatorName, item.FormattedSubIndicatorName);

            if (!string.IsNullOrEmpty(subKey) && subKey == parentKey)
            {
                AddError("Chỉ tiêu phụ", $"Chỉ tiêu phụ '{item.SubIndicatorName}' trùng tên với chỉ tiêu", item.SubIndicatorName);
            }

            if (string.IsNullOrEmpty(parentKey))
            {
                AddError("Chỉ tiêu", "Chỉ tiêu không được để trống");
            }
            else if (existingParentsByKey.TryGetValue(parentKey, out var existingParents))
            {
                // Chỉ tiêu đã có: chỉ được thêm CHỈ TIÊU PHỤ MỚI cho nó; không có chỉ tiêu phụ → trùng
                if (string.IsNullOrEmpty(subKey))
                {
                    AddError("Chỉ tiêu", $"Chỉ tiêu '{item.IndicatorName}' đã tồn tại trong hệ thống", item.IndicatorName);
                }
                else
                {
                    // Khớp đúng chỉ tiêu đang có theo nhóm + khoa phòng (phòng khi trùng tên ở nhiều khoa)
                    var matched = existingParents
                        .Where(p => ExistingGroupKey(p) == groupKey && ExistingLabKey(p) == deptKey)
                        .ToList();
                    if (matched.Count != 1)
                    {
                        var current = existingParents[0];
                        var currentGroup = string.IsNullOrEmpty(ExistingGroupKey(current))
                            ? "Chưa phân nhóm"
                            : groups.First(g => g.Id == current.IndicatorGroupId).Name;
                        AddError("Chỉ tiêu", matched.Count == 0
                            ? $"Chỉ tiêu '{item.IndicatorName}' đã có trong hệ thống với nhóm '{currentGroup}', khoa phòng '{labNameById.GetValueOrDefault(current.LaboratoryId)}' — nhóm/khoa phòng trong file phải giống hệ thống"
                            : $"Có nhiều chỉ tiêu '{item.IndicatorName}' cùng nhóm/khoa phòng trong hệ thống, không xác định được chỉ tiêu để thêm chỉ tiêu phụ",
                            item.IndicatorName);
                    }
                    else
                    {
                        var parent = matched[0];
                        item.IsNewIndicator = false;
                        item.ExistingIndicatorId = parent.Id;
                        if (existingSubKeysByParent.TryGetValue(parent.Id, out var subKeys) && subKeys.Contains(subKey))
                        {
                            AddError("Chỉ tiêu phụ", $"Chỉ tiêu phụ '{item.SubIndicatorName}' của chỉ tiêu '{item.IndicatorName}' đã tồn tại trong hệ thống", item.SubIndicatorName);
                        }
                    }
                    TrackParentInFile();
                }
            }
            else if (existingSubParentNameByKey.TryGetValue(parentKey, out var ownerName))
            {
                AddError("Chỉ tiêu", $"Chỉ tiêu '{item.IndicatorName}' đã tồn tại trong hệ thống (là chỉ tiêu phụ của '{ownerName}')", item.IndicatorName);
            }
            else
            {
                TrackParentInFile();
            }

            // Cùng tên cha ở nhiều dòng chỉ hợp lệ khi các dòng đều khai báo chỉ tiêu phụ (khác nhau), cùng nhóm/khoa phòng
            void TrackParentInFile()
            {
                if (!parentInFile.TryGetValue(parentKey, out var first))
                {
                    var subRows = new Dictionary<string, int>();
                    if (!string.IsNullOrEmpty(subKey)) subRows[subKey] = rowNumber;
                    parentInFile[parentKey] = (rowNumber, groupKey, deptKey, !string.IsNullOrEmpty(subKey), subRows);
                    return;
                }
                if (!first.HasSub || string.IsNullOrEmpty(subKey))
                {
                    AddError("Chỉ tiêu", $"Chỉ tiêu '{item.IndicatorName}' trùng với dòng {first.RowNumber}", item.IndicatorName);
                    return;
                }
                if (first.GroupKey != groupKey || first.LabKey != deptKey)
                {
                    AddError("Chỉ tiêu", $"Chỉ tiêu '{item.IndicatorName}' khác nhóm/khoa phòng so với dòng {first.RowNumber}", item.IndicatorName);
                }
                if (first.SubRows.TryGetValue(subKey, out var firstSubRow))
                {
                    AddError("Chỉ tiêu phụ", $"Chỉ tiêu phụ '{item.SubIndicatorName}' trùng với dòng {firstSubRow}", item.SubIndicatorName);
                }
                else
                {
                    first.SubRows[subKey] = rowNumber;
                }
            }

            void CheckNameLength(string column, string label, string? name, string? formatted)
            {
                if ((name?.Length ?? 0) > IndicatorNameMaxLength)
                    AddError(column, $"{label} tối đa {IndicatorNameMaxLength} ký tự (hiện {name!.Length} ký tự)", name);
                else if ((formatted?.Length ?? 0) > IndicatorFormattedNameMaxLength)
                    AddError(column, $"{label} có định dạng (in đậm/nghiêng/chỉ số trên-dưới) quá dài: tối đa {IndicatorFormattedNameMaxLength} ký tự (hiện {formatted!.Length}), vui lòng bớt định dạng", name);
            }

            if (item.IsValid)
            {
                if (item.IsNewIndicator) newParentKeys.Add(parentKey);
                if (item.HasSubIndicator)
                {
                    item.IsNewSubIndicator = true;
                    newSubKeys.Add($"{parentKey}|{subKey}");
                }
            }

            result.Items.Add(item);
        }

        result.ValidationResult = validationResult;
        result.ValidationResult.ValidRows = rows.Count - validationResult.Errors.Select(e => e.RowNumber).Distinct().Count();
        result.TotalRows = rows.Count;
        result.ValidRows = result.ValidationResult.ValidRows;
        result.InvalidRows = result.ValidationResult.InvalidRows;
        result.NewIndicators = newParentKeys.Count;
        result.NewSubIndicators = newSubKeys.Count;

        if (!validationResult.IsValid && rowErrors.Count > 0)
        {
            var errorFileBytes = GenerateIndicatorGroupErrorFile(rows, rowErrors);
            result.ErrorFileBase64 = Convert.ToBase64String(errorFileBytes);
            result.ErrorFileName = $"Loi_Import_ChiTieu_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
        }

        return result;
    }

    public async Task<ImportResultDto> ImportIndicatorGroupsAsync(byte[] fileBytes)
    {
        using var memoryStream = new MemoryStream(fileBytes);
        var preview = await PreviewIndicatorGroupsInternalAsync(memoryStream);

        if (!preview.ValidationResult.IsValid)
        {
            return new ImportResultDto
            {
                Success = false,
                TotalRows = preview.ValidationResult.TotalRows,
                Errors = preview.ValidationResult.Errors,
                ErrorFileBase64 = preview.ErrorFileBase64,
                ErrorFileName = preview.ErrorFileName,
                Message = "Dữ liệu không hợp lệ. Vui lòng kiểm tra và sửa lỗi."
            };
        }

        if (preview.Items.Count == 0)
        {
            return new ImportResultDto
            {
                Success = false,
                TotalRows = 0,
                Message = "File không có dòng dữ liệu nào."
            };
        }

        // Mã CT-xxx tiếp theo (tính cả chỉ tiêu đã xóa mềm để không cấp lại mã cũ)
        int indicatorNextSequence;
        using (_dataFilter.Disable<ISoftDelete>())
        {
            var codes = (await _indicatorRepository.GetQueryableAsync())
                .Where(x => x.Code != null && x.Code.StartsWith("CT-"))
                .Select(x => x.Code)
                .ToList();
            indicatorNextSequence = codes
                .Select(code => int.TryParse(code.Replace("CT-", ""), out var num) ? num : 0)
                .DefaultIfEmpty(0)
                .Max() + 1;
        }

        var parentByKey = new Dictionary<string, Indicator>();
        var createdParentCount = 0;
        var createdSubCount = 0;

        // Chỉ tiêu đã có được thêm chỉ tiêu phụ mới (BA 02/12 phương án B) + thứ tự tiếp theo của chỉ tiêu phụ
        var existingParentIds = preview.Items
            .Where(x => x.ExistingIndicatorId.HasValue)
            .Select(x => x.ExistingIndicatorId!.Value)
            .Distinct()
            .ToList();
        var nextSubOrderByParent = new Dictionary<Guid, int>();
        if (existingParentIds.Count > 0)
        {
            var existingParents = await _indicatorRepository.GetListAsync(x => existingParentIds.Contains(x.Id));
            foreach (var p in existingParents)
                parentByKey[p.Id.ToString()] = p;

            var subQuery = await _indicatorRepository.GetQueryableAsync();
            var maxOrders = subQuery
                .Where(x => x.ParentIndicatorId != null && existingParentIds.Contains(x.ParentIndicatorId.Value))
                .GroupBy(x => x.ParentIndicatorId!.Value)
                .Select(g => new { ParentId = g.Key, Max = g.Max(x => x.SortOrder) })
                .ToList();
            foreach (var m in maxOrders)
                nextSubOrderByParent[m.ParentId] = m.Max + 1;
        }

        foreach (var item in preview.Items)
        {
            var parentKey = item.ExistingIndicatorId?.ToString() ?? AdminKey(item.IndicatorName);
            if (!parentByKey.TryGetValue(parentKey, out var parent))
            {
                parent = new Indicator(
                    _guidGenerator.Create(),
                    _codeGenerator.GenerateCode("CT", indicatorNextSequence - 1),
                    item.IndicatorName,
                    item.ExistingIndicatorGroupId,
                    item.DepartmentId!.Value)
                {
                    // Giữ định dạng rich text (in đậm/nghiêng/chỉ số trên-dưới) từ Excel
                    FormattedName = !string.IsNullOrWhiteSpace(item.FormattedIndicatorName)
                        ? item.FormattedIndicatorName
                        : item.IndicatorName
                };
                indicatorNextSequence++;
                await _indicatorRepository.InsertAsync(parent);
                parentByKey[parentKey] = parent;
                createdParentCount++;
            }

            if (item.HasSubIndicator && !string.IsNullOrWhiteSpace(item.SubIndicatorName))
            {
                var subOrder = nextSubOrderByParent.GetValueOrDefault(parent.Id, 1);
                nextSubOrderByParent[parent.Id] = subOrder + 1;

                var sub = new Indicator(
                    _guidGenerator.Create(),
                    _codeGenerator.GenerateCode("CT", indicatorNextSequence - 1),
                    item.SubIndicatorName,
                    parent.IndicatorGroupId,
                    parent.LaboratoryId,
                    parent.Id)
                {
                    FormattedName = !string.IsNullOrWhiteSpace(item.FormattedSubIndicatorName)
                        ? item.FormattedSubIndicatorName
                        : item.SubIndicatorName,
                    SortOrder = subOrder
                };
                indicatorNextSequence++;
                await _indicatorRepository.InsertAsync(sub);
                createdSubCount++;
            }
        }

        var messageParts = new List<string> { $"{createdParentCount} chỉ tiêu mới" };
        if (createdSubCount > 0) messageParts.Add($"{createdSubCount} chỉ tiêu phụ mới");

        return new ImportResultDto
        {
            Success = true,
            TotalRows = preview.ValidationResult.TotalRows,
            ImportedRows = preview.Items.Count,
            Message = $"Import thành công: {string.Join(", ", messageParts)}."
        };
    }

    private List<IndicatorGroupImportRow> ReadIndicatorGroupExcelRows(Stream fileStream)
    {
        // .xls / file hỏng → báo lỗi thân thiện thay vì 500
        using var workbook = OpenUploadedWorkbook(fileStream);
        // Ưu tiên sheet "Data" của template — người dùng có thể thêm sheet ghi chú phía trước
        var worksheet = workbook.Worksheets.FirstOrDefault(w => AdminKey(w.Name) == "data") ?? workbook.Worksheet(1);
        var result = new List<IndicatorGroupImportRow>();

        var columnMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var cell in worksheet.Row(1).CellsUsed())
        {
            var headerName = AdminKey(cell.GetString());
            if (!string.IsNullOrEmpty(headerName))
                columnMap[headerName] = cell.Address.ColumnNumber;
        }

        int groupNameCol = FindColumnIndex(columnMap, "tên nhóm chỉ tiêu", "ten nhom chi tieu", "nhóm chỉ tiêu", "nhom chi tieu");
        int departmentCol = FindColumnIndex(columnMap, "khoa phòng thực hiện", "khoa phong thuc hien", "khoa phòng", "khoa phong");
        int indicatorCol = FindColumnIndex(columnMap, "chỉ tiêu", "chi tieu", "tên chỉ tiêu", "ten chi tieu");
        int subIndicatorCol = FindColumnIndex(columnMap, "chỉ tiêu phụ", "chi tieu phu");

        if (indicatorCol <= 0)
        {
            throw new UserFriendlyException("File không đúng template: thiếu cột 'Chỉ tiêu'. Vui lòng tải template mới.");
        }

        // Ô bị gộp (merge) qua nhiều dòng: các dòng sau lấy giá trị ô đầu vùng gộp
        static IXLCell Src(IXLCell cell) => cell.IsMerged() ? cell.MergedRange().FirstCell() : cell;

        var lastRowUsed = worksheet.LastRowUsed()?.RowNumber() ?? 1;
        for (int rowNum = 2; rowNum <= lastRowUsed; rowNum++)
        {
            var row = worksheet.Row(rowNum);
            if (!row.CellsUsed().Any())
                continue;

            var indicatorCell = Src(row.Cell(indicatorCol));
            var subCell = subIndicatorCol > 0 ? Src(row.Cell(subIndicatorCol)) : null;
            var importRow = new IndicatorGroupImportRow
            {
                RowNumber = rowNum,
                IndicatorGroupName = groupNameCol > 0 ? Src(row.Cell(groupNameCol)).GetString()?.Trim() ?? "" : "",
                DepartmentName = departmentCol > 0 ? Src(row.Cell(departmentCol)).GetString()?.Trim() : null,
                IndicatorName = indicatorCell.GetString()?.Trim() ?? "",
                FormattedIndicatorName = GetCellRichTextAsHtml(indicatorCell),
                SubIndicatorName = subCell?.GetString()?.Trim(),
                FormattedSubIndicatorName = subCell != null ? GetCellRichTextAsHtml(subCell) : null,
            };

            if (string.IsNullOrWhiteSpace(importRow.IndicatorGroupName) &&
                string.IsNullOrWhiteSpace(importRow.DepartmentName) &&
                string.IsNullOrWhiteSpace(importRow.IndicatorName) &&
                string.IsNullOrWhiteSpace(importRow.SubIndicatorName))
            {
                continue;
            }

            result.Add(importRow);
        }

        return result;
    }

    private byte[] GenerateIndicatorGroupErrorFile(
        List<IndicatorGroupImportRow> rows,
        Dictionary<int, List<string>> rowErrors)
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.AddWorksheet("Lỗi Import");

        worksheet.Cell(1, 1).Value = "Dòng";
        for (int i = 0; i < IndicatorGroupTemplateHeaders.Length; i++)
            worksheet.Cell(1, i + 2).Value = IndicatorGroupTemplateHeaders[i];
        const int errorCol = 6;
        worksheet.Cell(1, errorCol).Value = "Lỗi";

        var headerRange = worksheet.Range(1, 1, 1, errorCol);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;

        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var dataRow = i + 2;

            worksheet.Cell(dataRow, 1).Value = row.RowNumber;
            worksheet.Cell(dataRow, 2).Value = row.IndicatorGroupName;
            worksheet.Cell(dataRow, 3).Value = row.DepartmentName ?? "";
            worksheet.Cell(dataRow, 4).Value = row.IndicatorName;
            worksheet.Cell(dataRow, 5).Value = row.SubIndicatorName ?? "";

            if (rowErrors.TryGetValue(row.RowNumber, out var errorList))
            {
                worksheet.Cell(dataRow, errorCol).Value = string.Join("; ", errorList);
                worksheet.Range(dataRow, 1, dataRow, errorCol).Style.Fill.BackgroundColor = XLColor.LightPink;
            }
        }

        worksheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    #endregion

    #region Admin Indicator Import (cột Action: A = thêm, U = sửa, D = xóa — khớp theo ID)

    private const string AdminIndicatorActionAdd = "A";
    private const string AdminIndicatorActionUpdate = "U";
    private const string AdminIndicatorActionDelete = "D";

    /// <summary>Cột của template admin chỉ tiêu, xác định theo tiêu đề (không theo vị trí).</summary>
    private sealed class AdminIndicatorColumns
    {
        public int HeaderRow { get; set; }
        public int Id { get; set; }
        public int Group { get; set; }
        public int Name { get; set; }
        public int Action { get; set; }
        public int Laboratory { get; set; }
    }

    /// <summary>Độ dài tối đa cột Name của TestMethod / SpecimenType (HasMaxLength(256) trong DbContext).</summary>
    private const int MasterDataNameMaxLength = 256;

    /// <summary>Mở file Excel tải lên; file hỏng / không phải .xlsx (vd .xls đổi đuôi) → báo lỗi thân thiện thay vì 500.</summary>
    private static XLWorkbook OpenUploadedWorkbook(Stream stream)
    {
        try
        {
            return new XLWorkbook(stream);
        }
        catch (Exception ex) when (ex is not UserFriendlyException)
        {
            throw new UserFriendlyException("Không đọc được file Excel: file bị hỏng hoặc không phải định dạng .xlsx. Vui lòng mở file bằng Excel, lưu lại dạng .xlsx rồi thử lại.");
        }
    }

    private void EnsureAdminRole()
    {
        if (!CurrentUser.IsInRole(AppConstants.RoleAdmin))
            throw new Volo.Abp.Authorization.AbpAuthorizationException("Chỉ admin mới được sử dụng chức năng này");
    }

    /// <summary>Khóa so khớp: chuẩn hóa Unicode, gộp khoảng trắng thừa, không phân biệt hoa/thường.</summary>
    private static string AdminKey(string? value)
        => System.Text.RegularExpressions.Regex.Replace(StringHelper.NormalizeAndTrim(value), @"\s+", " ").ToLowerInvariant();

    /// <summary>Độ dài tối đa cột Name / FormattedName của AppIndicators.</summary>
    private const int IndicatorNameMaxLength = 256;
    private const int IndicatorFormattedNameMaxLength = 1000;

    /// <summary>Tên để lưu từ ô Excel: chuẩn hóa Unicode (NFC), bỏ khoảng trắng đầu/cuối, gộp khoảng trắng thừa bên trong.</summary>
    private static string CleanImportName(string? value)
        => System.Text.RegularExpressions.Regex.Replace(StringHelper.NormalizeAndTrim(value), @"\s+", " ");

    /// <summary>Tên có định dạng HTML từ ô Excel: chuẩn hóa như <see cref="CleanImportName"/> (giữ nguyên thẻ HTML).</summary>
    private static string? CleanImportFormattedName(string? html)
        => string.IsNullOrWhiteSpace(html) ? null : CleanImportName(html);

    /// <summary>Tên thuần (bỏ thẻ HTML định dạng chỉ số trên/dưới) để lưu vào Indicator.Name.</summary>
    private static string AdminPlainName(string? html)
        => StringHelper.NormalizeAndTrim(System.Web.HttpUtility.HtmlDecode(
            System.Text.RegularExpressions.Regex.Replace(html ?? "", "<[^>]+>", "")));

    /// <summary>Tên khoa phòng = Department.Name của Laboratory.</summary>
    private async Task<Dictionary<Guid, string>> GetAdminLaboratoryNamesAsync(List<Laboratory> labs)
    {
        var deptIds = labs.Select(l => l.DepartmentId).Distinct().ToList();
        var depts = await _departmentRepository.GetListAsync(d => deptIds.Contains(d.Id));
        var deptNames = depts.ToDictionary(d => d.Id, d => d.Name ?? "");
        return labs.ToDictionary(l => l.Id, l => deptNames.GetValueOrDefault(l.DepartmentId, ""));
    }

    public async Task<byte[]> GetAdminIndicatorGroupTemplateAsync()
    {
        EnsureAdminRole();

        var groups = await _indicatorGroupRepository.GetListAsync();
        var groupDict = groups.Where(g => g.IsActive).ToDictionary(g => g.Id, g => g.Name ?? "");

        var labs = await _laboratoryRepository.GetListAsync();
        var labNames = await GetAdminLaboratoryNamesAsync(labs);

        var indicators = (await _indicatorRepository.GetListAsync())
            .Where(i => i.IsActive && (!i.IndicatorGroupId.HasValue || groupDict.ContainsKey(i.IndicatorGroupId.Value)))
            .OrderBy(i => i.IndicatorGroupId).ThenBy(i => i.SortOrder).ThenBy(i => i.Name)
            .ToList();

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Data");

        string[] headers = { "ID chỉ tiêu", "Nhóm chỉ tiêu", "Tên chỉ tiêu", "Khoa phòng", "Action" };
        for (int c = 1; c <= headers.Length; c++)
        {
            worksheet.Cell(1, c).Value = headers[c - 1];
            worksheet.Cell(1, c).Style.Font.Bold = true;
            worksheet.Cell(1, c).Style.Fill.BackgroundColor = XLColor.LightGray;
        }

        var rowNum = 2;
        foreach (var ind in indicators)
        {
            worksheet.Cell(rowNum, 1).Value = ind.Id.ToString();
            worksheet.Cell(rowNum, 1).Style.Fill.BackgroundColor = XLColor.FromArgb(240, 240, 240);
            worksheet.Cell(rowNum, 2).Value = ind.IndicatorGroupId.HasValue ? groupDict[ind.IndicatorGroupId.Value] : "";

            var nameToExport = ind.FormattedName ?? ind.Name ?? "";
            if (nameToExport.Contains('<'))
                WriteHtmlToCell(worksheet.Cell(rowNum, 3), nameToExport);
            else
                worksheet.Cell(rowNum, 3).Value = nameToExport;

            worksheet.Cell(rowNum, 4).Value = labNames.GetValueOrDefault(ind.LaboratoryId, "");
            rowNum++;
        }

        // Danh sách chọn: Action (A/U/D), Nhóm chỉ tiêu, Khoa phòng
        var listSheet = workbook.AddWorksheet("_Lists");
        listSheet.Cell(1, 1).Value = AdminIndicatorActionAdd;
        listSheet.Cell(2, 1).Value = AdminIndicatorActionUpdate;
        listSheet.Cell(3, 1).Value = AdminIndicatorActionDelete;
        var groupNames = groupDict.Values.Where(n => !string.IsNullOrWhiteSpace(n)).Distinct().OrderBy(n => n).ToList();
        for (int i = 0; i < groupNames.Count; i++) listSheet.Cell(i + 1, 2).Value = groupNames[i];
        var activeLabNames = labs.Where(l => l.IsActive).Select(l => labNames[l.Id])
            .Where(n => !string.IsNullOrWhiteSpace(n)).Distinct().OrderBy(n => n).ToList();
        for (int i = 0; i < activeLabNames.Count; i++) listSheet.Cell(i + 1, 3).Value = activeLabNames[i];
        listSheet.Hide();

        var lastDataRow = Math.Max(rowNum + 500, 1000);
        worksheet.Range(2, 5, lastDataRow, 5).CreateDataValidation().List("'_Lists'!$A$1:$A$3", true);
        if (groupNames.Count > 0)
        {
            var groupValidation = worksheet.Range(2, 2, lastDataRow, 2).CreateDataValidation();
            groupValidation.List($"'_Lists'!$B$1:$B${groupNames.Count}", true);
            groupValidation.ShowErrorMessage = false;
        }
        if (activeLabNames.Count > 0)
        {
            var labValidation = worksheet.Range(2, 4, lastDataRow, 4).CreateDataValidation();
            labValidation.List($"'_Lists'!$C$1:$C${activeLabNames.Count}", true);
            labValidation.ShowErrorMessage = false;
        }

        worksheet.Columns().AdjustToContents();
        worksheet.Column(5).Width = 10;
        worksheet.SheetView.FreezeRows(1);
        worksheet.Range(1, 1, Math.Max(rowNum - 1, 1), headers.Length).SetAutoFilter();

        var guide = workbook.AddWorksheet("Hướng dẫn");
        string[] guideLines =
        {
            "Cột Action: chỉ những dòng có Action mới được xử lý, dòng để trống Action sẽ bỏ qua.",
            "A = Thêm chỉ tiêu mới: để trống ID chỉ tiêu; nhập Tên chỉ tiêu, Nhóm chỉ tiêu (để trống = Chưa phân nhóm), Khoa phòng (để trống = lấy theo khoa phòng của nhóm nếu cả nhóm cùng 1 khoa phòng). Trùng tên + nhóm + khoa phòng với chỉ tiêu đã có → bỏ qua (Đã có).",
            "U = Sửa chỉ tiêu theo ID: cập nhật Tên chỉ tiêu, Nhóm chỉ tiêu (để trống = Chưa phân nhóm), Khoa phòng (để trống = giữ nguyên). Đổi nhóm/khoa phòng của chỉ tiêu cha sẽ áp dụng cho cả chỉ tiêu phụ; dòng chỉ tiêu phụ chỉ sửa được tên (nhóm, khoa phòng luôn theo chỉ tiêu cha).",
            "D = Xóa chỉ tiêu theo ID (xóa mềm, phiếu cũ vẫn hiển thị đúng). Xóa chỉ tiêu cha sẽ xóa luôn các chỉ tiêu phụ.",
            "Nhóm chỉ tiêu và Khoa phòng phải có sẵn trong danh mục (không tự tạo mới).",
            "Nếu file còn dòng lỗi thì không dòng nào được lưu. Sửa lỗi theo màn hình xem trước rồi nhập lại.",
            "Tên chỉ tiêu giữ định dạng chỉ số trên/dưới (vd: C₂H₄Cl₂) theo định dạng ô Excel.",
        };
        guide.Cell(1, 1).Value = "Hướng dẫn nhập danh sách chỉ tiêu (Admin)";
        guide.Cell(1, 1).Style.Font.Bold = true;
        for (int i = 0; i < guideLines.Length; i++) guide.Cell(i + 3, 1).Value = guideLines[i];
        guide.Column(1).Width = 140;
        guide.Column(1).Style.Alignment.WrapText = true;

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public async Task<AdminIndicatorNamePreviewDto> PreviewAdminIndicatorGroupsAsync(byte[] fileBytes)
    {
        EnsureAdminRole();

        using var memoryStream = new MemoryStream(fileBytes);
        return await PreviewAdminIndicatorNamesInternalAsync(memoryStream);
    }

    /// <summary>
    /// Tìm sheet + dòng tiêu đề chứa cột "Tên chỉ tiêu" (10 dòng đầu), map các cột theo tiêu đề.
    /// </summary>
    private static (IXLWorksheet Sheet, AdminIndicatorColumns Columns) FindAdminIndicatorColumns(XLWorkbook workbook)
    {
        foreach (var ws in workbook.Worksheets.Where(w => w.Visibility == XLWorksheetVisibility.Visible))
        {
            var lastCol = ws.LastColumnUsed()?.ColumnNumber() ?? 0;
            for (int r = 1; r <= 10; r++)
            {
                var cols = new AdminIndicatorColumns { HeaderRow = r };
                for (int c = 1; c <= lastCol; c++)
                {
                    switch (AdminKey(ws.Cell(r, c).GetString()))
                    {
                        case "id chỉ tiêu": case "id": if (cols.Id == 0) cols.Id = c; break;
                        case "nhóm chỉ tiêu": case "nhóm": if (cols.Group == 0) cols.Group = c; break;
                        case "tên chỉ tiêu": case "tên": if (cols.Name == 0) cols.Name = c; break;
                        case "action": case "thao tác": if (cols.Action == 0) cols.Action = c; break;
                        case "khoa phòng": case "khoa phòng thực hiện": if (cols.Laboratory == 0) cols.Laboratory = c; break;
                    }
                }

                if (cols.Name == 0) continue;

                if (cols.Id == 0)
                    throw new UserFriendlyException("File không đúng template: thiếu cột 'ID chỉ tiêu'. Vui lòng tải lại template (Admin).");
                if (cols.Action == 0)
                    throw new UserFriendlyException("File thiếu cột 'Action' (A = thêm, U = sửa, D = xóa). Vui lòng tải lại template (Admin) hoặc thêm cột Action.");
                return (ws, cols);
            }
        }

        throw new UserFriendlyException("File không đúng template: không tìm thấy cột 'Tên chỉ tiêu'. Vui lòng tải lại template (Admin).");
    }

    private async Task<AdminIndicatorNamePreviewDto> PreviewAdminIndicatorNamesInternalAsync(MemoryStream memoryStream)
    {
        using var workbook = new XLWorkbook(memoryStream);
        var (worksheet, cols) = FindAdminIndicatorColumns(workbook);
        var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? cols.HeaderRow;

        var indicators = await _indicatorRepository.GetListAsync();
        var indicatorById = indicators.ToDictionary(x => x.Id);
        var subCountByParent = indicators.Where(x => x.ParentIndicatorId.HasValue)
            .GroupBy(x => x.ParentIndicatorId!.Value)
            .ToDictionary(g => g.Key, g => g.Count());

        var groups = await _indicatorGroupRepository.GetListAsync();
        var groupNameById = groups.ToDictionary(g => g.Id, g => g.Name ?? "");
        var groupsByKey = groups.GroupBy(g => AdminKey(g.Name)).ToDictionary(g => g.Key, g => g.ToList());

        var labs = await _laboratoryRepository.GetListAsync();
        var labNameById = await GetAdminLaboratoryNamesAsync(labs);
        var labCodeById = labs.ToDictionary(l => l.Id, l => l.Code);
        var labsByKey = new Dictionary<string, List<Laboratory>>();
        foreach (var lab in labs)
        {
            foreach (var key in new[] { AdminKey(labNameById[lab.Id]), AdminKey(lab.Code) }.Where(k => k.Length > 0).Distinct())
            {
                if (!labsByKey.TryGetValue(key, out var list)) labsByKey[key] = list = new List<Laboratory>();
                list.Add(lab);
            }
        }

        // Khoa phòng mặc định của nhóm = khoa phòng duy nhất của các chỉ tiêu đang có trong nhóm
        var singleLabByGroup = indicators.Where(i => i.IndicatorGroupId.HasValue)
            .GroupBy(i => i.IndicatorGroupId!.Value)
            .Select(g => (GroupId: g.Key, LabIds: g.Select(i => i.LaboratoryId).Distinct().ToList()))
            .Where(x => x.LabIds.Count == 1)
            .ToDictionary(x => x.GroupId, x => x.LabIds[0]);

        // Trùng tên (giống import thường): tên chỉ tiêu cha/độc lập không trùng BẤT KỲ chỉ tiêu nào trong hệ thống
        // (kể cả chỉ tiêu phụ, chỉ tiêu ngừng); chỉ tiêu phụ không trùng tên cha / chỉ tiêu phụ cùng cha.
        // So theo KẾT QUẢ SAU KHI NHẬP (BA 02/12: đổi tên chỉ tiêu A thành tên chỉ tiêu B rồi D chỉ tiêu B trong cùng file):
        // chỉ tiêu bị D (kèm chỉ tiêu phụ) và chỉ tiêu bị U đổi tên không còn giữ tên cũ → bỏ khỏi danh sách "đã tồn tại";
        // tên mới của dòng U/A được so với nhau qua rowByNewName.
        var removedIds = new HashSet<Guid>();
        var renamedNameById = new Dictionary<Guid, string>();
        for (int rowIdx = cols.HeaderRow + 1; rowIdx <= lastRow; rowIdx++)
        {
            var preAction = (worksheet.Cell(rowIdx, cols.Action).GetString() ?? "").Trim().ToUpperInvariant();
            if (preAction != AdminIndicatorActionUpdate && preAction != AdminIndicatorActionDelete) continue;
            if (!Guid.TryParse(worksheet.Cell(rowIdx, cols.Id).GetString()?.Trim(), out var preId)
                || !indicatorById.TryGetValue(preId, out var preIndicator))
                continue;

            if (preAction == AdminIndicatorActionDelete)
            {
                removedIds.Add(preId);
                foreach (var sub in indicators.Where(i => i.ParentIndicatorId == preId))
                    removedIds.Add(sub.Id);
                continue;
            }

            var preCell = worksheet.Cell(rowIdx, cols.Name);
            var preFormatted = GetCellRichTextAsHtml(preCell);
            var prePlain = AdminPlainName(!string.IsNullOrWhiteSpace(preFormatted) ? preFormatted : preCell.GetString()?.Trim() ?? "");
            if (prePlain.Length > 0 && AdminKey(prePlain) != AdminKey(preIndicator.Name))
            {
                removedIds.Add(preId);
                renamedNameById[preId] = prePlain;
            }
        }
        var existingByNameKey = indicators.Where(i => !removedIds.Contains(i.Id))
            .GroupBy(i => AdminKey(i.Name)).ToDictionary(g => g.Key, g => g.ToList());
        string DuplicateNameMessage(Indicator dup) => dup.ParentIndicatorId is Guid pid && indicatorById.TryGetValue(pid, out var p)
            ? $"Chỉ tiêu '{dup.Name}' đã tồn tại trong hệ thống (là chỉ tiêu phụ của '{p.Name}')"
            : $"Chỉ tiêu '{dup.Name}' đã tồn tại trong hệ thống ({dup.Code})";

        var result = new AdminIndicatorNamePreviewDto();
        var rowByIndicatorId = new Dictionary<Guid, int>();
        // Tên mới trong file (A + U đổi tên): chỉ tiêu cha theo tên; chỉ tiêu phụ theo cha + tên
        var rowByNewName = new Dictionary<string, int>();

        for (int rowIdx = cols.HeaderRow + 1; rowIdx <= lastRow; rowIdx++)
        {
            var idText = worksheet.Cell(rowIdx, cols.Id).GetString()?.Trim() ?? "";
            var groupText = cols.Group > 0 ? StringHelper.NormalizeAndTrim(worksheet.Cell(rowIdx, cols.Group).GetString()) : "";
            var nameCell = worksheet.Cell(rowIdx, cols.Name);
            var newFormattedName = GetCellRichTextAsHtml(nameCell);
            var newPlainText = nameCell.GetString()?.Trim() ?? "";
            var action = (worksheet.Cell(rowIdx, cols.Action).GetString() ?? "").Trim().ToUpperInvariant();
            var labText = cols.Laboratory > 0 ? StringHelper.NormalizeAndTrim(worksheet.Cell(rowIdx, cols.Laboratory).GetString()) : "";

            if (idText.Length == 0 && newPlainText.Length == 0 && action.Length == 0 && groupText.Length == 0 && labText.Length == 0)
                continue;

            result.TotalRows++;

            if (action.Length == 0)
            {
                result.SkippedRows++;
                continue;
            }

            var item = new AdminIndicatorNamePreviewItem
            {
                RowNumber = rowIdx,
                Action = action,
                IsValid = true,
                NewGroupName = groupText,
                LaboratoryName = labText,
            };
            result.Items.Add(item);

            if (action != AdminIndicatorActionAdd && action != AdminIndicatorActionUpdate && action != AdminIndicatorActionDelete)
            {
                item.Errors.Add($"Action '{action}' không hợp lệ (chỉ A = thêm, U = sửa, D = xóa)");
                continue;
            }

            // ---- Chỉ tiêu hiện có (U/D bắt buộc ID; A bắt buộc để trống ID) ----
            Indicator? existing = null;
            if (action == AdminIndicatorActionAdd)
            {
                if (idText.Length > 0)
                {
                    item.Errors.Add("Thêm mới (A) phải để trống ID chỉ tiêu — muốn sửa chỉ tiêu đã có thì dùng U");
                    continue;
                }
            }
            else
            {
                if (!Guid.TryParse(idText, out var indicatorId))
                {
                    item.Errors.Add(idText.Length == 0 ? "Thiếu ID chỉ tiêu" : $"ID chỉ tiêu '{idText}' không hợp lệ");
                    continue;
                }
                item.IndicatorId = indicatorId;
                if (!indicatorById.TryGetValue(indicatorId, out existing))
                {
                    item.Errors.Add($"ID chỉ tiêu '{indicatorId}' không tồn tại hoặc đã bị xóa");
                    continue;
                }
                if (rowByIndicatorId.TryGetValue(indicatorId, out var firstRow))
                {
                    item.Errors.Add($"ID chỉ tiêu trùng với dòng {firstRow}");
                    continue;
                }
                rowByIndicatorId[indicatorId] = rowIdx;

                item.Code = existing.Code;
                item.GroupName = existing.IndicatorGroupId is Guid gid ? groupNameById.GetValueOrDefault(gid, "") : "";
                item.CurrentFormattedName = existing.FormattedName ?? existing.Name ?? "";
                item.CurrentLaboratoryName = labNameById.GetValueOrDefault(existing.LaboratoryId, "");
                item.IsSubIndicator = existing.ParentIndicatorId.HasValue;
            }

            if (action == AdminIndicatorActionDelete)
            {
                item.Status = AdminIndicatorRowStatus.Delete;
                item.IsChanged = true;
                item.SubIndicatorCount = subCountByParent.GetValueOrDefault(existing!.Id);
                item.NewGroupName = item.GroupName;
                item.LaboratoryName = item.CurrentLaboratoryName;
                continue;
            }

            // ---- A/U: tên, nhóm, khoa phòng ----
            var resolvedNewName = !string.IsNullOrWhiteSpace(newFormattedName) ? newFormattedName : newPlainText;
            var plainName = AdminPlainName(resolvedNewName);
            if (plainName.Length == 0)
                item.Errors.Add("Tên chỉ tiêu không được để trống");
            item.NewFormattedName = resolvedNewName ?? "";

            Guid? newGroupId = null;
            Guid? labId = null;
            if (action == AdminIndicatorActionUpdate && existing!.ParentIndicatorId.HasValue)
            {
                // Chỉ tiêu phụ: chỉ sửa tên; nhóm + khoa phòng luôn theo chỉ tiêu cha
                // (đổi ở dòng cha sẽ tự áp xuống phụ) → bỏ qua giá trị nhập ở dòng phụ
                newGroupId = existing.IndicatorGroupId;
                labId = existing.LaboratoryId;
                var groupDiffers = groupText.Length > 0 ? AdminKey(groupText) != AdminKey(item.GroupName) : newGroupId.HasValue;
                var labDiffers = labText.Length > 0 && AdminKey(labText) != AdminKey(item.CurrentLaboratoryName)
                    && AdminKey(labText) != AdminKey(labCodeById.GetValueOrDefault(existing.LaboratoryId));
                if (groupDiffers || labDiffers)
                    item.Note = "Chỉ tiêu phụ: nhóm, khoa phòng theo chỉ tiêu cha — bỏ qua giá trị nhập ở dòng này";
            }
            else
            {
                if (groupText.Length > 0)
                {
                    var matches = groupsByKey.GetValueOrDefault(AdminKey(groupText)) ?? new List<IndicatorGroup>();
                    if (matches.Count > 1) matches = matches.Where(g => g.IsActive).ToList();
                    if (matches.Count == 0)
                        item.Errors.Add($"Nhóm chỉ tiêu '{groupText}' không tồn tại");
                    else if (matches.Count > 1)
                        item.Errors.Add($"Có nhiều nhóm chỉ tiêu tên '{groupText}', không xác định được nhóm");
                    else
                        newGroupId = matches[0].Id;
                }

                if (labText.Length > 0)
                {
                    var matches = labsByKey.GetValueOrDefault(AdminKey(labText)) ?? new List<Laboratory>();
                    if (matches.Count > 1) matches = matches.Where(l => l.IsActive).ToList();
                    if (matches.Count == 0)
                        item.Errors.Add($"Khoa phòng '{labText}' không tồn tại");
                    else if (matches.Count > 1)
                        item.Errors.Add($"Có nhiều khoa phòng tên '{labText}', không xác định được khoa phòng");
                    else
                        labId = matches[0].Id;
                }
                else if (action == AdminIndicatorActionUpdate)
                {
                    labId = existing!.LaboratoryId; // để trống = giữ nguyên
                }
                else if (newGroupId.HasValue && singleLabByGroup.TryGetValue(newGroupId.Value, out var groupLabId))
                {
                    labId = groupLabId;
                    item.Note = "Khoa phòng lấy theo nhóm";
                }
                else if (item.Errors.Count == 0)
                {
                    item.Errors.Add(newGroupId.HasValue
                        ? "Thiếu Khoa phòng (nhóm này chưa có hoặc có nhiều khoa phòng, không tự xác định được)"
                        : "Thiếu Khoa phòng");
                }
            }
            item.NewGroupId = newGroupId;
            item.LaboratoryId = labId;
            if (labId.HasValue) item.LaboratoryName = labNameById.GetValueOrDefault(labId.Value, labText);

            if (item.Errors.Count > 0) continue;

            var nameKey = AdminKey(plainName);
            if (action == AdminIndicatorActionAdd)
            {
                if (existingByNameKey.TryGetValue(nameKey, out var dups))
                {
                    item.Errors.Add(DuplicateNameMessage(dups[0]));
                    continue;
                }
                if (rowByNewName.TryGetValue(nameKey, out var firstRow))
                {
                    item.Errors.Add($"Tên chỉ tiêu trùng với dòng {firstRow}");
                    continue;
                }
                rowByNewName[nameKey] = rowIdx;

                item.Status = AdminIndicatorRowStatus.Add;
                item.IsChanged = true;
                continue;
            }

            // U đổi tên: chỉ kiểm tra khi tên thực sự đổi (dữ liệu cũ đang trùng vẫn sửa được nhóm/khoa phòng)
            if (nameKey != AdminKey(existing!.Name))
            {
                if (existing.ParentIndicatorId is Guid parentId)
                {
                    // Cha cũng đổi tên trong file → so với tên mới của cha
                    var parentName = renamedNameById.TryGetValue(parentId, out var parentNewName) ? parentNewName
                        : indicatorById.TryGetValue(parentId, out var parentInd) ? parentInd.Name : "";
                    var siblingDup = (existingByNameKey.GetValueOrDefault(nameKey) ?? new List<Indicator>())
                        .FirstOrDefault(i => i.ParentIndicatorId == parentId && i.Id != existing.Id);
                    var fileKey = $"{parentId:N}|{nameKey}";
                    if (nameKey == AdminKey(parentName))
                        item.Errors.Add($"Chỉ tiêu phụ '{plainName}' trùng tên với chỉ tiêu '{parentName}'");
                    else if (siblingDup != null)
                        item.Errors.Add($"Chỉ tiêu phụ '{siblingDup.Name}' của chỉ tiêu '{parentName}' đã tồn tại");
                    else if (rowByNewName.TryGetValue(fileKey, out var firstRow))
                        item.Errors.Add($"Tên chỉ tiêu phụ trùng với dòng {firstRow}");
                    else
                        rowByNewName[fileKey] = rowIdx;
                }
                else
                {
                    var dup = (existingByNameKey.GetValueOrDefault(nameKey) ?? new List<Indicator>())
                        .FirstOrDefault(i => i.Id != existing.Id);
                    if (dup != null)
                        item.Errors.Add(DuplicateNameMessage(dup));
                    else if (rowByNewName.TryGetValue(nameKey, out var firstRow))
                        item.Errors.Add($"Tên chỉ tiêu trùng với dòng {firstRow}");
                    else
                        rowByNewName[nameKey] = rowIdx;
                }
                if (item.Errors.Count > 0) continue;
            }

            var nameChanged = NormalizeForComparison(item.CurrentFormattedName) != NormalizeForComparison(item.NewFormattedName);
            var groupChanged = existing!.IndicatorGroupId != newGroupId;
            var labChanged = existing.LaboratoryId != labId;
            item.IsChanged = nameChanged || groupChanged || labChanged;
            item.Status = item.IsChanged ? AdminIndicatorRowStatus.Update : AdminIndicatorRowStatus.Unchanged;
            if (item.IsChanged)
            {
                var changes = new List<string>();
                if (nameChanged) changes.Add("tên");
                if (groupChanged) changes.Add("nhóm");
                if (labChanged) changes.Add("khoa phòng");
                var changeNote = "Đổi " + string.Join(", ", changes);
                if ((groupChanged || labChanged) && subCountByParent.TryGetValue(existing.Id, out var subs))
                    changeNote += $" (áp dụng cho {subs} chỉ tiêu phụ)";
                item.Note = string.IsNullOrEmpty(item.Note) ? changeNote : $"{changeNote}. {item.Note}";
            }
        }

        foreach (var item in result.Items.Where(i => i.Errors.Count > 0))
        {
            item.IsValid = false;
            item.IsChanged = false;
            item.Status = AdminIndicatorRowStatus.Error;
        }

        result.AddRows = result.Items.Count(i => i.Status == AdminIndicatorRowStatus.Add);
        result.UpdateRows = result.Items.Count(i => i.Status == AdminIndicatorRowStatus.Update);
        result.DeleteRows = result.Items.Count(i => i.Status == AdminIndicatorRowStatus.Delete);
        result.DeleteSubIndicatorCount = result.Items.Where(i => i.Status == AdminIndicatorRowStatus.Delete).Sum(i => i.SubIndicatorCount);
        result.ChangedRows = result.AddRows + result.UpdateRows + result.DeleteRows;
        result.UnchangedRows = result.Items.Count(i => i.Status == AdminIndicatorRowStatus.Unchanged);
        result.SkippedRows += result.Items.Count(i => i.Status == AdminIndicatorRowStatus.Skip);
        result.ErrorRows = result.Items.Count(i => i.Status == AdminIndicatorRowStatus.Error);

        return result;
    }

    public async Task<ImportResultDto> ImportAdminIndicatorGroupsAsync(byte[] fileBytes)
    {
        EnsureAdminRole();

        using var memoryStream = new MemoryStream(fileBytes);
        var preview = await PreviewAdminIndicatorNamesInternalAsync(memoryStream);

        if (preview.ErrorRows > 0)
        {
            return new ImportResultDto
            {
                Success = false,
                TotalRows = preview.TotalRows,
                FailedRows = preview.ErrorRows,
                Message = $"Có {preview.ErrorRows} dòng lỗi. Vui lòng sửa và thử lại."
            };
        }

        if (preview.ChangedRows == 0)
        {
            return new ImportResultDto
            {
                Success = true,
                TotalRows = preview.TotalRows,
                ImportedRows = 0,
                Message = "Không có chỉ tiêu nào cần thêm, sửa hoặc xóa."
            };
        }

        // Không bắt exception: lỗi giữa chừng → UoW rollback, không lưu nửa vời
        var allIndicators = await _indicatorRepository.GetListAsync();
        var indicatorById = allIndicators.ToDictionary(i => i.Id);
        var subsByParent = allIndicators.Where(i => i.ParentIndicatorId.HasValue)
            .GroupBy(i => i.ParentIndicatorId!.Value)
            .ToDictionary(g => g.Key, g => g.ToList());

        // ---- A: thêm mới, mã CT tiếp theo (tính cả chỉ tiêu đã xóa mềm để không trùng mã) ----
        var adds = preview.Items.Where(i => i.Status == AdminIndicatorRowStatus.Add).ToList();
        if (adds.Count > 0)
        {
            List<string> existingCodes;
            using (_dataFilter.Disable<ISoftDelete>())
            {
                var query = await _indicatorRepository.GetQueryableAsync();
                existingCodes = await AsyncExecuter.ToListAsync(query.Where(x => x.Code.StartsWith("CT-")).Select(x => x.Code));
            }
            var codeSet = existingCodes.ToHashSet();
            var nextSequence = existingCodes
                .Select(code => int.TryParse(code.Substring(3), out var num) ? num : 0)
                .DefaultIfEmpty(0).Max() + 1;

            foreach (var item in adds)
            {
                string code;
                do
                {
                    code = _codeGenerator.GenerateCode("CT", nextSequence - 1);
                    nextSequence++;
                } while (codeSet.Contains(code));
                codeSet.Add(code);

                var indicator = new Indicator(_guidGenerator.Create(), code, AdminPlainName(item.NewFormattedName),
                    item.NewGroupId, item.LaboratoryId!.Value)
                {
                    FormattedName = item.NewFormattedName
                };
                await _indicatorRepository.InsertAsync(indicator);
            }
        }

        // ---- U: tên / nhóm / khoa phòng (đổi nhóm, khoa phòng của cha → áp cho chỉ tiêu phụ) ----
        var updates = preview.Items.Where(i => i.Status == AdminIndicatorRowStatus.Update).ToList();
        foreach (var item in updates)
        {
            var indicator = indicatorById[item.IndicatorId!.Value];
            if (NormalizeForComparison(indicator.FormattedName ?? indicator.Name ?? "") != NormalizeForComparison(item.NewFormattedName))
            {
                indicator.FormattedName = item.NewFormattedName;
                indicator.Name = AdminPlainName(item.NewFormattedName);
            }

            // Chỉ tiêu phụ chỉ đổi tên — không ghi nhóm/khoa phòng để khỏi đè giá trị cha vừa áp xuống
            if (indicator.ParentIndicatorId.HasValue)
            {
                await _indicatorRepository.UpdateAsync(indicator);
                continue;
            }

            var groupChanged = indicator.IndicatorGroupId != item.NewGroupId;
            var labChanged = indicator.LaboratoryId != item.LaboratoryId!.Value;
            indicator.IndicatorGroupId = item.NewGroupId;
            indicator.LaboratoryId = item.LaboratoryId.Value;
            await _indicatorRepository.UpdateAsync(indicator);

            if ((groupChanged || labChanged) && subsByParent.TryGetValue(indicator.Id, out var subs))
            {
                foreach (var sub in subs)
                {
                    sub.IndicatorGroupId = item.NewGroupId;
                    sub.LaboratoryId = item.LaboratoryId.Value;
                    await _indicatorRepository.UpdateAsync(sub);
                }
            }
        }

        // ---- D: xóa mềm (cha → xóa luôn chỉ tiêu phụ), giống nút Xóa trên màn hình ----
        var deletes = preview.Items.Where(i => i.Status == AdminIndicatorRowStatus.Delete).ToList();
        var deletedIds = new HashSet<Guid>();
        foreach (var item in deletes)
        {
            var id = item.IndicatorId!.Value;
            if (subsByParent.TryGetValue(id, out var subs))
            {
                foreach (var sub in subs.Where(s => deletedIds.Add(s.Id)))
                    await _indicatorRepository.DeleteAsync(sub);
            }
            if (deletedIds.Add(id))
                await _indicatorRepository.DeleteAsync(indicatorById[id]);
        }

        var parts = new List<string>();
        if (adds.Count > 0) parts.Add($"thêm {adds.Count}");
        if (updates.Count > 0) parts.Add($"sửa {updates.Count}");
        if (deletes.Count > 0)
        {
            var subDeleted = deletedIds.Count - deletes.Count;
            parts.Add(subDeleted > 0 ? $"xóa {deletes.Count} (kèm {subDeleted} chỉ tiêu phụ)" : $"xóa {deletes.Count}");
        }

        return new ImportResultDto
        {
            Success = true,
            TotalRows = preview.TotalRows,
            ImportedRows = adds.Count + updates.Count + deletes.Count,
            SkippedRows = preview.SkippedRows + preview.UnchangedRows,
            Message = $"[Admin] Đã {string.Join(", ", parts)} chỉ tiêu."
        };
    }

    #endregion

    #region Admin TestMethod Import (ID | Tên phương pháp | Action: A = thêm, U = sửa tên, D = xóa — khớp theo ID)

    // BA 02/12: tương tự template Admin chỉ tiêu. Tên phương pháp không được trùng (không phân biệt hoa/thường,
    // gộp khoảng trắng) với phương pháp khác chưa xóa — kể cả đang ngừng. Có dòng lỗi → không lưu gì.
    // Đổi tên không ảnh hưởng phiếu/báo giá cũ (đã lưu snapshot tên phương pháp).

    private sealed class AdminTestMethodColumns
    {
        public int HeaderRow { get; set; }
        public int Id { get; set; }
        public int Name { get; set; }
        public int Action { get; set; }
    }

    public async Task<byte[]> GetAdminTestMethodTemplateAsync()
    {
        EnsureAdminRole();

        // Xuất cả phương pháp đang ngừng: admin cần ID để sửa/xóa
        var testMethods = (await _testMethodRepository.GetListAsync())
            .OrderBy(x => x.SortOrder).ThenBy(x => x.Name)
            .ToList();

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Data");

        string[] headers = { "ID phương pháp", "Tên phương pháp", "Action" };
        for (int c = 1; c <= headers.Length; c++)
        {
            worksheet.Cell(1, c).Value = headers[c - 1];
            worksheet.Cell(1, c).Style.Font.Bold = true;
            worksheet.Cell(1, c).Style.Fill.BackgroundColor = XLColor.LightGray;
        }

        var rowNum = 2;
        foreach (var tm in testMethods)
        {
            worksheet.Cell(rowNum, 1).Value = tm.Id.ToString();
            worksheet.Cell(rowNum, 1).Style.Fill.BackgroundColor = XLColor.FromArgb(240, 240, 240);

            var nameToExport = tm.FormattedName ?? tm.Name ?? "";
            if (nameToExport.Contains('<'))
                WriteHtmlToCell(worksheet.Cell(rowNum, 2), nameToExport);
            else
                worksheet.Cell(rowNum, 2).Value = nameToExport;
            rowNum++;
        }

        var listSheet = workbook.AddWorksheet("_Lists");
        listSheet.Cell(1, 1).Value = AdminIndicatorActionAdd;
        listSheet.Cell(2, 1).Value = AdminIndicatorActionUpdate;
        listSheet.Cell(3, 1).Value = AdminIndicatorActionDelete;
        listSheet.Hide();

        var lastDataRow = Math.Max(rowNum + 500, 1000);
        worksheet.Range(2, 3, lastDataRow, 3).CreateDataValidation().List("'_Lists'!$A$1:$A$3", true);

        worksheet.Column(1).Width = 38;
        worksheet.Column(2).Width = 78;
        worksheet.Column(3).Width = 10;
        worksheet.SheetView.FreezeRows(1);
        worksheet.Range(1, 1, Math.Max(rowNum - 1, 1), headers.Length).SetAutoFilter();

        var guide = workbook.AddWorksheet("Hướng dẫn");
        string[] guideLines =
        {
            "Cột Action: chỉ những dòng có Action mới được xử lý, dòng để trống Action sẽ bỏ qua.",
            "A = Thêm phương pháp mới: để trống ID phương pháp, nhập Tên phương pháp.",
            "U = Sửa tên phương pháp theo ID. Phiếu yêu cầu / báo giá cũ vẫn giữ tên cũ đã lưu.",
            "D = Xóa phương pháp theo ID (xóa mềm). Không xóa được phương pháp đang có chỉ tiêu — xóa hết chỉ tiêu của phương pháp trước.",
            "Tên phương pháp không được trùng với phương pháp khác (kể cả phương pháp đang ngừng sử dụng), không phân biệt hoa/thường.",
            "Nếu file còn dòng lỗi thì không dòng nào được lưu. Sửa lỗi theo màn hình xem trước rồi nhập lại.",
            "Tên phương pháp giữ định dạng in đậm/nghiêng/chỉ số trên/dưới theo định dạng ô Excel.",
        };
        guide.Cell(1, 1).Value = "Hướng dẫn nhập danh sách phương pháp thử (Admin)";
        guide.Cell(1, 1).Style.Font.Bold = true;
        for (int i = 0; i < guideLines.Length; i++) guide.Cell(i + 3, 1).Value = guideLines[i];
        guide.Column(1).Width = 140;
        guide.Column(1).Style.Alignment.WrapText = true;

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public async Task<AdminTestMethodPreviewDto> PreviewAdminTestMethodsAsync(byte[] fileBytes)
    {
        EnsureAdminRole();

        using var memoryStream = new MemoryStream(fileBytes);
        return await PreviewAdminTestMethodsInternalAsync(memoryStream);
    }

    /// <summary>Tìm sheet + dòng tiêu đề chứa cột "Tên phương pháp" (10 dòng đầu), map cột theo tiêu đề.</summary>
    private static (IXLWorksheet Sheet, AdminTestMethodColumns Columns) FindAdminTestMethodColumns(XLWorkbook workbook)
    {
        foreach (var ws in workbook.Worksheets.Where(w => w.Visibility == XLWorksheetVisibility.Visible))
        {
            var lastCol = ws.LastColumnUsed()?.ColumnNumber() ?? 0;
            for (int r = 1; r <= 10; r++)
            {
                var cols = new AdminTestMethodColumns { HeaderRow = r };
                for (int c = 1; c <= lastCol; c++)
                {
                    switch (AdminKey(ws.Cell(r, c).GetString()))
                    {
                        case "id phương pháp": case "id": if (cols.Id == 0) cols.Id = c; break;
                        case "tên phương pháp": case "tên": if (cols.Name == 0) cols.Name = c; break;
                        case "action": case "thao tác": if (cols.Action == 0) cols.Action = c; break;
                    }
                }

                if (cols.Name == 0) continue;

                if (cols.Id == 0)
                    throw new UserFriendlyException("File không đúng template: thiếu cột 'ID phương pháp'. Vui lòng tải lại template (Admin).");
                if (cols.Action == 0)
                    throw new UserFriendlyException("File thiếu cột 'Action' (A = thêm, U = sửa, D = xóa). Vui lòng tải lại template (Admin) hoặc thêm cột Action.");
                return (ws, cols);
            }
        }

        throw new UserFriendlyException("File không đúng template: không tìm thấy cột 'Tên phương pháp'. Vui lòng tải lại template (Admin).");
    }

    private async Task<AdminTestMethodPreviewDto> PreviewAdminTestMethodsInternalAsync(MemoryStream memoryStream)
    {
        using var workbook = OpenUploadedWorkbook(memoryStream);
        var (worksheet, cols) = FindAdminTestMethodColumns(workbook);
        var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? cols.HeaderRow;

        var testMethods = await _testMethodRepository.GetListAsync();
        var testMethodById = testMethods.ToDictionary(x => x.Id);

        // Số chỉ tiêu còn sống của từng phương pháp (bỏ liên kết trỏ tới chỉ tiêu đã xóa mềm) — giống nút Xóa
        var tmiQuery = await _testMethodIndicatorRepository.GetQueryableAsync();
        var indicatorQuery = await _indicatorRepository.GetQueryableAsync();
        var indicatorCounts = await AsyncExecuter.ToListAsync(
            tmiQuery.Where(tmi => indicatorQuery.Any(i => i.Id == tmi.IndicatorId))
                .GroupBy(tmi => tmi.TestMethodId)
                .Select(g => new { g.Key, Count = g.Count() }));
        var indicatorCountByMethod = indicatorCounts.ToDictionary(x => x.Key, x => x.Count);

        var result = new AdminTestMethodPreviewDto();
        var rowByTestMethodId = new Dictionary<Guid, int>();

        for (int rowIdx = cols.HeaderRow + 1; rowIdx <= lastRow; rowIdx++)
        {
            var idText = worksheet.Cell(rowIdx, cols.Id).GetString()?.Trim() ?? "";
            var nameCell = worksheet.Cell(rowIdx, cols.Name);
            var newFormattedName = GetCellRichTextAsHtml(nameCell);
            var newPlainText = nameCell.GetString()?.Trim() ?? "";
            var action = (worksheet.Cell(rowIdx, cols.Action).GetString() ?? "").Trim().ToUpperInvariant();

            if (idText.Length == 0 && newPlainText.Length == 0 && action.Length == 0)
                continue;

            result.TotalRows++;

            if (action.Length == 0)
            {
                result.SkippedRows++;
                continue;
            }

            var item = new AdminTestMethodPreviewItem
            {
                RowNumber = rowIdx,
                Action = action,
                IsValid = true,
            };
            result.Items.Add(item);

            if (action != AdminIndicatorActionAdd && action != AdminIndicatorActionUpdate && action != AdminIndicatorActionDelete)
            {
                item.Errors.Add($"Action '{action}' không hợp lệ (chỉ A = thêm, U = sửa, D = xóa)");
                continue;
            }

            // ---- Phương pháp hiện có (U/D bắt buộc ID; A bắt buộc để trống ID) ----
            TestMethod? existing = null;
            if (action == AdminIndicatorActionAdd)
            {
                if (idText.Length > 0)
                {
                    item.Errors.Add("Thêm mới (A) phải để trống ID phương pháp — muốn sửa phương pháp đã có thì dùng U");
                    continue;
                }
            }
            else
            {
                if (!Guid.TryParse(idText, out var testMethodId))
                {
                    item.Errors.Add(idText.Length == 0 ? "Thiếu ID phương pháp" : $"ID phương pháp '{idText}' không hợp lệ");
                    continue;
                }
                item.TestMethodId = testMethodId;
                if (!testMethodById.TryGetValue(testMethodId, out existing))
                {
                    item.Errors.Add($"ID phương pháp '{testMethodId}' không tồn tại hoặc đã bị xóa");
                    continue;
                }
                if (rowByTestMethodId.TryGetValue(testMethodId, out var firstRow))
                {
                    item.Errors.Add($"ID phương pháp trùng với dòng {firstRow}");
                    continue;
                }
                rowByTestMethodId[testMethodId] = rowIdx;

                item.Code = existing.Code;
                item.CurrentFormattedName = existing.FormattedName ?? existing.Name ?? "";
                item.IsInactive = !existing.IsActive;
            }

            if (action == AdminIndicatorActionDelete)
            {
                var indicatorCount = indicatorCountByMethod.GetValueOrDefault(existing!.Id);
                if (indicatorCount > 0)
                {
                    item.Errors.Add($"Phương pháp đang có {indicatorCount} chỉ tiêu, không xóa được. Vui lòng xóa hết chỉ tiêu của phương pháp trước.");
                    continue;
                }
                item.Status = AdminIndicatorRowStatus.Delete;
                item.IsChanged = true;
                continue;
            }

            // ---- A/U: tên ----
            var resolvedNewName = !string.IsNullOrWhiteSpace(newFormattedName) ? newFormattedName : newPlainText;
            item.NewFormattedName = resolvedNewName ?? "";
            var newPlainNameLength = AdminPlainName(resolvedNewName).Length;
            if (newPlainNameLength == 0)
            {
                item.Errors.Add("Tên phương pháp không được để trống");
                continue;
            }
            if (newPlainNameLength > MasterDataNameMaxLength)
            {
                item.Errors.Add($"Tên phương pháp tối đa {MasterDataNameMaxLength} ký tự (hiện {newPlainNameLength})");
                continue;
            }

            if (action == AdminIndicatorActionAdd)
            {
                item.Status = AdminIndicatorRowStatus.Add;
                item.IsChanged = true;
                continue;
            }

            item.IsChanged = NormalizeForComparison(item.CurrentFormattedName) != NormalizeForComparison(item.NewFormattedName);
            item.Status = item.IsChanged ? AdminIndicatorRowStatus.Update : AdminIndicatorRowStatus.Unchanged;
            if (item.IsChanged) item.Note = "Đổi tên";
        }

        // ---- Trùng tên: xét danh sách tên SAU KHI áp file (D bỏ ra, U đổi tên, A thêm vào) ----
        // → đổi tên chéo / xóa rồi thêm lại cùng tên trong 1 file vẫn hợp lệ.
        var validItems = result.Items.Where(i => i.Errors.Count == 0).ToList();
        var deletedIds = validItems.Where(i => i.Status == AdminIndicatorRowStatus.Delete).Select(i => i.TestMethodId!.Value).ToHashSet();
        var itemByMethodId = validItems
            .Where(i => i.Status == AdminIndicatorRowStatus.Update || i.Status == AdminIndicatorRowStatus.Unchanged)
            .ToDictionary(i => i.TestMethodId!.Value);

        var owners = new List<(string Key, TestMethod? Method, AdminTestMethodPreviewItem? Item)>();
        foreach (var tm in testMethods.Where(tm => !deletedIds.Contains(tm.Id)))
        {
            if (itemByMethodId.TryGetValue(tm.Id, out var updateItem))
                owners.Add((AdminKey(AdminPlainName(updateItem.NewFormattedName)), tm, updateItem));
            else
                owners.Add((AdminKey(tm.Name), tm, null));
        }
        foreach (var addItem in validItems.Where(i => i.Status == AdminIndicatorRowStatus.Add))
            owners.Add((AdminKey(AdminPlainName(addItem.NewFormattedName)), null, addItem));

        string Describe((string Key, TestMethod? Method, AdminTestMethodPreviewItem? Item) owner)
        {
            if (owner.Item != null)
                return $"dòng {owner.Item.RowNumber}";
            var m = owner.Method!;
            return m.IsActive ? $"phương pháp {m.Code}" : $"phương pháp {m.Code} (đang ngừng sử dụng)";
        }

        foreach (var dupGroup in owners.Where(o => o.Key.Length > 0).GroupBy(o => o.Key).Where(g => g.Count() > 1))
        {
            var members = dupGroup.ToList();
            for (int j = 0; j < members.Count; j++)
            {
                // Chỉ dòng A / U đổi tên mới bị lỗi — dữ liệu trùng sẵn có (U không đổi) không chặn file
                var memberItem = members[j].Item;
                if (memberItem == null || memberItem.Status == AdminIndicatorRowStatus.Unchanged) continue;
                var others = members.Where((_, idx) => idx != j).Select(Describe);
                memberItem.Errors.Add($"Tên phương pháp trùng với {string.Join(", ", others)}");
            }
        }

        foreach (var item in result.Items.Where(i => i.Errors.Count > 0))
        {
            item.IsValid = false;
            item.IsChanged = false;
            item.Status = AdminIndicatorRowStatus.Error;
        }

        result.AddRows = result.Items.Count(i => i.Status == AdminIndicatorRowStatus.Add);
        result.UpdateRows = result.Items.Count(i => i.Status == AdminIndicatorRowStatus.Update);
        result.DeleteRows = result.Items.Count(i => i.Status == AdminIndicatorRowStatus.Delete);
        result.ChangedRows = result.AddRows + result.UpdateRows + result.DeleteRows;
        result.UnchangedRows = result.Items.Count(i => i.Status == AdminIndicatorRowStatus.Unchanged);
        result.ErrorRows = result.Items.Count(i => i.Status == AdminIndicatorRowStatus.Error);

        return result;
    }

    public async Task<ImportResultDto> ImportAdminTestMethodsAsync(byte[] fileBytes)
    {
        EnsureAdminRole();

        using var memoryStream = new MemoryStream(fileBytes);
        var preview = await PreviewAdminTestMethodsInternalAsync(memoryStream);

        if (preview.ErrorRows > 0)
        {
            return new ImportResultDto
            {
                Success = false,
                TotalRows = preview.TotalRows,
                FailedRows = preview.ErrorRows,
                Message = $"Có {preview.ErrorRows} dòng lỗi. Vui lòng sửa và thử lại."
            };
        }

        if (preview.ChangedRows == 0)
        {
            return new ImportResultDto
            {
                Success = true,
                TotalRows = preview.TotalRows,
                ImportedRows = 0,
                Message = "Không có phương pháp nào cần thêm, sửa hoặc xóa."
            };
        }

        // Không bắt exception: lỗi giữa chừng → UoW rollback, không lưu nửa vời.
        // Xóa → sửa → thêm: tên vừa được giải phóng (xóa/đổi tên) dùng lại được trong cùng file.
        var deletes = preview.Items.Where(i => i.Status == AdminIndicatorRowStatus.Delete).ToList();
        foreach (var item in deletes)
            await _testMethodRepository.DeleteAsync(item.TestMethodId!.Value);

        var updates = preview.Items.Where(i => i.Status == AdminIndicatorRowStatus.Update).ToList();
        foreach (var item in updates)
        {
            var testMethod = await _testMethodRepository.GetAsync(item.TestMethodId!.Value);
            testMethod.Name = AdminPlainName(item.NewFormattedName);
            testMethod.FormattedName = item.NewFormattedName;
            await _testMethodRepository.UpdateAsync(testMethod);
        }

        var adds = preview.Items.Where(i => i.Status == AdminIndicatorRowStatus.Add).ToList();
        var codeOffset = 0;
        foreach (var item in adds)
        {
            var code = await GenerateTestMethodCodeAsync(codeOffset);
            codeOffset++;
            var testMethod = new TestMethod(_guidGenerator.Create(), code, AdminPlainName(item.NewFormattedName), null)
            {
                FormattedName = item.NewFormattedName
            };
            await _testMethodRepository.InsertAsync(testMethod);
        }

        var parts = new List<string>();
        if (adds.Count > 0) parts.Add($"thêm {adds.Count}");
        if (updates.Count > 0) parts.Add($"sửa {updates.Count}");
        if (deletes.Count > 0) parts.Add($"xóa {deletes.Count}");

        return new ImportResultDto
        {
            Success = true,
            TotalRows = preview.TotalRows,
            ImportedRows = adds.Count + updates.Count + deletes.Count,
            SkippedRows = preview.SkippedRows + preview.UnchangedRows,
            Message = $"[Admin] Đã {string.Join(", ", parts)} phương pháp."
        };
    }

    #endregion

    #region Specimen for TestRequest Import

    public async Task<SpecimenForTestRequestImportPreviewDto> PreviewSpecimensForTestRequestAsync(byte[] fileBytes)
    {
        using var memoryStream = new MemoryStream(fileBytes);
        var rows = ReadSpecimenForTestRequestExcelRows(memoryStream);

        // Load indicators and their test methods for validation
        var indicators = await _indicatorRepository.GetListAsync();
        // BUG 3 FIX: Dùng ToLookup thay vì ToDictionary để xử lý indicator trùng tên
        var indicatorLookup = indicators
            .ToLookup(x => StringHelper.NormalizeAndTrim(x.Name).ToLowerInvariant());

        // Load test method indicators to get default test method for each indicator
        var testMethodIndicators = await _testMethodIndicatorRepository.GetListAsync();
        var testMethods = await _testMethodRepository.GetListAsync();
        var testMethodDict = testMethods.ToDictionary(t => t.Id);

        // Build test method name lookup (normalized name -> TestMethod)
        var testMethodNameLookup = testMethods
            .ToLookup(t => StringHelper.NormalizeAndTrim(t.Name).ToLowerInvariant());

        // Load SpecimenType master data for "Loại mẫu" validation
        var specimenTypes = await _specimenTypeRepository.GetListAsync();
        var specimenTypeNameLookup = specimenTypes
            .ToLookup(st => StringHelper.NormalizeAndTrim(st.Name).ToLowerInvariant());

        // Build indicator -> list of TestMethodIndicator map (for matching by method name)
        var indicatorTmiListMap = testMethodIndicators
            .GroupBy(tmi => tmi.IndicatorId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var result = new SpecimenForTestRequestImportPreviewDto();
        var validationResult = new ImportValidationResult { TotalRows = rows.Count };
        var rowErrors = new Dictionary<int, List<string>>();

        // Group rows by SampleName
        var specimenMap = new Dictionary<string, SpecimenImportPreviewItem>(StringComparer.OrdinalIgnoreCase);
        var specimensWithTakenCount = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            // BUG 1 FIX: Dùng row number thật từ Excel thay vì i + 2
            var rowNumber = row.ExcelRowNumber;

            var sampleName = row.SampleName?.Trim() ?? "";
            var indicatorName = row.IndicatorName?.Trim() ?? "";

            // Validate required fields
            if (string.IsNullOrWhiteSpace(sampleName))
            {
                validationResult.Errors.Add(new ImportRowError
                {
                    RowNumber = rowNumber,
                    ColumnName = "Tên mẫu",
                    ErrorMessage = "Tên mẫu là bắt buộc"
                });
                AddRowError(rowErrors, rowNumber, "Tên mẫu là bắt buộc");
                continue;
            }

            if (string.IsNullOrWhiteSpace(indicatorName))
            {
                validationResult.Errors.Add(new ImportRowError
                {
                    RowNumber = rowNumber,
                    ColumnName = "Chỉ tiêu kiểm nghiệm",
                    ErrorMessage = "Chỉ tiêu kiểm nghiệm là bắt buộc"
                });
                AddRowError(rowErrors, rowNumber, "Chỉ tiêu kiểm nghiệm là bắt buộc");
                continue;
            }

            // Validate "Loại mẫu" required + existence
            var specimenTypeName = row.SpecimenTypeName?.Trim();
            SpecimenType? resolvedSpecimenType = null;
            var rowHasError = false;
            if (string.IsNullOrWhiteSpace(specimenTypeName))
            {
                rowHasError = true;
                validationResult.Errors.Add(new ImportRowError
                {
                    RowNumber = rowNumber,
                    ColumnName = "Loại mẫu",
                    ErrorMessage = "Loại mẫu là bắt buộc"
                });
                AddRowError(rowErrors, rowNumber, "Loại mẫu là bắt buộc");
            }
            else
            {
                var stKey = StringHelper.NormalizeAndTrim(specimenTypeName).ToLowerInvariant();
                var matchedSpecimenTypes = specimenTypeNameLookup[stKey].ToList();
                if (matchedSpecimenTypes.Count == 0)
                {
                    rowHasError = true;
                    var errorMsg = $"Loại mẫu \"{specimenTypeName}\" không tồn tại trong hệ thống";
                    validationResult.Errors.Add(new ImportRowError
                    {
                        RowNumber = rowNumber,
                        ColumnName = "Loại mẫu",
                        ErrorMessage = errorMsg,
                        Value = specimenTypeName
                    });
                    AddRowError(rowErrors, rowNumber, errorMsg);
                }
                else
                {
                    resolvedSpecimenType = matchedSpecimenTypes.First();
                }
            }

            // Validate "Phương pháp" required
            var userTestMethodName = row.TestMethodName?.Trim();
            if (string.IsNullOrWhiteSpace(userTestMethodName))
            {
                rowHasError = true;
                validationResult.Errors.Add(new ImportRowError
                {
                    RowNumber = rowNumber,
                    ColumnName = "Phương pháp",
                    ErrorMessage = "Phương pháp là bắt buộc"
                });
                AddRowError(rowErrors, rowNumber, "Phương pháp là bắt buộc");
            }

            // Validate "Số mẫu lấy": trống = 1, có nhập thì phải là số nguyên ≥ 1
            int? takenSampleCount = null;
            var takenSampleCountText = row.TakenSampleCountText?.Trim();
            if (!string.IsNullOrEmpty(takenSampleCountText))
            {
                if (TryParseTakenSampleCount(takenSampleCountText, out var parsedCount))
                {
                    takenSampleCount = parsedCount;
                }
                else
                {
                    rowHasError = true;
                    const string errorMsg = "Số mẫu lấy phải là số nguyên lớn hơn 0";
                    validationResult.Errors.Add(new ImportRowError
                    {
                        RowNumber = rowNumber,
                        ColumnName = "Số mẫu lấy",
                        ErrorMessage = errorMsg,
                        Value = takenSampleCountText
                    });
                    AddRowError(rowErrors, rowNumber, errorMsg);
                }
            }

            // Validate độ dài các mã (vùng trồng, đóng gói, biển số xe, rơ-moóc, container)
            foreach (var (columnName, value) in new[]
            {
                (SpecimenImportOrchardCodeColumn, row.OrchardCode),
                (SpecimenImportPackingHouseCodeColumn, row.PackingHouseCode),
                (SpecimenImportTruckPlateColumn, row.TruckPlateNumber),
                (SpecimenImportTrailerColumn, row.TrailerNumber),
                (SpecimenImportContainerColumn, row.ContainerNumber),
            })
            {
                if (value != null && value.Trim().Length > TestRequestSampleConsts.ExtraCodeMaxLength)
                {
                    rowHasError = true;
                    var errorMsg = $"{columnName} tối đa {TestRequestSampleConsts.ExtraCodeMaxLength} ký tự";
                    validationResult.Errors.Add(new ImportRowError
                    {
                        RowNumber = rowNumber,
                        ColumnName = columnName,
                        ErrorMessage = errorMsg,
                        Value = value
                    });
                    AddRowError(rowErrors, rowNumber, errorMsg);
                }
            }

            // Get or create specimen preview item
            var specimenKey = StringHelper.NormalizeAndTrim(sampleName).ToLowerInvariant();
            if (!specimenMap.TryGetValue(specimenKey, out var specimen))
            {
                specimen = new SpecimenImportPreviewItem
                {
                    SampleName = sampleName,
                    SpecimenTypeName = row.SpecimenTypeName?.Trim(),
                    SamplingAddress = row.SamplingAddress?.Trim(),
                    SampleQuantity = row.SampleQuantity?.Trim(),
                    StatusText = row.StatusText?.Trim(),
                    IsValid = true
                };
                specimenMap[specimenKey] = specimen;
            }

            // Thông tin thêm của mẫu: lấy giá trị đầu tiên có nhập trong các dòng cùng mẫu
            // (người dùng thường chỉ điền ở dòng đầu của mẫu)
            if (takenSampleCount.HasValue && specimensWithTakenCount.Add(specimenKey))
            {
                specimen.TakenSampleCount = takenSampleCount.Value;
            }
            specimen.OrchardCode ??= NormalizeImportCode(row.OrchardCode);
            specimen.PackingHouseCode ??= NormalizeImportCode(row.PackingHouseCode);
            specimen.TruckPlateNumber ??= NormalizeImportCode(row.TruckPlateNumber);
            specimen.TrailerNumber ??= NormalizeImportCode(row.TrailerNumber);
            specimen.ContainerNumber ??= NormalizeImportCode(row.ContainerNumber);

            // BUG 3 FIX: Check if indicator exists - xử lý trùng tên
            var indicatorKey = StringHelper.NormalizeAndTrim(indicatorName).ToLowerInvariant();
            var matchedIndicators = indicatorLookup[indicatorKey].ToList();
            Indicator? indicator = matchedIndicators.FirstOrDefault();
            var indicatorIsValid = indicator != null && !rowHasError;

            if (indicator == null)
            {
                indicatorIsValid = false;
                var errorMsg = $"Chỉ tiêu \"{indicatorName}\" không tồn tại trong hệ thống";
                validationResult.Errors.Add(new ImportRowError
                {
                    RowNumber = rowNumber,
                    ColumnName = "Chỉ tiêu kiểm nghiệm",
                    ErrorMessage = errorMsg,
                    Value = indicatorName
                });
                AddRowError(rowErrors, rowNumber, errorMsg);
            }
            else if (matchedIndicators.Count > 1)
            {
                // Cảnh báo trùng tên - vẫn cho import nhưng thông báo
                var errorMsg = $"Chỉ tiêu \"{indicatorName}\" có {matchedIndicators.Count} kết quả trùng tên, sử dụng kết quả đầu tiên";
                validationResult.Errors.Add(new ImportRowError
                {
                    RowNumber = rowNumber,
                    ColumnName = "Chỉ tiêu kiểm nghiệm",
                    ErrorMessage = errorMsg,
                    Value = indicatorName
                });
                AddRowError(rowErrors, rowNumber, errorMsg);
            }

            // BUG 4 FIX: Dùng normalized name để check duplicate (nhất quán với lookup)
            // Cho phép cùng indicator ở khác loại mẫu (specimenTypeId)
            var existingIndicator = specimen.Indicators.FirstOrDefault(
                ind => StringHelper.NormalizeAndTrim(ind.IndicatorName).ToLowerInvariant() == indicatorKey
                    && ind.SpecimenTypeId == resolvedSpecimenType?.Id
            );
            if (existingIndicator != null)
            {
                var errorMsg = $"Chỉ tiêu \"{indicatorName}\" bị trùng trong mẫu \"{sampleName}\"";
                validationResult.Errors.Add(new ImportRowError
                {
                    RowNumber = rowNumber,
                    ColumnName = "Chỉ tiêu kiểm nghiệm",
                    ErrorMessage = errorMsg,
                    Value = indicatorName
                });
                AddRowError(rowErrors, rowNumber, errorMsg);
                continue;
            }

            // Resolve test method for indicator
            Guid? testMethodId = null;
            string? testMethodName = null;
            Guid? specimenTypeId = resolvedSpecimenType?.Id;

            if (indicator != null && !string.IsNullOrWhiteSpace(userTestMethodName))
            {
                // User specified a test method name → validate it
                var methodKey = StringHelper.NormalizeAndTrim(userTestMethodName).ToLowerInvariant();
                var matchedMethods = testMethodNameLookup[methodKey].ToList();

                if (matchedMethods.Count == 0)
                {
                    // Test method not found in system
                    indicatorIsValid = false;
                    var errorMsg = $"Phương pháp \"{userTestMethodName}\" không tồn tại trong hệ thống";
                    validationResult.Errors.Add(new ImportRowError
                    {
                        RowNumber = rowNumber,
                        ColumnName = "Phương pháp",
                        ErrorMessage = errorMsg,
                        Value = userTestMethodName
                    });
                    AddRowError(rowErrors, rowNumber, errorMsg);
                }
                else
                {
                    // Found method(s) → check if any is linked to this indicator + specimenType
                    var matchedMethodIds = matchedMethods.Select(m => m.Id).ToHashSet();
                    var tmiList = indicatorTmiListMap.GetValueOrDefault(indicator.Id, new List<MasterData.TestMethodIndicator>());

                    // Match chính xác: indicator + method + specimenType
                    var matchedTmi = tmiList.FirstOrDefault(tmi =>
                        matchedMethodIds.Contains(tmi.TestMethodId) &&
                        tmi.SpecimenTypeId == resolvedSpecimenType?.Id);

                    // Fallback: match với specimenType null (chỉ tiêu không gắn loại mẫu)
                    matchedTmi ??= tmiList.FirstOrDefault(tmi =>
                        matchedMethodIds.Contains(tmi.TestMethodId) &&
                        !tmi.SpecimenTypeId.HasValue);

                    if (matchedTmi == null)
                    {
                        // Method exists but not linked to this indicator at this specimenType
                        indicatorIsValid = false;
                        var stName = specimenTypeName ?? "N/A";
                        var errorMsg = $"Phương pháp \"{userTestMethodName}\" không liên kết với chỉ tiêu \"{indicatorName}\" ở loại mẫu \"{stName}\"";
                        validationResult.Errors.Add(new ImportRowError
                        {
                            RowNumber = rowNumber,
                            ColumnName = "Phương pháp",
                            ErrorMessage = errorMsg,
                            Value = userTestMethodName
                        });
                        AddRowError(rowErrors, rowNumber, errorMsg);
                    }
                    else
                    {
                        // Valid: use this specific test method
                        testMethodId = matchedTmi.TestMethodId;
                        specimenTypeId = matchedTmi.SpecimenTypeId ?? resolvedSpecimenType?.Id;
                        if (testMethodDict.TryGetValue(matchedTmi.TestMethodId, out var resolvedMethod))
                        {
                            testMethodName = resolvedMethod.Name;
                        }
                    }
                }
            }

            // Add indicator to specimen
            var indicatorItem = new SpecimenIndicatorImportItem
            {
                RowNumber = rowNumber,
                IndicatorName = indicatorName,
                IndicatorId = indicator?.Id,
                TestMethodId = testMethodId,
                TestMethodName = testMethodName,
                SpecimenTypeId = specimenTypeId,
                IsValid = indicatorIsValid,
                ErrorMessage = indicatorIsValid ? null : (indicator == null ? "Chỉ tiêu không tồn tại" : "Dữ liệu không hợp lệ")
            };
            specimen.Indicators.Add(indicatorItem);

            // Update specimen validity
            if (!indicatorIsValid)
            {
                specimen.IsValid = false;
                specimen.Errors.Add($"Dòng {rowNumber}: Dữ liệu không hợp lệ");
            }
        }

        // Build result
        var specimens = specimenMap.Values.ToList();
        result.Specimens = specimens;
        result.ValidationResult = validationResult;
        result.ValidationResult.ValidRows = rows.Count - validationResult.Errors.Select(e => e.RowNumber).Distinct().Count();
        result.TotalRows = rows.Count;
        result.TotalSpecimens = specimens.Count;
        result.ValidSpecimens = specimens.Count(s => s.IsValid);
        result.TotalIndicators = specimens.Sum(s => s.Indicators.Count);

        // Generate error file if there are errors
        if (!validationResult.IsValid && rowErrors.Count > 0)
        {
            var errorFileBytes = GenerateSpecimenForTestRequestErrorFile(rows, rowErrors, validationResult.Errors);
            result.ErrorFileBase64 = Convert.ToBase64String(errorFileBytes);
            result.ErrorFileName = $"Loi_Import_Mau_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
        }

        return result;
    }

    private List<SpecimenForTestRequestImportRow> ReadSpecimenForTestRequestExcelRows(MemoryStream memoryStream)
    {
        var rows = new List<SpecimenForTestRequestImportRow>();

        memoryStream.Position = 0;
        using var workbook = new XLWorkbook(memoryStream);
        var worksheet = workbook.Worksheets.First();

        var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 0;
        if (lastRow < 2) return rows; // No data rows

        // Expected columns: Loại mẫu, Tên mẫu, Lượng mẫu, Chỉ tiêu kiểm nghiệm, Tình trạng mẫu, Phương pháp, Địa chỉ lấy mẫu,
        // Số mẫu lấy, Mã vùng trồng, Mã đóng gói, Biển số xe, Số rơ-moóc, Số container (8–13: file mẫu cũ không có → trống)
        for (int rowNum = 2; rowNum <= lastRow; rowNum++)
        {
            var row = worksheet.Row(rowNum);

            // Skip empty rows
            if (row.IsEmpty()) continue;

            var importRow = new SpecimenForTestRequestImportRow
            {
                ExcelRowNumber = rowNum,
                SpecimenTypeName = row.Cell(1).GetString()?.Trim(),
                SampleName = row.Cell(2).GetString()?.Trim() ?? "",
                SampleQuantity = row.Cell(3).GetString()?.Trim(),
                IndicatorName = row.Cell(4).GetString()?.Trim() ?? "",
                StatusText = row.Cell(5).GetString()?.Trim(),
                TestMethodName = row.Cell(6).GetString()?.Trim(),
                SamplingAddress = row.Cell(7).GetString()?.Trim(),
                TakenSampleCountText = row.Cell(8).GetString()?.Trim(),
                OrchardCode = row.Cell(9).GetString()?.Trim(),
                PackingHouseCode = row.Cell(10).GetString()?.Trim(),
                TruckPlateNumber = row.Cell(11).GetString()?.Trim(),
                TrailerNumber = row.Cell(12).GetString()?.Trim(),
                ContainerNumber = row.Cell(13).GetString()?.Trim()
            };

            // Skip rows with no sample name and no indicator
            if (string.IsNullOrWhiteSpace(importRow.SampleName) && string.IsNullOrWhiteSpace(importRow.IndicatorName))
                continue;

            rows.Add(importRow);
        }

        return rows;
    }

    private byte[] GenerateSpecimenForTestRequestErrorFile(
        List<SpecimenForTestRequestImportRow> rows,
        Dictionary<int, List<string>> rowErrors,
        List<ImportRowError> allErrors)
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Import Errors");

        // Column mapping: giống file mẫu import (13 cột) + cột Lỗi
        var columns = new[]
        {
            "Loại mẫu", "Tên mẫu", "Lượng mẫu", "Chỉ tiêu kiểm nghiệm", "Tình trạng mẫu", "Phương pháp", "Địa chỉ lấy mẫu",
            "Số mẫu lấy", SpecimenImportOrchardCodeColumn, SpecimenImportPackingHouseCodeColumn,
            SpecimenImportTruckPlateColumn, SpecimenImportTrailerColumn, SpecimenImportContainerColumn,
            "Lỗi"
        };
        var errorColumnIndex = columns.Length;

        // Write header row with styling
        for (int col = 0; col < columns.Length; col++)
        {
            var cell = worksheet.Cell(1, col + 1);
            cell.Value = columns[col];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.LightGray;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }

        // Build error lookup: rowNumber -> list of error column names
        var errorColumnsByRow = new Dictionary<int, HashSet<string>>();
        foreach (var error in allErrors)
        {
            if (!errorColumnsByRow.ContainsKey(error.RowNumber))
            {
                errorColumnsByRow[error.RowNumber] = new HashSet<string>();
            }
            errorColumnsByRow[error.RowNumber].Add(error.ColumnName);
        }

        // Write data rows
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var excelRowNumber = i + 2; // Row position in error file (1-based, header = 1)
            var dataRowNumber = row.ExcelRowNumber; // Actual Excel row number used in validation

            var hasError = rowErrors.ContainsKey(dataRowNumber);
            var errorColumnsForRow = errorColumnsByRow.GetValueOrDefault(dataRowNumber, new HashSet<string>());

            // Column 1: Loại mẫu
            var cell1 = worksheet.Cell(excelRowNumber, 1);
            cell1.Value = row.SpecimenTypeName ?? "";
            if (errorColumnsForRow.Contains("Loại mẫu"))
            {
                ApplyErrorStyle(cell1);
            }

            // Column 2: Tên mẫu
            var cell2 = worksheet.Cell(excelRowNumber, 2);
            cell2.Value = row.SampleName ?? "";
            if (errorColumnsForRow.Contains("Tên mẫu"))
            {
                ApplyErrorStyle(cell2);
            }

            // Column 3: Lượng mẫu
            var cell3 = worksheet.Cell(excelRowNumber, 3);
            cell3.Value = row.SampleQuantity ?? "";

            // Column 4: Chỉ tiêu kiểm nghiệm
            var cell4 = worksheet.Cell(excelRowNumber, 4);
            cell4.Value = row.IndicatorName ?? "";
            if (errorColumnsForRow.Contains("Chỉ tiêu kiểm nghiệm"))
            {
                ApplyErrorStyle(cell4);
            }

            // Column 5: Tình trạng mẫu
            var cell5 = worksheet.Cell(excelRowNumber, 5);
            cell5.Value = row.StatusText ?? "";

            // Column 6: Phương pháp
            var cell6 = worksheet.Cell(excelRowNumber, 6);
            cell6.Value = row.TestMethodName ?? "";
            if (errorColumnsForRow.Contains("Phương pháp"))
            {
                ApplyErrorStyle(cell6);
            }

            // Column 7: Địa chỉ lấy mẫu
            var cell7 = worksheet.Cell(excelRowNumber, 7);
            cell7.Value = row.SamplingAddress ?? "";

            // Column 8–13: Số mẫu lấy + các mã (giữ text gốc người dùng nhập)
            var extraValues = new[]
            {
                row.TakenSampleCountText, row.OrchardCode, row.PackingHouseCode,
                row.TruckPlateNumber, row.TrailerNumber, row.ContainerNumber
            };
            for (int k = 0; k < extraValues.Length; k++)
            {
                var col = 8 + k;
                var extraCell = worksheet.Cell(excelRowNumber, col);
                extraCell.Value = extraValues[k] ?? "";
                if (errorColumnsForRow.Contains(columns[col - 1]))
                {
                    ApplyErrorStyle(extraCell);
                }
            }

            // Cột cuối: Lỗi
            var errorCell = worksheet.Cell(excelRowNumber, errorColumnIndex);
            if (hasError)
            {
                errorCell.Value = string.Join("; ", rowErrors[dataRowNumber]);
                errorCell.Style.Font.FontColor = XLColor.Red;
            }
        }

        // Auto-fit columns
        worksheet.Columns().AdjustToContents();

        using var outputStream = new MemoryStream();
        workbook.SaveAs(outputStream);
        return outputStream.ToArray();
    }

    private const string SpecimenImportOrchardCodeColumn = "Mã vùng trồng / Orchard Code";
    private const string SpecimenImportPackingHouseCodeColumn = "Mã đóng gói / Packing house Code";
    private const string SpecimenImportTruckPlateColumn = "Biển số xe / Truck plate number";
    private const string SpecimenImportTrailerColumn = "Số rơ-moóc / Trailer number";
    private const string SpecimenImportContainerColumn = "Số container / Container number";

    /// <summary>
    /// "Số mẫu lấy" phải là số nguyên ≥ 1. Chấp nhận "2", "2.0" (ô Excel kiểu số), không chấp nhận "2.5", "0", "-1", "abc".
    /// </summary>
    private static bool TryParseTakenSampleCount(string text, out int count)
    {
        count = 0;
        if (!decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var value))
            return false;
        if (value < 1 || value > int.MaxValue || value != decimal.Truncate(value))
            return false;
        count = (int)value;
        return true;
    }

    private static string? NormalizeImportCode(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    #endregion

    #region SampleTypeCategory Import

    public async Task<byte[]> GetSampleTypeCategoryTemplateAsync()
    {
        var categories = await _sampleTypeCategoryRepository.GetListAsync();
        var activeCategories = categories.Where(c => c.IsActive).ToList();

        if (activeCategories.Count == 0)
            return ReadStaticTemplate("Danh muc loai mau.xlsx");

        var templateData = activeCategories
            .OrderBy(c => c.Name)
            .Select(c => new Dictionary<string, object>
            {
                { "Tên Danh mục loại", c.Name ?? "" },
                { "Mô tả", c.Description ?? "" }
            }).ToList();

        using var stream = new MemoryStream();
        MiniExcelLibs.MiniExcel.SaveAs(stream, templateData);
        return stream.ToArray();
    }

    public async Task<SampleTypeCategoryImportPreviewDto> PreviewSampleTypeCategoriesAsync(byte[] fileBytes)
    {
        using var memoryStream = new MemoryStream(fileBytes);
        return await PreviewSampleTypeCategoriesInternalAsync(memoryStream);
    }

    private async Task<SampleTypeCategoryImportPreviewDto> PreviewSampleTypeCategoriesInternalAsync(MemoryStream memoryStream)
    {
        var rows = ReadSampleTypeCategoryExcelRows(memoryStream);

        // Store row errors for error file generation
        var rowErrors = new Dictionary<int, List<string>>();

        // Load existing data for validation (using normalized name for matching)
        var existingCategories = await _sampleTypeCategoryRepository.GetListAsync();
        var categoryDict = existingCategories
            .GroupBy(x => StringHelper.NormalizeAndTrim(x.Name).ToLowerInvariant())
            .ToDictionary(g => g.Key, g => g.First());

        var result = new SampleTypeCategoryImportPreviewDto();
        var validationResult = new ImportValidationResult { TotalRows = rows.Count };

        var newCategoryNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var updateCategoryNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var rowNumber = i + 2; // Excel row (1-based, header = 1)

            var item = new SampleTypeCategoryImportPreviewItem
            {
                RowNumber = rowNumber,
                Name = row.Name?.Trim() ?? "",
                Description = row.Description?.Trim(),
                IsValid = true
            };

            var rowErrorMessages = new List<string>();

            // Validate required fields
            if (string.IsNullOrWhiteSpace(row.Name))
            {
                item.IsValid = false;
                var error = "Tên danh mục loại không được để trống";
                rowErrorMessages.Add(error);
                validationResult.Errors.Add(new ImportRowError
                {
                    RowNumber = rowNumber,
                    ColumnName = "Tên Danh mục loại",
                    ErrorMessage = error
                });
                AddRowError(rowErrors, rowNumber, error);
            }
            else
            {
                // Check if category exists (for upsert logic)
                var normalizedName = StringHelper.NormalizeAndTrim(row.Name).ToLowerInvariant();
                if (categoryDict.TryGetValue(normalizedName, out var existingCategory))
                {
                    item.IsNew = false;
                    item.ExistingId = existingCategory.Id;
                    updateCategoryNames.Add(normalizedName);
                }
                else
                {
                    item.IsNew = true;
                    newCategoryNames.Add(normalizedName);
                }
            }

            item.Errors = rowErrorMessages;
            result.Items.Add(item);

            if (item.IsValid)
            {
                validationResult.ValidRows++;
            }
        }

        result.ValidationResult = validationResult;
        result.TotalRows = rows.Count;
        result.ValidRows = validationResult.ValidRows;
        result.InvalidRows = validationResult.InvalidRows;
        result.NewCategories = newCategoryNames.Count;
        result.UpdateCategories = updateCategoryNames.Count;

        // Generate error file if there are errors
        if (!validationResult.IsValid)
        {
            memoryStream.Position = 0;
            var errorFileBytes = GenerateSampleTypeCategoryErrorFile(memoryStream, rowErrors);
            result.ErrorFileBase64 = Convert.ToBase64String(errorFileBytes);
            result.ErrorFileName = "Danh_muc_loai_mau_Loi.xlsx";
        }

        return result;
    }

    private List<SampleTypeCategoryImportRow> ReadSampleTypeCategoryExcelRows(MemoryStream memoryStream)
    {
        var rows = new List<SampleTypeCategoryImportRow>();

        using var workbook = new XLWorkbook(memoryStream);
        var worksheet = workbook.Worksheet(1);
        var lastRowUsed = worksheet.LastRowUsed()?.RowNumber() ?? 1;

        // Start from row 2 (skip header)
        for (int rowNum = 2; rowNum <= lastRowUsed; rowNum++)
        {
            var row = worksheet.Row(rowNum);

            // Skip empty rows
            if (row.IsEmpty()) continue;

            var name = row.Cell(1).GetString()?.Trim();
            var description = row.Cell(2).GetString()?.Trim();

            // Skip if all cells are empty
            if (string.IsNullOrWhiteSpace(name) && string.IsNullOrWhiteSpace(description))
                continue;

            rows.Add(new SampleTypeCategoryImportRow
            {
                Name = name ?? "",
                Description = description
            });
        }

        return rows;
    }

    public async Task<ImportResultDto> ImportSampleTypeCategoriesAsync(byte[] fileBytes)
    {
        using var memoryStream = new MemoryStream(fileBytes);
        var preview = await PreviewSampleTypeCategoriesInternalAsync(memoryStream);

        if (!preview.ValidationResult.IsValid)
        {
            return new ImportResultDto
            {
                Success = false,
                TotalRows = preview.ValidationResult.TotalRows,
                Errors = preview.ValidationResult.Errors,
                ErrorFileBase64 = preview.ErrorFileBase64,
                ErrorFileName = preview.ErrorFileName,
                Message = "Dữ liệu không hợp lệ. Vui lòng kiểm tra và sửa lỗi."
            };
        }

        var newCount = 0;
        var updatedCount = 0;

        // Track processed entities to avoid duplicate operations in same batch
        var processedCategories = new Dictionary<string, SampleTypeCategory>(StringComparer.OrdinalIgnoreCase);

        try
        {
            // Load existing data
            var existingCategories = await _sampleTypeCategoryRepository.GetListAsync();
            foreach (var category in existingCategories)
            {
                var key = StringHelper.NormalizeAndTrim(category.Name).ToLowerInvariant();
                if (!processedCategories.ContainsKey(key))
                {
                    processedCategories[key] = category;
                }
            }

            var validItems = preview.Items.Where(i => i.IsValid).ToList();

            // Process each row
            foreach (var item in validItems)
            {
                var categoryKey = StringHelper.NormalizeAndTrim(item.Name).ToLowerInvariant();

                SampleTypeCategory category;

                // SampleTypeCategory upsert
                if (processedCategories.TryGetValue(categoryKey, out var existingCategory))
                {
                    // Update existing category - use Normalize for both fields
                    existingCategory.Name = StringHelper.Normalize(item.Name);
                    existingCategory.Description = StringHelper.Normalize(item.Description);
                    await _sampleTypeCategoryRepository.UpdateAsync(existingCategory);
                    category = existingCategory;
                    updatedCount++;
                }
                else
                {
                    // Create new category - use Normalize for both fields
                    category = new SampleTypeCategory(
                        _guidGenerator.Create(),
                        StringHelper.Normalize(item.Name),
                        StringHelper.Normalize(item.Description)
                    );
                    await _sampleTypeCategoryRepository.InsertAsync(category);
                    processedCategories[categoryKey] = category;
                    newCount++;
                }
            }

            return new ImportResultDto
            {
                Success = true,
                TotalRows = preview.TotalRows,
                ImportedRows = newCount + updatedCount,
                Message = $"Import thành công! Đã tạo mới {newCount} danh mục, cập nhật {updatedCount} danh mục."
            };
        }
        catch (Exception ex)
        {
            return new ImportResultDto
            {
                Success = false,
                TotalRows = preview.TotalRows,
                Message = $"Lỗi khi import: {ex.Message}"
            };
        }
    }

    private byte[] GenerateSampleTypeCategoryErrorFile(MemoryStream originalStream, Dictionary<int, List<string>> rowErrors)
    {
        originalStream.Position = 0;
        using var workbook = new XLWorkbook(originalStream);
        var worksheet = workbook.Worksheet(1);

        // Add error column header
        var headerRow = worksheet.Row(1);
        var errorColumnIndex = 3; // Column C for errors
        headerRow.Cell(errorColumnIndex).Value = "Lỗi";
        headerRow.Cell(errorColumnIndex).Style.Font.Bold = true;
        headerRow.Cell(errorColumnIndex).Style.Fill.BackgroundColor = XLColor.Yellow;

        var lastRowUsed = worksheet.LastRowUsed()?.RowNumber() ?? 1;

        for (int excelRowNumber = 2; excelRowNumber <= lastRowUsed; excelRowNumber++)
        {
            var dataRowNumber = excelRowNumber;
            var hasError = rowErrors.ContainsKey(dataRowNumber);

            // Highlight error cells
            var errorColumnsForRow = new HashSet<string>();
            if (hasError)
            {
                foreach (var errorMsg in rowErrors[dataRowNumber])
                {
                    if (errorMsg.Contains("Tên danh mục loại"))
                        errorColumnsForRow.Add("Tên Danh mục loại");
                }
            }

            var row = worksheet.Row(excelRowNumber);

            // Column 1: Tên Danh mục loại
            if (errorColumnsForRow.Contains("Tên Danh mục loại"))
            {
                ApplyErrorStyle(row.Cell(1));
            }

            // Column 3: Lỗi
            if (hasError)
            {
                var errorCell = row.Cell(errorColumnIndex);
                errorCell.Value = string.Join("; ", rowErrors[dataRowNumber]);
                errorCell.Style.Font.FontColor = XLColor.Red;
            }
        }

        // Auto-fit columns
        worksheet.Columns().AdjustToContents();

        using var outputStream = new MemoryStream();
        workbook.SaveAs(outputStream);
        return outputStream.ToArray();
    }

    #endregion

    #region SpecimenType Import

    // Template BA 02/12 (Template_nen_mau.xlsx): 2 cột "Tên Danh mục nền mẫu" | "Nền mẫu".
    // Tải template = đổ sẵn mọi nền mẫu chưa xóa (cả đang ngừng) để người nhập biết cái gì đã có.
    // Đọc theo vị trí cột (A, B) nên file cũ tiêu đề "Tên Danh mục loại" vẫn nhập được.
    // Import chỉ thêm mới: tên nền mẫu trùng nền mẫu đã có / trùng trong file → lỗi, không ghi gì
    // (dòng đổ sẵn phải xóa đi trước khi nhập lại).
    public async Task<byte[]> GetSpecimenTypeTemplateAsync()
    {
        var specimenTypes = await _specimenTypeRepository.GetListAsync();

        // Danh mục đã xóa mềm vẫn hiện tên để người dùng thấy đúng quan hệ hiện tại
        List<SampleTypeCategory> categories;
        using (_dataFilter.Disable<ISoftDelete>())
        {
            categories = await _sampleTypeCategoryRepository.GetListAsync();
        }
        var categoryNameById = categories.ToDictionary(c => c.Id, c => c.Name ?? "");

        string CategoryName(SpecimenType st)
            => st.SampleTypeCategoryId.HasValue && categoryNameById.TryGetValue(st.SampleTypeCategoryId.Value, out var n) ? n : "";

        var rows = specimenTypes
            .Select(st => (Category: CategoryName(st), Name: st.Name ?? ""))
            .OrderBy(r => string.IsNullOrEmpty(r.Category) ? 1 : 0) // nền mẫu chưa có danh mục xuống cuối
            .ThenBy(r => r.Category)
            .ThenBy(r => r.Name)
            .ToList();

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Nền mẫu");
        ws.Cell(1, 1).Value = "Tên Danh mục nền mẫu";
        ws.Cell(1, 2).Value = "Nền mẫu";
        ws.Row(1).Style.Font.Bold = true;
        ws.Column(1).Width = 23;
        ws.Column(2).Width = 40;
        ws.SheetView.FreezeRows(1);

        var rowNum = 2;
        foreach (var (category, name) in rows)
        {
            ws.Cell(rowNum, 1).Value = category;
            ws.Cell(rowNum, 2).Value = name;
            rowNum++;
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public async Task<SpecimenTypeImportPreviewDto> PreviewSpecimenTypesAsync(byte[] fileBytes)
    {
        using var memoryStream = new MemoryStream(fileBytes);
        return await PreviewSpecimenTypesInternalAsync(memoryStream);
    }

    private async Task<SpecimenTypeImportPreviewDto> PreviewSpecimenTypesInternalAsync(MemoryStream memoryStream)
    {
        var rows = ReadSpecimenTypeExcelRows(memoryStream);

        if (rows.Count == 0)
        {
            return new SpecimenTypeImportPreviewDto
            {
                ValidationResult = new ImportValidationResult { TotalRows = 0 }
            };
        }

        // Store row errors for error file generation
        var rowErrors = new Dictionary<int, List<string>>();

        List<SampleTypeCategory> categories;
        List<SpecimenType> allSpecimenTypes;
        // Mã NM sinh tiếp theo tính cả nền mẫu đã xóa mềm (tránh trùng mã)
        using (_dataFilter.Disable<ISoftDelete>())
        {
            categories = await _sampleTypeCategoryRepository.GetListAsync();
            allSpecimenTypes = await _specimenTypeRepository.GetListAsync();
        }

        var categoryDict = categories
            .Where(x => !x.IsDeleted)
            .GroupBy(x => AdminKey(x.Name))
            .ToDictionary(g => g.Key, g => g.OrderByDescending(c => c.IsActive).First());

        // Trùng tên: so với nền mẫu chưa xóa (kể cả đang ngừng), không phân biệt hoa/thường
        var existingByKey = allSpecimenTypes
            .Where(x => !x.IsDeleted)
            .GroupBy(x => AdminKey(x.Name))
            .ToDictionary(g => g.Key, g => g.First());

        var codeCounter = allSpecimenTypes
            .Where(x => x.Code.StartsWith("NM"))
            .Select(x => int.TryParse(x.Code.Substring(2), out var num) ? num : 0)
            .DefaultIfEmpty(0)
            .Max();

        var result = new SpecimenTypeImportPreviewDto();
        var validationResult = new ImportValidationResult { TotalRows = rows.Count };
        var firstRowByKey = new Dictionary<string, int>();

        void AddError(SpecimenTypeImportPreviewGroup group, string columnName, string error, string? value = null)
        {
            group.IsValid = false;
            group.Errors.Add(error);
            validationResult.Errors.Add(new ImportRowError
            {
                RowNumber = group.RowNumber,
                ColumnName = columnName,
                ErrorMessage = error,
                Value = value
            });
            AddRowError(rowErrors, group.RowNumber, error);
        }

        foreach (var row in rows)
        {
            var specimenTypeKey = AdminKey(row.SpecimenTypeName);
            var previewGroup = new SpecimenTypeImportPreviewGroup
            {
                RowNumber = row.RowNumber,
                CategoryName = StringHelper.NormalizeAndTrim(row.CategoryName),
                SpecimenTypeName = StringHelper.NormalizeAndTrim(row.SpecimenTypeName),
                IsNew = true,
                IsValid = true
            };
            result.Groups.Add(previewGroup);

            // Danh mục nền mẫu
            if (string.IsNullOrWhiteSpace(row.CategoryName))
                AddError(previewGroup, "Tên Danh mục nền mẫu", "Tên danh mục nền mẫu không được để trống");
            else if (!categoryDict.TryGetValue(AdminKey(row.CategoryName), out var category))
                AddError(previewGroup, "Tên Danh mục nền mẫu", $"Không tìm thấy danh mục nền mẫu: {previewGroup.CategoryName}", previewGroup.CategoryName);
            else
                previewGroup.CategoryId = category.Id;

            // Nền mẫu
            if (specimenTypeKey.Length == 0)
            {
                AddError(previewGroup, "Nền mẫu", "Nền mẫu không được để trống");
            }
            else
            {
                if (previewGroup.SpecimenTypeName.Length > MasterDataNameMaxLength)
                    AddError(previewGroup, "Nền mẫu", $"Nền mẫu tối đa {MasterDataNameMaxLength} ký tự (hiện {previewGroup.SpecimenTypeName.Length})");

                if (firstRowByKey.TryGetValue(specimenTypeKey, out var firstRow))
                    AddError(previewGroup, "Nền mẫu", $"Nền mẫu trùng với dòng {firstRow} trong file", previewGroup.SpecimenTypeName);
                else
                    firstRowByKey[specimenTypeKey] = row.RowNumber;

                if (existingByKey.TryGetValue(specimenTypeKey, out var existing))
                {
                    previewGroup.ExistingId = existing.Id;
                    AddError(previewGroup, "Nền mẫu", existing.IsActive
                        ? $"Nền mẫu đã tồn tại ({existing.Code})"
                        : $"Nền mẫu đã tồn tại ({existing.Code}, đang ngừng sử dụng)", previewGroup.SpecimenTypeName);
                }
            }

            if (previewGroup.IsValid)
            {
                codeCounter++;
                previewGroup.GeneratedCode = $"NM{codeCounter:D4}";
                validationResult.ValidRows++;
            }
        }

        result.ValidationResult = validationResult;
        result.TotalSpecimenTypes = result.Groups.Count;
        result.NewSpecimenTypes = result.Groups.Count(g => g.IsValid);
        result.UpdateSpecimenTypes = 0;

        // Generate error file if there are errors
        if (!validationResult.IsValid)
        {
            memoryStream.Position = 0;
            var errorFileBytes = GenerateSpecimenTypeErrorFile(memoryStream, rowErrors);
            result.ErrorFileBase64 = Convert.ToBase64String(errorFileBytes);
            result.ErrorFileName = "Nen_Mau_Loi.xlsx";
        }

        return result;
    }

    private List<SpecimenTypeImportRow> ReadSpecimenTypeExcelRows(MemoryStream memoryStream)
    {
        var rows = new List<SpecimenTypeImportRow>();

        using var workbook = OpenUploadedWorkbook(memoryStream);
        var worksheet = workbook.Worksheet(1);
        var lastRowUsed = worksheet.LastRowUsed()?.RowNumber() ?? 1;

        // Đọc theo vị trí cột nhưng vẫn kiểm tiêu đề, tránh nhận nhầm file khác template:
        // A = "Tên Danh mục nền mẫu" (cũ: "Tên Danh mục loại"), B = "Nền mẫu" (cũ: "Loại mẫu").
        var headerA = AdminKey(worksheet.Cell(1, 1).GetString());
        var headerB = AdminKey(worksheet.Cell(1, 2).GetString());
        if (!headerA.Contains("danh mục") || !(headerB.Contains("nền mẫu") || headerB.Contains("loại mẫu")))
            throw new UserFriendlyException("File không đúng template: cột A phải là 'Tên Danh mục nền mẫu', cột B là 'Nền mẫu'. Vui lòng tải lại template.");

        // Start from row 2 (skip header)
        for (int rowNum = 2; rowNum <= lastRowUsed; rowNum++)
        {
            var row = worksheet.Row(rowNum);

            // Skip empty rows
            if (row.IsEmpty()) continue;

            // Chỉ đọc cột A (Danh mục nền mẫu) + B (Nền mẫu) theo vị trí — tiêu đề mới "Tên Danh mục nền mẫu"
            // hay cũ "Tên Danh mục loại" đều được. File mẫu cũ còn cột C "Tên chỉ tiêu" thì bỏ qua.
            // Gộp khoảng trắng thừa (cả NBSP/tab) — tên lưu ra giống tên dùng để so trùng
            var categoryName = System.Text.RegularExpressions.Regex.Replace(row.Cell(1).GetString() ?? "", @"\s+", " ").Trim();
            var specimenTypeName = System.Text.RegularExpressions.Regex.Replace(row.Cell(2).GetString() ?? "", @"\s+", " ").Trim();

            // Skip if all cells are empty
            if (string.IsNullOrWhiteSpace(categoryName) &&
                string.IsNullOrWhiteSpace(specimenTypeName))
                continue;

            rows.Add(new SpecimenTypeImportRow
            {
                RowNumber = rowNum,
                CategoryName = categoryName ?? "",
                SpecimenTypeName = specimenTypeName ?? ""
            });
        }

        return rows;
    }

    public async Task<ImportResultDto> ImportSpecimenTypesAsync(byte[] fileBytes)
    {
        using var memoryStream = new MemoryStream(fileBytes);
        var preview = await PreviewSpecimenTypesInternalAsync(memoryStream);

        if (!preview.ValidationResult.IsValid)
        {
            return new ImportResultDto
            {
                Success = false,
                TotalRows = preview.ValidationResult.TotalRows,
                Errors = preview.ValidationResult.Errors,
                ErrorFileBase64 = preview.ErrorFileBase64,
                ErrorFileName = preview.ErrorFileName,
                Message = "Dữ liệu không hợp lệ. Vui lòng kiểm tra và sửa lỗi."
            };
        }

        if (preview.Groups.Count == 0)
        {
            return new ImportResultDto
            {
                Success = false,
                TotalRows = 0,
                Message = "File không có dòng dữ liệu nào."
            };
        }

        // Không bắt exception: lỗi giữa chừng → UoW rollback, không lưu nửa vời
        foreach (var group in preview.Groups)
        {
            var specimenType = new SpecimenType(
                _guidGenerator.Create(),
                group.GeneratedCode!,
                StringHelper.Normalize(group.SpecimenTypeName)
            )
            {
                SampleTypeCategoryId = group.CategoryId
            };
            await _specimenTypeRepository.InsertAsync(specimenType);
        }

        return new ImportResultDto
        {
            Success = true,
            TotalRows = preview.ValidationResult.TotalRows,
            ImportedRows = preview.Groups.Count,
            Message = $"Import thành công! Đã tạo mới {preview.Groups.Count} nền mẫu."
        };
    }

    private byte[] GenerateSpecimenTypeErrorFile(MemoryStream originalStream, Dictionary<int, List<string>> rowErrors)
    {
        originalStream.Position = 0;
        using var workbook = new XLWorkbook(originalStream);
        var worksheet = workbook.Worksheet(1);

        // Add error column header
        var headerRow = worksheet.Row(1);
        // Cột lỗi nằm sau cột cuối (file mới 2 cột → C; file mẫu cũ còn cột "Tên chỉ tiêu" → D)
        var errorColumnIndex = Math.Max(3, (worksheet.LastColumnUsed()?.ColumnNumber() ?? 2) + 1);
        headerRow.Cell(errorColumnIndex).Value = "Lỗi";
        headerRow.Cell(errorColumnIndex).Style.Font.Bold = true;
        headerRow.Cell(errorColumnIndex).Style.Fill.BackgroundColor = XLColor.Yellow;

        var lastRowUsed = worksheet.LastRowUsed()?.RowNumber() ?? 1;

        for (int excelRowNumber = 2; excelRowNumber <= lastRowUsed; excelRowNumber++)
        {
            var dataRowNumber = excelRowNumber;
            var hasError = rowErrors.ContainsKey(dataRowNumber);

            // Highlight error cells
            var errorColumnsForRow = new HashSet<string>();
            if (hasError)
            {
                foreach (var errorMsg in rowErrors[dataRowNumber])
                {
                    if (errorMsg.Contains("danh mục nền mẫu"))
                        errorColumnsForRow.Add("CategoryName");
                    if (errorMsg.Contains("Nền mẫu"))
                        errorColumnsForRow.Add("SpecimenTypeName");
                }
            }

            var row = worksheet.Row(excelRowNumber);

            // Column 1: Tên Danh mục nền mẫu
            if (errorColumnsForRow.Contains("CategoryName"))
            {
                ApplyErrorStyle(row.Cell(1));
            }

            // Column 2: Nền mẫu
            if (errorColumnsForRow.Contains("SpecimenTypeName"))
            {
                ApplyErrorStyle(row.Cell(2));
            }

            // Cột Lỗi
            if (hasError)
            {
                var errorCell = row.Cell(errorColumnIndex);
                errorCell.Value = string.Join("; ", rowErrors[dataRowNumber]);
                errorCell.Style.Font.FontColor = XLColor.Red;
            }
        }

        // Auto-fit columns
        worksheet.Columns().AdjustToContents();

        using var outputStream = new MemoryStream();
        workbook.SaveAs(outputStream);
        return outputStream.ToArray();
    }

    #endregion

    #region Note Import

    public async Task<byte[]> GetNoteTemplateAsync()
    {
        var notes = await _noteRepository.GetListAsync();
        var activeNotes = notes.Where(n => n.IsActive).ToList();

        if (activeNotes.Count == 0)
            return ReadStaticTemplate("Ghi chú.xlsx");

        var templateData = activeNotes
            .OrderBy(n => n.SortOrder)
            .ThenBy(n => n.Content)
            .Select(n => new Dictionary<string, object>
            {
                { "Ghi chú", n.Content ?? "" }
            }).ToList();

        using var stream = new MemoryStream();
        MiniExcelLibs.MiniExcel.SaveAs(stream, templateData);
        return stream.ToArray();
    }

    public async Task<NoteImportPreviewDto> PreviewNotesAsync(byte[] fileBytes)
    {
        using var memoryStream = new MemoryStream(fileBytes);
        return await PreviewNotesInternalAsync(memoryStream);
    }

    private async Task<NoteImportPreviewDto> PreviewNotesInternalAsync(MemoryStream memoryStream)
    {
        var rows = ReadNoteExcelRows(memoryStream);

        // Store row errors for error file generation
        var rowErrors = new Dictionary<int, List<string>>();

        // Load existing data for validation (using normalized content for matching)
        var existingNotes = await _noteRepository.GetListAsync();
        var noteDict = existingNotes
            .GroupBy(x => StringHelper.NormalizeAndTrim(x.Content).ToLowerInvariant())
            .ToDictionary(g => g.Key, g => g.First());

        var result = new NoteImportPreviewDto();
        var validationResult = new ImportValidationResult { TotalRows = rows.Count };

        var newNoteContents = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var updateNoteContents = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var rowNumber = i + 2; // Excel row (1-based, header = 1)

            var item = new NoteImportPreviewItem
            {
                RowNumber = rowNumber,
                Content = row.Content?.Trim() ?? "",
                IsValid = true
            };

            var rowErrorMessages = new List<string>();

            // Validate required fields
            if (string.IsNullOrWhiteSpace(row.Content))
            {
                item.IsValid = false;
                var error = "Nội dung ghi chú không được để trống";
                rowErrorMessages.Add(error);
                validationResult.Errors.Add(new ImportRowError
                {
                    RowNumber = rowNumber,
                    ColumnName = "Ghi chú",
                    ErrorMessage = error
                });
                AddRowError(rowErrors, rowNumber, error);
            }
            else
            {
                // Check if note exists (for upsert logic)
                var normalizedContent = StringHelper.NormalizeAndTrim(row.Content).ToLowerInvariant();
                if (noteDict.TryGetValue(normalizedContent, out var existingNote))
                {
                    item.IsNew = false;
                    item.ExistingId = existingNote.Id;
                    updateNoteContents.Add(normalizedContent);
                }
                else
                {
                    item.IsNew = true;
                    newNoteContents.Add(normalizedContent);
                }
            }

            item.Errors = rowErrorMessages;
            result.Items.Add(item);

            if (item.IsValid)
            {
                validationResult.ValidRows++;
            }
        }

        result.ValidationResult = validationResult;
        result.TotalRows = rows.Count;
        result.ValidRows = validationResult.ValidRows;
        result.InvalidRows = validationResult.InvalidRows;
        result.NewNotes = newNoteContents.Count;
        result.UpdateNotes = updateNoteContents.Count;

        // Generate error file if there are errors
        if (!validationResult.IsValid)
        {
            memoryStream.Position = 0;
            var errorFileBytes = GenerateNoteErrorFile(memoryStream, rowErrors);
            result.ErrorFileBase64 = Convert.ToBase64String(errorFileBytes);
            result.ErrorFileName = "Ghi_chu_Loi.xlsx";
        }

        return result;
    }

    private List<NoteImportRow> ReadNoteExcelRows(MemoryStream memoryStream)
    {
        var rows = new List<NoteImportRow>();

        using var workbook = new XLWorkbook(memoryStream);
        var worksheet = workbook.Worksheet(1);
        var lastRowUsed = worksheet.LastRowUsed()?.RowNumber() ?? 1;

        // Start from row 2 (skip header)
        for (int rowNum = 2; rowNum <= lastRowUsed; rowNum++)
        {
            var row = worksheet.Row(rowNum);

            // Skip empty rows
            if (row.IsEmpty()) continue;

            var content = row.Cell(1).GetString()?.Trim();

            // Skip if cell is empty
            if (string.IsNullOrWhiteSpace(content))
                continue;

            rows.Add(new NoteImportRow
            {
                Content = content
            });
        }

        return rows;
    }

    public async Task<ImportResultDto> ImportNotesAsync(byte[] fileBytes)
    {
        using var memoryStream = new MemoryStream(fileBytes);
        var preview = await PreviewNotesInternalAsync(memoryStream);

        if (!preview.ValidationResult.IsValid)
        {
            return new ImportResultDto
            {
                Success = false,
                TotalRows = preview.ValidationResult.TotalRows,
                Errors = preview.ValidationResult.Errors,
                ErrorFileBase64 = preview.ErrorFileBase64,
                ErrorFileName = preview.ErrorFileName,
                Message = "Dữ liệu không hợp lệ. Vui lòng kiểm tra và sửa lỗi."
            };
        }

        var newCount = 0;
        var updatedCount = 0;

        // Track processed entities to avoid duplicate operations in same batch
        var processedNotes = new Dictionary<string, Note>(StringComparer.OrdinalIgnoreCase);

        try
        {
            // Load existing data
            var existingNotes = await _noteRepository.GetListAsync();
            foreach (var note in existingNotes)
            {
                var key = StringHelper.NormalizeAndTrim(note.Content).ToLowerInvariant();
                if (!processedNotes.ContainsKey(key))
                {
                    processedNotes[key] = note;
                }
            }

            var validItems = preview.Items.Where(i => i.IsValid).ToList();

            // Get next code number for new notes
            var nextCodeNumber = await GetNextNoteCodeNumberAsync();

            // Process each row
            foreach (var item in validItems)
            {
                var noteKey = StringHelper.NormalizeAndTrim(item.Content).ToLowerInvariant();

                // Note upsert
                if (processedNotes.TryGetValue(noteKey, out var existingNote))
                {
                    // Update existing note - use Normalize for content
                    existingNote.Content = StringHelper.Normalize(item.Content);
                    await _noteRepository.UpdateAsync(existingNote);
                    updatedCount++;
                }
                else
                {
                    // Create new note with generated code
                    var code = $"GC-{nextCodeNumber:D4}";
                    nextCodeNumber++;

                    var newNote = new Note(
                        GuidGenerator.Create(),
                        code,
                        StringHelper.Normalize(item.Content)
                    )
                    {
                        IsActive = true,
                        SortOrder = 0
                    };
                    await _noteRepository.InsertAsync(newNote);
                    processedNotes[noteKey] = newNote;
                    newCount++;
                }
            }

            return new ImportResultDto
            {
                Success = true,
                TotalRows = preview.ValidationResult.TotalRows,
                ImportedRows = newCount + updatedCount,
                Message = $"Import thành công: {newCount} ghi chú mới, {updatedCount} ghi chú cập nhật."
            };
        }
        catch (Exception ex)
        {
            return new ImportResultDto
            {
                Success = false,
                TotalRows = preview.ValidationResult.TotalRows,
                Message = $"Lỗi khi import: {ex.Message}"
            };
        }
    }

    private byte[] GenerateNoteErrorFile(MemoryStream originalStream, Dictionary<int, List<string>> rowErrors)
    {
        using var workbook = new XLWorkbook(originalStream);
        var worksheet = workbook.Worksheet(1);

        // Find or add error column (column 2 since we only have 1 column)
        var errorColumnIndex = 2;
        var headerRow = worksheet.Row(1);
        headerRow.Cell(errorColumnIndex).Value = "Lỗi";
        headerRow.Cell(errorColumnIndex).Style.Font.Bold = true;
        headerRow.Cell(errorColumnIndex).Style.Font.FontColor = XLColor.Red;

        var lastRowUsed = worksheet.LastRowUsed()?.RowNumber() ?? 1;

        // Add errors to rows
        int dataRowNumber = 2;
        for (int rowNum = 2; rowNum <= lastRowUsed; rowNum++)
        {
            var row = worksheet.Row(rowNum);
            if (row.IsEmpty()) continue;

            var content = row.Cell(1).GetString()?.Trim();
            if (string.IsNullOrWhiteSpace(content)) continue;

            var hasError = rowErrors.ContainsKey(dataRowNumber);

            // Column 2: Lỗi
            if (hasError)
            {
                var errorCell = row.Cell(errorColumnIndex);
                errorCell.Value = string.Join("; ", rowErrors[dataRowNumber]);
                errorCell.Style.Font.FontColor = XLColor.Red;
            }

            dataRowNumber++;
        }

        // Auto-fit columns
        worksheet.Columns().AdjustToContents();

        using var outputStream = new MemoryStream();
        workbook.SaveAs(outputStream);
        return outputStream.ToArray();
    }

    /// <summary>
    /// Get the next code number for new notes (GC-XXXX)
    /// </summary>
    private async Task<int> GetNextNoteCodeNumberAsync()
    {
        var existingNotes = await _noteRepository.GetListAsync();
        var codes = existingNotes
            .Where(n => n.Code.StartsWith("GC-"))
            .Select(n => n.Code)
            .ToList();

        int maxNumber = 0;
        foreach (var code in codes)
        {
            var numberPart = code.Replace("GC-", "");
            if (int.TryParse(numberPart, out var num) && num > maxNumber)
            {
                maxNumber = num;
            }
        }

        return maxNumber + 1;
    }

    #endregion

    #region TestResultValue Import

    public async Task<byte[]> GetTestResultValueTemplateAsync()
    {
        var trvQuery = await _testResultValueRepository.GetQueryableAsync();
        var trviQuery = await _testResultValueIndicatorRepository.GetQueryableAsync();
        var indicatorQuery = await _indicatorRepository.GetQueryableAsync();
        var specimenTypeQuery = await _specimenTypeRepository.GetQueryableAsync();

        var resultValues = await AsyncExecuter.ToListAsync(
            from trv in trvQuery
            where trv.IsActive
            orderby trv.Name
            select new { trv.Id, trv.Name, trv.Description }
        );

        if (resultValues.Count == 0)
            return ReadStaticTemplate("Kết quả.xlsx");

        var links = await AsyncExecuter.ToListAsync(
            from trvi in trviQuery
            join ind in indicatorQuery on trvi.IndicatorId equals ind.Id
            join st in specimenTypeQuery on trvi.SpecimenTypeId equals st.Id into stj
            from st in stj.DefaultIfEmpty()
            where trvi.IsActive
            select new { trvi.TestResultValueId, IndicatorName = ind.Name, SpecimenTypeName = st != null ? st.Name : "" }
        );
        var linksByValue = links.GroupBy(x => x.TestResultValueId).ToDictionary(g => g.Key, g => g.ToList());

        var templateData = new List<Dictionary<string, object>>();

        foreach (var rv in resultValues)
        {
            if (linksByValue.TryGetValue(rv.Id, out var rvLinks) && rvLinks.Count > 0)
            {
                foreach (var link in rvLinks)
                {
                    templateData.Add(new Dictionary<string, object>
                    {
                        { "Tên kết quả", rv.Name ?? "" },
                        { "Mô tả", rv.Description ?? "" },
                        { "Nền mẫu", link.SpecimenTypeName ?? "" },
                        { "Chỉ tiêu", link.IndicatorName ?? "" }
                    });
                }
            }
            else
            {
                templateData.Add(new Dictionary<string, object>
                {
                    { "Tên kết quả", rv.Name ?? "" },
                    { "Mô tả", rv.Description ?? "" },
                    { "Nền mẫu", "" },
                    { "Chỉ tiêu", "" }
                });
            }
        }

        using var stream = new MemoryStream();
        MiniExcelLibs.MiniExcel.SaveAs(stream, templateData);
        return stream.ToArray();
    }

    public async Task<TestResultValueImportPreviewDto> PreviewTestResultValuesAsync(byte[] fileBytes)
    {
        using var memoryStream = new MemoryStream(fileBytes);
        return await PreviewTestResultValuesInternalAsync(memoryStream);
    }

    private async Task<TestResultValueImportPreviewDto> PreviewTestResultValuesInternalAsync(MemoryStream memoryStream)
    {
        var rows = ReadTestResultValueExcelRows(memoryStream);

        if (rows.Count == 0)
        {
            return new TestResultValueImportPreviewDto
            {
                ValidationResult = new ImportValidationResult { TotalRows = 0 }
            };
        }

        // Store row errors for error file generation
        var rowErrors = new Dictionary<int, List<string>>();

        // Load existing data for validation
        using (_dataFilter.Disable<ISoftDelete>())
        {
            var existingSpecimenTypes = await _specimenTypeRepository.GetListAsync();
            var specimenTypeDict = existingSpecimenTypes
                .GroupBy(x => StringHelper.NormalizeAndTrim(x.Name).ToLowerInvariant())
                .ToDictionary(g => g.Key, g => g.First());

            var existingIndicators = await _indicatorRepository.GetListAsync();
            var indicatorDict = existingIndicators
                .GroupBy(x => StringHelper.NormalizeAndTrim(x.Name).ToLowerInvariant())
                .ToDictionary(g => g.Key, g => g.First());

            // Get specimen type indicators for validation (indicator must belong to specimen type)
            var specimenTypeIndicators = await _specimenTypeIndicatorRepository.GetListAsync();
            var specimenTypeIndicatorSet = specimenTypeIndicators
                .Where(x => x.IsActive)
                .Select(x => (x.SpecimenTypeId, x.IndicatorId))
                .ToHashSet();

            var existingTestResultValues = await _testResultValueRepository.GetListAsync();
            var testResultValueDict = existingTestResultValues
                .GroupBy(x => StringHelper.NormalizeAndTrim(x.Name).ToLowerInvariant())
                .ToDictionary(g => g.Key, g => g.First());

            // Get existing TestResultValue-Indicator links
            var existingLinks = await _testResultValueIndicatorRepository.GetListAsync();
            var existingLinkSet = existingLinks
                .Select(x => (x.TestResultValueId, x.IndicatorId, x.SpecimenTypeId))
                .ToHashSet();

            var result = new TestResultValueImportPreviewDto();
            var validationResult = new ImportValidationResult { TotalRows = rows.Count };

            // Group rows by ResultName (Tên kết quả)
            var groupedRows = rows
                .Select((row, index) => new { Row = row, Index = index, RowNumber = index + 2 })
                .GroupBy(x => StringHelper.NormalizeAndTrim(x.Row.ResultName).ToLowerInvariant())
                .ToList();

            foreach (var group in groupedRows)
            {
                var firstRow = group.First();
                var resultNameKey = group.Key;

                var previewGroup = new TestResultValueImportPreviewGroup
                {
                    ResultName = firstRow.Row.ResultName?.Trim() ?? "",
                    Description = firstRow.Row.Description?.Trim()
                };

                // Validate result name (required)
                if (string.IsNullOrWhiteSpace(firstRow.Row.ResultName))
                {
                    foreach (var item in group)
                    {
                        var error = "Tên kết quả không được để trống";
                        validationResult.Errors.Add(new ImportRowError
                        {
                            RowNumber = item.RowNumber,
                            ColumnName = "Tên kết quả",
                            ErrorMessage = error
                        });
                        AddRowError(rowErrors, item.RowNumber, error);
                    }
                    // Skip this group as result name is invalid
                    continue;
                }

                // Check if result exists (for upsert logic)
                if (testResultValueDict.TryGetValue(resultNameKey, out var existingResult))
                {
                    previewGroup.IsNew = false;
                    previewGroup.ExistingId = existingResult.Id;
                }
                else
                {
                    previewGroup.IsNew = true;
                }

                var groupIsValid = true;

                // Validate indicators for each row in the group
                foreach (var item in group)
                {
                    // Skip rows without SpecimenType AND Indicator (they just define the result itself)
                    if (string.IsNullOrWhiteSpace(item.Row.SpecimenTypeName) &&
                        string.IsNullOrWhiteSpace(item.Row.IndicatorName))
                    {
                        continue;
                    }

                    var indicatorItem = new TestResultValueIndicatorImportItem
                    {
                        RowNumber = item.RowNumber,
                        SpecimenTypeName = item.Row.SpecimenTypeName?.Trim(),
                        IndicatorName = item.Row.IndicatorName?.Trim(),
                        IsValid = true
                    };

                    // If indicator is provided, specimen type must also be provided
                    if (!string.IsNullOrWhiteSpace(item.Row.IndicatorName) &&
                        string.IsNullOrWhiteSpace(item.Row.SpecimenTypeName))
                    {
                        indicatorItem.IsValid = false;
                        indicatorItem.ErrorMessage = "Cần chọn nền mẫu khi có chỉ tiêu";
                        groupIsValid = false;
                        validationResult.Errors.Add(new ImportRowError
                        {
                            RowNumber = item.RowNumber,
                            ColumnName = "Nền mẫu",
                            ErrorMessage = indicatorItem.ErrorMessage
                        });
                        AddRowError(rowErrors, item.RowNumber, indicatorItem.ErrorMessage);
                        previewGroup.Indicators.Add(indicatorItem);
                        continue;
                    }

                    // Validate specimen type exists
                    SpecimenType? specimenType = null;
                    if (!string.IsNullOrWhiteSpace(item.Row.SpecimenTypeName))
                    {
                        var specimenTypeKey = StringHelper.NormalizeAndTrim(item.Row.SpecimenTypeName).ToLowerInvariant();
                        if (!specimenTypeDict.TryGetValue(specimenTypeKey, out specimenType))
                        {
                            indicatorItem.IsValid = false;
                            indicatorItem.ErrorMessage = $"Không tìm thấy nền mẫu: {item.Row.SpecimenTypeName}";
                            groupIsValid = false;
                            validationResult.Errors.Add(new ImportRowError
                            {
                                RowNumber = item.RowNumber,
                                ColumnName = "Nền mẫu",
                                ErrorMessage = indicatorItem.ErrorMessage,
                                Value = item.Row.SpecimenTypeName
                            });
                            AddRowError(rowErrors, item.RowNumber, indicatorItem.ErrorMessage);
                            previewGroup.Indicators.Add(indicatorItem);
                            continue;
                        }
                        indicatorItem.SpecimenTypeId = specimenType.Id;
                    }

                    // Validate indicator exists
                    Indicator? indicator = null;
                    if (!string.IsNullOrWhiteSpace(item.Row.IndicatorName))
                    {
                        var indicatorKey = StringHelper.NormalizeAndTrim(item.Row.IndicatorName).ToLowerInvariant();
                        if (!indicatorDict.TryGetValue(indicatorKey, out indicator))
                        {
                            indicatorItem.IsValid = false;
                            indicatorItem.ErrorMessage = $"Không tìm thấy chỉ tiêu: {item.Row.IndicatorName}";
                            groupIsValid = false;
                            validationResult.Errors.Add(new ImportRowError
                            {
                                RowNumber = item.RowNumber,
                                ColumnName = "Chỉ tiêu",
                                ErrorMessage = indicatorItem.ErrorMessage,
                                Value = item.Row.IndicatorName
                            });
                            AddRowError(rowErrors, item.RowNumber, indicatorItem.ErrorMessage);
                            previewGroup.Indicators.Add(indicatorItem);
                            continue;
                        }
                        indicatorItem.IndicatorId = indicator.Id;

                        // Validate indicator belongs to specimen type
                        if (specimenType != null && !specimenTypeIndicatorSet.Contains((specimenType.Id, indicator.Id)))
                        {
                            indicatorItem.IsValid = false;
                            indicatorItem.ErrorMessage = $"Chỉ tiêu '{item.Row.IndicatorName}' không thuộc nền mẫu '{item.Row.SpecimenTypeName}'";
                            groupIsValid = false;
                            validationResult.Errors.Add(new ImportRowError
                            {
                                RowNumber = item.RowNumber,
                                ColumnName = "Chỉ tiêu",
                                ErrorMessage = indicatorItem.ErrorMessage,
                                Value = item.Row.IndicatorName
                            });
                            AddRowError(rowErrors, item.RowNumber, indicatorItem.ErrorMessage);
                        }
                    }

                    previewGroup.Indicators.Add(indicatorItem);
                }

                // Count valid rows
                if (groupIsValid)
                {
                    validationResult.ValidRows += group.Count();
                }

                result.Groups.Add(previewGroup);
            }

            result.ValidationResult = validationResult;
            result.TotalResults = result.Groups.Count;
            result.NewResults = result.Groups.Count(g => g.IsNew);
            result.UpdateResults = result.Groups.Count(g => !g.IsNew);
            result.TotalIndicators = result.Groups.Sum(g => g.Indicators.Count(i => i.IsValid && i.IndicatorId.HasValue));

            // Generate error file if there are errors
            if (!validationResult.IsValid)
            {
                memoryStream.Position = 0;
                var errorFileBytes = GenerateTestResultValueErrorFile(memoryStream, rowErrors);
                result.ErrorFileBase64 = Convert.ToBase64String(errorFileBytes);
                result.ErrorFileName = "Ket_Qua_Loi.xlsx";
            }

            return result;
        }
    }

    private List<TestResultValueImportRow> ReadTestResultValueExcelRows(MemoryStream memoryStream)
    {
        var rows = new List<TestResultValueImportRow>();

        using var workbook = new XLWorkbook(memoryStream);
        var worksheet = workbook.Worksheet(1);
        var lastRowUsed = worksheet.LastRowUsed()?.RowNumber() ?? 1;

        // Start from row 2 (skip header)
        for (int rowNum = 2; rowNum <= lastRowUsed; rowNum++)
        {
            var row = worksheet.Row(rowNum);

            // Skip empty rows
            if (row.IsEmpty()) continue;

            var resultName = row.Cell(1).GetString()?.Trim();
            var description = row.Cell(2).GetString()?.Trim();
            var specimenTypeName = row.Cell(3).GetString()?.Trim();
            var indicatorName = row.Cell(4).GetString()?.Trim();

            // Skip if all cells are empty
            if (string.IsNullOrWhiteSpace(resultName) &&
                string.IsNullOrWhiteSpace(description) &&
                string.IsNullOrWhiteSpace(specimenTypeName) &&
                string.IsNullOrWhiteSpace(indicatorName))
                continue;

            rows.Add(new TestResultValueImportRow
            {
                ResultName = resultName ?? "",
                Description = description,
                SpecimenTypeName = specimenTypeName,
                IndicatorName = indicatorName
            });
        }

        return rows;
    }

    public async Task<ImportResultDto> ImportTestResultValuesAsync(byte[] fileBytes)
    {
        using var memoryStream = new MemoryStream(fileBytes);
        var preview = await PreviewTestResultValuesInternalAsync(memoryStream);

        if (!preview.ValidationResult.IsValid)
        {
            return new ImportResultDto
            {
                Success = false,
                TotalRows = preview.ValidationResult.TotalRows,
                Errors = preview.ValidationResult.Errors,
                ErrorFileBase64 = preview.ErrorFileBase64,
                ErrorFileName = preview.ErrorFileName,
                Message = "Dữ liệu không hợp lệ. Vui lòng kiểm tra và sửa lỗi."
            };
        }

        var newResultCount = 0;
        var updatedResultCount = 0;
        var newIndicatorLinkCount = 0;

        try
        {
            // Get existing TestResultValue-Indicator links for duplicate check
            var existingLinks = await _testResultValueIndicatorRepository.GetListAsync();
            var linkSet = existingLinks
                .Select(x => (x.TestResultValueId, x.IndicatorId, x.SpecimenTypeId))
                .ToHashSet();

            // Get max code number for auto-generation
            var existingTestResultValues = await _testResultValueRepository.GetListAsync();
            var maxCodeNumber = existingTestResultValues
                .Where(x => x.Code.StartsWith("KQ-"))
                .Select(x =>
                {
                    var numPart = x.Code.Substring(3);
                    return int.TryParse(numPart, out var num) ? num : 0;
                })
                .DefaultIfEmpty(0)
                .Max();
            var codeCounter = maxCodeNumber;

            var validGroups = preview.Groups.Where(g =>
                !string.IsNullOrWhiteSpace(g.ResultName) &&
                g.Indicators.All(i => i.IsValid || (!i.IndicatorId.HasValue && !i.SpecimenTypeId.HasValue))
            ).ToList();

            foreach (var group in validGroups)
            {
                TestResultValue testResultValue;

                if (group.IsNew)
                {
                    // Generate new code
                    codeCounter++;
                    var code = $"KQ-{codeCounter:D4}";

                    // Create new test result value
                    testResultValue = new TestResultValue(
                        _guidGenerator.Create(),
                        code,
                        StringHelper.Normalize(group.ResultName)
                    )
                    {
                        Description = group.Description != null ? StringHelper.Normalize(group.Description) : null,
                        IsActive = true,
                        SortOrder = 0
                    };
                    await _testResultValueRepository.InsertAsync(testResultValue);
                    newResultCount++;
                }
                else
                {
                    // Update existing test result value
                    testResultValue = await _testResultValueRepository.GetAsync(group.ExistingId!.Value);
                    testResultValue.Name = StringHelper.Normalize(group.ResultName);
                    testResultValue.Description = group.Description != null ? StringHelper.Normalize(group.Description) : null;
                    await _testResultValueRepository.UpdateAsync(testResultValue);
                    updatedResultCount++;
                }

                // Add indicator links
                foreach (var indicatorItem in group.Indicators.Where(i => i.IsValid && i.IndicatorId.HasValue && i.SpecimenTypeId.HasValue))
                {
                    var linkKey = (testResultValue.Id, indicatorItem.IndicatorId!.Value, indicatorItem.SpecimenTypeId!.Value);

                    // Skip if already exists
                    if (linkSet.Contains(linkKey))
                        continue;

                    var indicator = new TestResultValueIndicator(
                        _guidGenerator.Create(),
                        testResultValue.Id,
                        indicatorItem.IndicatorId!.Value,
                        indicatorItem.SpecimenTypeId!.Value
                    );
                    await _testResultValueIndicatorRepository.InsertAsync(indicator);
                    linkSet.Add(linkKey);
                    newIndicatorLinkCount++;
                }
            }

            return new ImportResultDto
            {
                Success = true,
                TotalRows = preview.ValidationResult.TotalRows,
                ImportedRows = newResultCount + updatedResultCount,
                Message = $"Import thành công! Đã tạo mới {newResultCount} kết quả, cập nhật {updatedResultCount} kết quả, thêm {newIndicatorLinkCount} liên kết chỉ tiêu."
            };
        }
        catch (Exception ex)
        {
            return new ImportResultDto
            {
                Success = false,
                TotalRows = preview.ValidationResult.TotalRows,
                Message = $"Lỗi khi import: {ex.Message}"
            };
        }
    }

    private byte[] GenerateTestResultValueErrorFile(MemoryStream originalStream, Dictionary<int, List<string>> rowErrors)
    {
        originalStream.Position = 0;
        using var workbook = new XLWorkbook(originalStream);
        var worksheet = workbook.Worksheet(1);

        // Add error column header
        var headerRow = worksheet.Row(1);
        var errorColumnIndex = 5; // Column E for errors (after 4 data columns)
        headerRow.Cell(errorColumnIndex).Value = "Lỗi";
        headerRow.Cell(errorColumnIndex).Style.Font.Bold = true;
        headerRow.Cell(errorColumnIndex).Style.Fill.BackgroundColor = XLColor.Yellow;

        var lastRowUsed = worksheet.LastRowUsed()?.RowNumber() ?? 1;

        for (int excelRowNumber = 2; excelRowNumber <= lastRowUsed; excelRowNumber++)
        {
            var dataRowNumber = excelRowNumber;
            var hasError = rowErrors.ContainsKey(dataRowNumber);

            // Highlight error cells
            var errorColumnsForRow = new HashSet<string>();
            if (hasError)
            {
                foreach (var errorMsg in rowErrors[dataRowNumber])
                {
                    if (errorMsg.Contains("Tên kết quả"))
                        errorColumnsForRow.Add("ResultName");
                    if (errorMsg.Contains("nền mẫu") || errorMsg.Contains("Nền mẫu"))
                        errorColumnsForRow.Add("SpecimenTypeName");
                    if (errorMsg.Contains("chỉ tiêu") || errorMsg.Contains("Chỉ tiêu"))
                        errorColumnsForRow.Add("IndicatorName");
                }
            }

            var row = worksheet.Row(excelRowNumber);

            // Column 1: Tên kết quả
            if (errorColumnsForRow.Contains("ResultName"))
            {
                ApplyErrorStyle(row.Cell(1));
            }

            // Column 3: Nền mẫu
            if (errorColumnsForRow.Contains("SpecimenTypeName"))
            {
                ApplyErrorStyle(row.Cell(3));
            }

            // Column 4: Chỉ tiêu
            if (errorColumnsForRow.Contains("IndicatorName"))
            {
                ApplyErrorStyle(row.Cell(4));
            }

            // Column 5: Lỗi
            if (hasError)
            {
                var errorCell = row.Cell(errorColumnIndex);
                errorCell.Value = string.Join("; ", rowErrors[dataRowNumber]);
                errorCell.Style.Font.FontColor = XLColor.Red;
            }
        }

        // Auto-fit columns
        worksheet.Columns().AdjustToContents();

        using var outputStream = new MemoryStream();
        workbook.SaveAs(outputStream);
        return outputStream.ToArray();
    }

    #endregion

}
