using Microsoft.EntityFrameworkCore;
using Volo.Abp.AuditLogging.EntityFrameworkCore;
using Volo.Abp.BackgroundJobs.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Modeling;
using Volo.Abp.FeatureManagement.EntityFrameworkCore;
using Volo.Abp.Identity;
using Volo.Abp.Identity.EntityFrameworkCore;
using Volo.Abp.OpenIddict.EntityFrameworkCore;
using Volo.Abp.PermissionManagement.EntityFrameworkCore;
using Volo.Abp.SettingManagement.EntityFrameworkCore;
using Volo.Abp.TenantManagement;
using Volo.Abp.TenantManagement.EntityFrameworkCore;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.TestRequests;
using LabSpecimenManagement.MasterData;
using LabSpecimenManagement.MasterData.Indicators;
using LabSpecimenManagement.NCRs;
using LabSpecimenManagement.Reports;
using LabSpecimenManagement.Tasks;
using LabSpecimenManagement.Subcontractors;
using LabSpecimenManagement.LaboratoryTasks;
using LabSpecimenManagement.Notifications;
using LabSpecimenManagement.QualityManagement;
using LabSpecimenManagement.Quotations;
using LabSpecimenManagement.Receipts;
using LabSpecimenManagement.PublishedReports;
using LabSpecimenManagement.ReportVersions;
using LabSpecimenManagement.TemporaryAccess;
using LabSpecimenManagement.SupplementaryTasks;
using LabSpecimenManagement.SamplingTickets;
using LabSpecimenManagement.TechnicianCompetencies;

namespace LabSpecimenManagement.EntityFrameworkCore;

[ReplaceDbContext(typeof(IIdentityDbContext))]
[ReplaceDbContext(typeof(ITenantManagementDbContext))]
[ConnectionStringName("Default")]
public partial class LabSpecimenManagementDbContext :
    AbpDbContext<LabSpecimenManagementDbContext>,
    IIdentityDbContext,
    ITenantManagementDbContext
{
    /* Add DbSet properties for your Aggregate Roots / Entities here. */

    // Lab Specimen Management Entities
    public DbSet<TestRequest> TestRequests { get; set; }
    public DbSet<TestRequestAttachment> TestRequestAttachments { get; set; }
    public DbSet<TestRequestOtherService> TestRequestOtherServices { get; set; }
    public DbSet<TestRequestComparisonStandard> TestRequestComparisonStandards { get; set; }
    public DbSet<TestRequestSample> TestRequestSamples { get; set; }
    public DbSet<TestRequestSampleAttachment> TestRequestSampleAttachments { get; set; }
    public DbSet<TestRequestSampleIndicator> TestRequestSampleIndicators { get; set; }
    public DbSet<SampleIndicatorNote> SampleIndicatorNotes { get; set; }
    public DbSet<Specimen> Specimens { get; set; }
    public DbSet<SpecimenHistory> SpecimenHistories { get; set; }
    public DbSet<Test> Tests { get; set; }
    public DbSet<TestResult> TestResults { get; set; }
    public DbSet<Report> Reports { get; set; }
    public DbSet<ReportTestResult> ReportTestResults { get; set; }

    // Master Data Entities
    public DbSet<Department> Departments { get; set; }
    public DbSet<SpecimenType> SpecimenTypes { get; set; }
    public DbSet<TestMethod> TestMethods { get; set; }
    public DbSet<TestMethodIndicator> TestMethodIndicators { get; set; }
    public DbSet<ServicePriceVersion> ServicePriceVersions { get; set; }
    public DbSet<ServiceGroup> ServiceGroups { get; set; }
    public DbSet<ServiceGroupLink> ServiceGroupLinks { get; set; }
    public DbSet<StorageLocation> StorageLocations { get; set; }
    public DbSet<Customer> Customers { get; set; }
    public DbSet<IndicatorGroup> IndicatorGroups { get; set; }
    public DbSet<Indicator> Indicators { get; set; }
    public DbSet<SampleTypeCategory> SampleTypeCategories { get; set; }
    public DbSet<SampleCondition> SampleConditions { get; set; }
    public DbSet<Organization> Organizations { get; set; }
    public DbSet<Laboratory> Laboratories { get; set; }
    public DbSet<Standard> Standards { get; set; }
    public DbSet<StandardIndicator> StandardIndicators { get; set; }
    public DbSet<SpecimenTypeIndicator> SpecimenTypeIndicators { get; set; }

    // Junction Tables
    public DbSet<TestRequestIndicator> TestRequestIndicators { get; set; }

    // NCR Entities
    public DbSet<NCR> NCRs { get; set; }
    public DbSet<NCRStatusHistory> NCRStatusHistories { get; set; }

    // Task Entities
    public DbSet<TaskAssignment> TaskAssignments { get; set; }

    // Subcontractor Entities
    public DbSet<Subcontractor> Subcontractors { get; set; }
    public DbSet<SubcontractorCertification> SubcontractorCertifications { get; set; }

    // Laboratory Task Entities
    public DbSet<LaboratoryTask> LaboratoryTasks { get; set; }
    public DbSet<LaboratoryTaskIndicator> LaboratoryTaskIndicators { get; set; }
    public DbSet<LaboratoryTaskSupporter> LaboratoryTaskSupporters { get; set; }
    public DbSet<LaboratoryDepartmentSupporter> LaboratoryDepartmentSupporters { get; set; }
    public DbSet<LaboratoryTaskSampleReceived> LaboratoryTaskSampleReceiveds { get; set; }
    public DbSet<IndicatorRejectionHistory> IndicatorRejectionHistories { get; set; }
    public DbSet<RejectionHistoryImage> RejectionHistoryImages { get; set; }
    public DbSet<MethodChangeHistory> MethodChangeHistories { get; set; }
    public DbSet<TechnicianAssignmentHistory> TechnicianAssignmentHistories { get; set; }
    public DbSet<LaboratoryTaskIndicatorTrial> LaboratoryTaskIndicatorTrials { get; set; }
    public DbSet<LaboratoryTaskIndicatorTrialAssignee> LaboratoryTaskIndicatorTrialAssignees { get; set; }
    public DbSet<LaboratoryTaskIndicatorTrialEvent> LaboratoryTaskIndicatorTrialEvents { get; set; }
    public DbSet<SampleTestingImage> SampleTestingImages { get; set; }
    public DbSet<LaboratoryTaskDocument> LaboratoryTaskDocuments { get; set; }
    public DbSet<LaboratoryTaskFileLog> LaboratoryTaskFileLogs { get; set; }
    public DbSet<IndicatorImage> IndicatorImages { get; set; }

    // Change History and Notifications
    public DbSet<TestRequestChangeHistory> TestRequestChangeHistories { get; set; }
    public DbSet<CostChangeHistory> CostChangeHistories { get; set; }
    public DbSet<IndicatorNameChangeHistory> IndicatorNameChangeHistories { get; set; }
    public DbSet<TestRequestDeliveryHistory> TestRequestDeliveryHistories { get; set; }
    public DbSet<Notification> Notifications { get; set; }

    // Quality Management Entities
    public DbSet<QualityManagementTask> QualityManagementTasks { get; set; }
    public DbSet<QualityManagementIndicator> QualityManagementIndicators { get; set; }
    public DbSet<QualityIndicatorStatusHistory> QualityIndicatorStatusHistories { get; set; }

    // Quotation Entities
    public DbSet<Quotation> Quotations { get; set; }
    public DbSet<QuotationSample> QuotationSamples { get; set; }
    public DbSet<QuotationSampleIndicator> QuotationSampleIndicators { get; set; }

    // Receipt Entities
    public DbSet<Receipt> Receipts { get; set; }
    public DbSet<PaymentHistory> PaymentHistories { get; set; }

    // Published Report Entities
    public DbSet<PublishedReport> PublishedReports { get; set; }

    // Phiên bản báo cáo kết quả
    public DbSet<ReportVersion> ReportVersions { get; set; }
    public DbSet<ReportVersionFile> ReportVersionFiles { get; set; }
    public DbSet<ReportVersionLog> ReportVersionLogs { get; set; }

    // Test Result Values (Master Data)
    public DbSet<TestResultValue> TestResultValues { get; set; }
    public DbSet<TestResultValueIndicator> TestResultValueIndicators { get; set; }

    // Notes (Master Data)
    public DbSet<Note> Notes { get; set; }

    // Đơn vị tính (Master Data)
    public DbSet<MeasureUnit> MeasureUnits { get; set; }

    // Năng lực thử nghiệm (tab ở Chi tiết nhân viên)
    public DbSet<TechnicianCompetency> TechnicianCompetencies { get; set; }
    public DbSet<TechnicianCompetencyHistory> TechnicianCompetencyHistories { get; set; }
    public DbSet<TechnicianCompetencyProfile> TechnicianCompetencyProfiles { get; set; }

    // Temporary Access (Cấp quyền tạm thời)
    public DbSet<TemporaryAccessGrant> TemporaryAccessGrants { get; set; }
    public DbSet<SupplementaryTask> SupplementaryTasks { get; set; }
    public DbSet<SupplementaryTaskLog> SupplementaryTaskLogs { get; set; }

    // Phiếu lấy mẫu hiện trường
    public DbSet<SamplingTicket> SamplingTickets { get; set; }
    public DbSet<SamplingTicketItem> SamplingTicketItems { get; set; }
    public DbSet<SamplingTicketItemImage> SamplingTicketItemImages { get; set; }
    public DbSet<SamplingTicketLog> SamplingTicketLogs { get; set; }

    // Chi nhánh + phân công nhân viên theo chi nhánh
    public DbSet<Branch> Branches { get; set; }
    public DbSet<UserBranchAssignment> UserBranchAssignments { get; set; }
    public DbSet<UserBranchAssignmentRole> UserBranchAssignmentRoles { get; set; }

    #region Entities from the modules

    /* Notice: We only implemented IIdentityDbContext and ITenantManagementDbContext
     * and replaced them for this DbContext. This allows you to perform JOIN
     * queries for the entities of these modules over the repositories easily. You
     * typically don't need that for other modules. But, if you need, you can
     * implement the DbContext interface of the needed module and use ReplaceDbContext
     * attribute just like IIdentityDbContext and ITenantManagementDbContext.
     *
     * More info: Replacing a DbContext of a module ensures that the related module
     * uses this DbContext on runtime. Otherwise, it will use its own DbContext class.
     */

    //Identity
    public DbSet<IdentityUser> Users { get; set; }
    public DbSet<IdentityRole> Roles { get; set; }
    public DbSet<IdentityClaimType> ClaimTypes { get; set; }
    public DbSet<OrganizationUnit> OrganizationUnits { get; set; }
    public DbSet<IdentitySecurityLog> SecurityLogs { get; set; }
    public DbSet<IdentityLinkUser> LinkUsers { get; set; }
    public DbSet<IdentityUserDelegation> UserDelegations { get; set; }
    public DbSet<IdentitySession> Sessions { get; set; }
    // Tenant Management
    public DbSet<Tenant> Tenants { get; set; }
    public DbSet<TenantConnectionString> TenantConnectionStrings { get; set; }

    #endregion

    public LabSpecimenManagementDbContext(DbContextOptions<LabSpecimenManagementDbContext> options)
        : base(options)
    {

    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Sequence sinh mã dịch vụ (DV0001) / mã tên dịch vụ (NDV0001) — dùng chung mọi chi nhánh
        builder.HasSequence<long>("AppServiceCodeSeq");
        builder.HasSequence<long>("AppServiceGroupCodeSeq");

        /* Include modules to your migration db context */

        builder.ConfigurePermissionManagement();
        builder.ConfigureSettingManagement();
        builder.ConfigureBackgroundJobs();
        builder.ConfigureAuditLogging();
        builder.ConfigureIdentity();
        builder.ConfigureOpenIddict();
        builder.ConfigureFeatureManagement();
        builder.ConfigureTenantManagement();

        /* Configure your own tables/entities inside here */

        // TestRequest configuration
        builder.Entity<TestRequest>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "TestRequests", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            // Contract info
            b.Property(x => x.ContractNumber).HasMaxLength(100);
            b.Property(x => x.CustomerName).IsRequired().HasMaxLength(256);
            b.Property(x => x.Province).HasMaxLength(100);
            b.Property(x => x.District).HasMaxLength(100);
            b.Property(x => x.Ward).HasMaxLength(100);
            b.Property(x => x.Address).HasMaxLength(500);
            b.Property(x => x.TaxCode).HasMaxLength(50);
            b.Property(x => x.ContactPerson).HasMaxLength(256);
            b.Property(x => x.Phone).HasMaxLength(50);
            b.Property(x => x.Email).HasMaxLength(256);
            b.Property(x => x.Fax).HasMaxLength(50);

            // Test method info
            b.Property(x => x.MethodCustomerDetail).HasMaxLength(500);
            b.Property(x => x.ResultCopyCount).HasMaxLength(50);
            b.Property(x => x.ConformityDeclaration).HasMaxLength(500);
            b.Property(x => x.OtherRequirements).HasMaxLength(1000);
            b.Property(x => x.SubContract).HasMaxLength(256);
            b.Property(x => x.TotalCost).HasPrecision(18, 2);
            b.Property(x => x.TotalCostInWords).HasMaxLength(500);
            b.Property(x => x.ReceiptNumber).HasMaxLength(100);

            // Legacy fields
            b.Property(x => x.RequestNumber).IsRequired().HasMaxLength(128);
            b.Property(x => x.Subcontractor).HasMaxLength(256);

            // Đơn vị nhận báo cáo KQ / Thông tin xuất hóa đơn
            b.Property(x => x.ReportRecipientName).HasMaxLength(256);
            b.Property(x => x.ReportRecipientAddress).HasMaxLength(500);
            b.Property(x => x.ReportRecipientContactPerson).HasMaxLength(256);
            b.Property(x => x.ReportRecipientPhone).HasMaxLength(50);
            b.Property(x => x.ReportRecipientEmail).HasMaxLength(256);
            b.Property(x => x.InvoiceCompanyName).HasMaxLength(256);
            b.Property(x => x.InvoiceTaxCode).HasMaxLength(50);
            b.Property(x => x.InvoiceContactPerson).HasMaxLength(256);
            b.Property(x => x.InvoicePhone).HasMaxLength(50);
            b.Property(x => x.InvoiceEmail).HasMaxLength(256);
            b.Property(x => x.OtherServiceCost).HasPrecision(18, 2);

            // Form print tracking
            b.Property(x => x.LastPrintedIndicatorHash).HasMaxLength(64);

            b.HasIndex(x => x.RequestNumber);
            // Số HĐ không trùng trong 1 chi nhánh; chi nhánh khác được dùng lại (mỗi lab có sổ riêng).
            b.HasIndex(x => new { x.BranchId, x.ContractNumber })
                .IsUnique()
                .HasFilter("\"ContractNumber\" IS NOT NULL AND \"IsDeleted\" = false");
            // Index riêng cho filter chi nhánh: index trên chỉ là partial nên không thay được.
            b.HasIndex(x => x.BranchId);
            b.HasIndex(x => x.RequestDate);
            b.HasIndex(x => x.Status);
        });

        // TestRequestSample configuration
        builder.Entity<TestRequestSample>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "TestRequestSamples", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.SampleCode).IsRequired().HasMaxLength(50);
            b.Property(x => x.SampleName).IsRequired().HasMaxLength(256);
            b.Property(x => x.SamplingAddress).HasMaxLength(500);
            b.Property(x => x.SampleQuantity).HasMaxLength(100);
            b.Property(x => x.Notes).HasMaxLength(1000);
            b.Property(x => x.StorageLocation).HasMaxLength(256);
            b.Property(x => x.TotalIndicatorCost).HasPrecision(18, 2);
            b.Property(x => x.OrchardCode).HasMaxLength(TestRequestSampleConsts.ExtraCodeMaxLength);
            b.Property(x => x.PackingHouseCode).HasMaxLength(TestRequestSampleConsts.ExtraCodeMaxLength);
            b.Property(x => x.TruckPlateNumber).HasMaxLength(TestRequestSampleConsts.ExtraCodeMaxLength);
            b.Property(x => x.TrailerNumber).HasMaxLength(TestRequestSampleConsts.ExtraCodeMaxLength);
            b.Property(x => x.ContainerNumber).HasMaxLength(TestRequestSampleConsts.ExtraCodeMaxLength);

            b.HasIndex(x => x.SampleCode);
            b.HasIndex(x => x.TestRequestId);

            b.HasOne(x => x.TestRequest)
                .WithMany(x => x.Samples)
                .HasForeignKey(x => x.TestRequestId)
                .IsRequired();
        });

        // TestRequestSampleIndicator configuration
        builder.Entity<TestRequestSampleIndicator>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "TestRequestSampleIndicators", LabSpecimenManagementConsts.DbSchema);

            b.Property(x => x.UnitPrice).HasPrecision(18, 2);
            b.Property(x => x.OriginalUnitPrice).HasPrecision(18, 2);
            b.Property(x => x.Notes).HasMaxLength(500);

            b.HasIndex(x => x.TestRequestSampleId);
            b.HasIndex(x => x.IndicatorId);

            b.HasOne(x => x.TestRequestSample)
                .WithMany(x => x.Indicators)
                .HasForeignKey(x => x.TestRequestSampleId)
                .IsRequired();

            b.HasOne(x => x.Indicator)
                .WithMany()
                .HasForeignKey(x => x.IndicatorId)
                .IsRequired();

            b.HasIndex(x => x.LaboratoryId);
            b.HasOne(x => x.Laboratory)
                .WithMany()
                .HasForeignKey(x => x.LaboratoryId)
                .IsRequired(false);

            b.HasIndex(x => x.TestMethodId);
            b.HasOne(x => x.TestMethod)
                .WithMany()
                .HasForeignKey(x => x.TestMethodId)
                .IsRequired(false);

            b.Property(x => x.IsSubcontract).HasDefaultValue(false);
        });

        // TestRequestSampleAttachment configuration
        builder.Entity<TestRequestSampleAttachment>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "TestRequestSampleAttachments", LabSpecimenManagementConsts.DbSchema);

            b.Property(x => x.FileId).IsRequired().HasMaxLength(100);
            b.Property(x => x.FileName).IsRequired().HasMaxLength(255);
            b.Property(x => x.FilePath).IsRequired().HasMaxLength(500);

            b.HasIndex(x => x.TestRequestSampleId);
            b.HasIndex(x => x.FileId).IsUnique();

            b.HasOne(x => x.Sample)
                .WithMany(x => x.Attachments)
                .HasForeignKey(x => x.TestRequestSampleId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });

        // TestRequestAttachment configuration
        builder.Entity<TestRequestAttachment>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "TestRequestAttachments", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.FileName).IsRequired().HasMaxLength(256);
            b.Property(x => x.FilePath).IsRequired().HasMaxLength(512);
            b.Property(x => x.FileType).HasMaxLength(50);

            b.HasOne(x => x.TestRequest)
                .WithMany(x => x.Attachments)
                .HasForeignKey(x => x.TestRequestId)
                .IsRequired();
        });

        // Specimen configuration
        builder.Entity<Specimen>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "Specimens", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Code).IsRequired().HasMaxLength(128);
            b.Property(x => x.Name).IsRequired().HasMaxLength(256);
            b.Property(x => x.Type).HasMaxLength(128);
            b.Property(x => x.StorageLocation).HasMaxLength(256);
            b.Property(x => x.Unit).HasMaxLength(50);

            b.HasIndex(x => x.Code);
            b.HasIndex(x => x.Status);

            b.HasOne(x => x.TestRequest)
                .WithMany(x => x.Specimens)
                .HasForeignKey(x => x.TestRequestId)
                .IsRequired();
        });

        // SpecimenHistory configuration
        builder.Entity<SpecimenHistory>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "SpecimenHistories", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Action).IsRequired().HasMaxLength(256);
            b.Property(x => x.Location).HasMaxLength(256);

            // FK đổi sang TestRequestSample (bug #22 — không dùng bảng Specimen cũ).
            // Migration: DROP FK_AppSpecimenHistories_AppSpecimens_SpecimenId,
            //   DELETE orphan rows (SpecimenId không có trong AppTestRequestSamples),
            //   ADD FK_AppSpecimenHistories_AppTestRequestSamples_SpecimenId.
            b.HasOne<TestRequestSample>()
                .WithMany()
                .HasForeignKey(x => x.SpecimenId)
                .IsRequired();
        });

        // Test configuration
        builder.Entity<Test>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "Tests", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Code).IsRequired().HasMaxLength(128);
            b.Property(x => x.Name).IsRequired().HasMaxLength(256);
            b.Property(x => x.Method).HasMaxLength(256);
            b.Property(x => x.Standard).HasMaxLength(256);

            b.HasIndex(x => x.Code);
            b.HasIndex(x => x.Status);
            b.HasIndex(x => x.AssigneeId);

            b.HasOne(x => x.Specimen)
                .WithMany(x => x.Tests)
                .HasForeignKey(x => x.SpecimenId)
                .IsRequired();
        });

        // TestResult configuration
        builder.Entity<TestResult>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "TestResults", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Parameter).IsRequired().HasMaxLength(256);
            b.Property(x => x.Value).IsRequired().HasMaxLength(512);
            b.Property(x => x.Unit).HasMaxLength(50);

            b.HasIndex(x => x.ApprovalStatus);

            b.HasOne(x => x.Test)
                .WithMany(x => x.Results)
                .HasForeignKey(x => x.TestId)
                .IsRequired();
        });

        // ============ MASTER DATA CONFIGURATIONS ============

        // Department configuration
        builder.Entity<Department>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "Departments", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Code).IsRequired().HasMaxLength(50);
            b.Property(x => x.Name).IsRequired().HasMaxLength(256);

            // Filtered unique index - only enforce uniqueness for non-deleted records
            b.HasIndex(x => new { x.BranchId, x.Code }).IsUnique().AreNullsDistinct(false).HasFilter("\"IsDeleted\" = false");
        });

        // SampleTypeCategory configuration
        builder.Entity<SampleTypeCategory>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "SampleTypeCategories", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Name).IsRequired().HasMaxLength(256);
            b.Property(x => x.Description).HasMaxLength(500);

            b.HasIndex(x => x.IsActive);
        });

        // SampleCondition configuration
        builder.Entity<SampleCondition>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "SampleConditions", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Name).IsRequired().HasMaxLength(256);
            b.Property(x => x.Description).HasMaxLength(500);

            b.HasIndex(x => x.Name);
            b.HasIndex(x => x.IsActive);
        });

        // SpecimenType configuration
        builder.Entity<SpecimenType>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "SpecimenTypes", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Code).IsRequired().HasMaxLength(50);
            b.Property(x => x.Name).IsRequired().HasMaxLength(256);
            b.Property(x => x.DefaultStorageCondition).HasMaxLength(256);

            // Filtered unique index - only enforce uniqueness for non-deleted records
            b.HasIndex(x => new { x.BranchId, x.Code }).IsUnique().AreNullsDistinct(false).HasFilter("\"IsDeleted\" = false");
            b.HasIndex(x => x.SampleTypeCategoryId);

            // FK to SampleTypeCategory
            b.HasOne<SampleTypeCategory>()
                .WithMany()
                .HasForeignKey(x => x.SampleTypeCategoryId)
                .IsRequired(false);
        });

        // SpecimenTypeIndicator configuration (Junction Table for Many-to-Many)
        builder.Entity<SpecimenTypeIndicator>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "SpecimenTypeIndicators", LabSpecimenManagementConsts.DbSchema);

            b.HasIndex(x => x.SpecimenTypeId);
            b.HasIndex(x => x.IndicatorId);
            b.HasIndex(x => new { x.SpecimenTypeId, x.IndicatorId }).IsUnique();
        });

        // TestMethod configuration
        builder.Entity<TestMethod>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "TestMethods", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Code).IsRequired().HasMaxLength(50);
            b.Property(x => x.Name).IsRequired().HasMaxLength(256);
            b.Property(x => x.Unit).HasMaxLength(100);

            // Filtered unique index - only enforce uniqueness for non-deleted records
            b.HasIndex(x => new { x.BranchId, x.Code }).IsUnique().AreNullsDistinct(false).HasFilter("\"IsDeleted\" = false");
            b.HasIndex(x => x.IsActive);
        });

        // TestMethodIndicator configuration (Junction Table for Many-to-Many)
        builder.Entity<TestMethodIndicator>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "TestMethodIndicators", LabSpecimenManagementConsts.DbSchema);

            b.Property(x => x.UnitPrice).HasPrecision(18, 2);
            b.Property(x => x.Unit).HasMaxLength(100).IsRequired(false);
            b.Property(x => x.FormattedUnit).HasMaxLength(500).IsRequired(false);
            b.Property(x => x.IsActive).HasDefaultValue(true);
            b.Property(x => x.IsSubcontract).HasDefaultValue(false);
            b.Property(x => x.ServiceCode).HasMaxLength(20)
                .HasDefaultValueSql("'DV' || app_pad_code(nextval('\"AppServiceCodeSeq\"'))");

            b.HasIndex(x => x.TestMethodId);
            b.HasIndex(x => x.ServiceCode).IsUnique();
            b.HasIndex(x => x.IndicatorId);
            b.HasIndex(x => x.SpecimenTypeId);
            b.HasIndex(x => x.SubcontractorId);
            b.HasIndex(x => x.ServiceGroupId);
            b.HasOne<ServiceGroup>().WithMany().HasForeignKey(x => x.ServiceGroupId).OnDelete(DeleteBehavior.SetNull);
            // Unique constraint: TestMethodId + IndicatorId + SpecimenTypeId (chỉ dòng chưa xóa mềm)
            // Allows same indicator multiple times with different specimen types
            b.HasIndex(x => new { x.TestMethodId, x.IndicatorId, x.SpecimenTypeId })
                .IsUnique()
                .HasFilter("\"IsDeleted\" = false");
        });

        // Version giá dịch vụ (bảng giá theo ngày hiệu lực)
        builder.Entity<ServicePriceVersion>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "ServicePriceVersions", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.UnitPrice).HasPrecision(18, 2);
            b.Property(x => x.EffectiveDate).HasColumnType("date");
            b.Property(x => x.Note).HasMaxLength(500);
            b.HasIndex(x => x.TestMethodIndicatorId);
            b.HasIndex(x => new { x.TestMethodIndicatorId, x.EffectiveDate })
                .IsUnique()
                .HasFilter("\"IsDeleted\" = false");
            b.HasOne<TestMethodIndicator>().WithMany().HasForeignKey(x => x.TestMethodIndicatorId).OnDelete(DeleteBehavior.Cascade);
        });

        // Tên dịch vụ (cấp 1, gom nhiều dòng phương pháp × chỉ tiêu × nền mẫu)
        builder.Entity<ServiceGroup>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "ServiceGroups", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Code).HasMaxLength(20).IsRequired()
                .HasDefaultValueSql("'NDV' || app_pad_code(nextval('\"AppServiceGroupCodeSeq\"'))");
            b.Property(x => x.Name).HasMaxLength(256).IsRequired();
            b.Property(x => x.IsActive).HasDefaultValue(true);
            b.HasIndex(x => x.Code).IsUnique();
            b.HasIndex(x => new { x.BranchId, x.Name }).IsUnique().AreNullsDistinct(false).HasFilter("\"IsDeleted\" = false");
        });

        // Tên dịch vụ phụ của 1 bộ PP + Nền + CT (tên chính = TestMethodIndicator.ServiceGroupId)
        builder.Entity<ServiceGroupLink>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "ServiceGroupLinks", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();
            b.HasIndex(x => new { x.TestMethodIndicatorId, x.ServiceGroupId }).IsUnique();
            b.HasIndex(x => x.ServiceGroupId);
            b.HasOne<TestMethodIndicator>().WithMany().HasForeignKey(x => x.TestMethodIndicatorId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne<ServiceGroup>().WithMany().HasForeignKey(x => x.ServiceGroupId).OnDelete(DeleteBehavior.Cascade);
        });

        // StorageLocation configuration
        builder.Entity<StorageLocation>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "StorageLocations", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Code).IsRequired().HasMaxLength(50);
            b.Property(x => x.Name).IsRequired().HasMaxLength(256);
            b.Property(x => x.Temperature).HasMaxLength(50);
            b.Property(x => x.Humidity).HasMaxLength(50);

            // Filtered unique index - only enforce uniqueness for non-deleted records
            b.HasIndex(x => new { x.BranchId, x.Code }).IsUnique().AreNullsDistinct(false).HasFilter("\"IsDeleted\" = false");
        });

        // Customer configuration
        builder.Entity<Customer>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "Customers", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Code).IsRequired().HasMaxLength(50);
            b.Property(x => x.Name).IsRequired().HasMaxLength(256);
            b.Property(x => x.Email).HasMaxLength(256);
            b.Property(x => x.Phone).HasMaxLength(50);
            b.Property(x => x.Address).HasMaxLength(512);
            b.Property(x => x.TaxCode).HasMaxLength(50);
            b.Property(x => x.ContactPerson).HasMaxLength(256);

            // Filtered unique index - only enforce uniqueness for non-deleted records
            b.HasIndex(x => new { x.BranchId, x.Code }).IsUnique().AreNullsDistinct(false).HasFilter("\"IsDeleted\" = false");
        });

        // TestResultValue configuration
        builder.Entity<TestResultValue>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "TestResultValues", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Code).IsRequired().HasMaxLength(50);
            b.Property(x => x.Name).IsRequired().HasMaxLength(200);
            b.Property(x => x.Description).HasMaxLength(500);

            // Filtered unique index - only enforce uniqueness for non-deleted records
            b.HasIndex(x => new { x.BranchId, x.Code }).IsUnique().AreNullsDistinct(false).HasFilter("\"IsDeleted\" = false");
        });

        // TestResultValueIndicator configuration (Junction Table for Many-to-Many)
        builder.Entity<TestResultValueIndicator>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "TestResultValueIndicators", LabSpecimenManagementConsts.DbSchema);

            b.HasIndex(x => x.TestResultValueId);
            b.HasIndex(x => x.IndicatorId);
            b.HasIndex(x => x.SpecimenTypeId);
            // Composite unique key: (TestResultValueId, IndicatorId, SpecimenTypeId)
            b.HasIndex(x => new { x.TestResultValueId, x.IndicatorId, x.SpecimenTypeId }).IsUnique();
        });

        // Note configuration
        builder.Entity<Note>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "Notes", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Code).IsRequired().HasMaxLength(50);
            b.Property(x => x.Content).IsRequired();

            // Filtered unique index - only enforce uniqueness for non-deleted records
            b.HasIndex(x => new { x.BranchId, x.Code }).IsUnique().AreNullsDistinct(false).HasFilter("\"IsDeleted\" = false");
            b.HasIndex(x => x.IsActive);
        });

        // Đơn vị tính (ĐVT) - mã + tên không trùng trong 1 chi nhánh (bỏ qua bản ghi đã xoá)
        builder.Entity<MeasureUnit>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "MeasureUnits", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Code).IsRequired().HasMaxLength(50);
            b.Property(x => x.Name).IsRequired().HasMaxLength(MeasureUnitText.MaxNameLength);
            b.Property(x => x.FormattedName).IsRequired().HasMaxLength(MeasureUnitText.MaxFormattedNameLength);
            b.Property(x => x.NormalizedName).IsRequired().HasMaxLength(MeasureUnitText.MaxNameLength);

            b.HasIndex(x => new { x.BranchId, x.Code }).IsUnique().AreNullsDistinct(false).HasFilter("\"IsDeleted\" = false");
            b.HasIndex(x => new { x.BranchId, x.NormalizedName }).IsUnique().AreNullsDistinct(false).HasFilter("\"IsDeleted\" = false");
            b.HasIndex(x => x.IsActive);
        });

        // Năng lực thử nghiệm: 1 bộ Nền mẫu – Chỉ tiêu – PP chỉ có 1 ủy quyền đang hiệu lực / thử nghiệm viên / chi nhánh
        builder.Entity<TechnicianCompetency>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "TechnicianCompetencies", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.EvidenceFileId).HasMaxLength(TechnicianCompetencyConsts.MaxFileIdLength);
            b.Property(x => x.EvidenceFileName).HasMaxLength(TechnicianCompetencyConsts.MaxFileNameLength);
            b.Property(x => x.RevokeReason).HasMaxLength(TechnicianCompetencyConsts.MaxReasonLength);

            b.HasIndex(x => new { x.BranchId, x.UserId });
            b.HasIndex(x => x.EvidenceFileId);
            b.HasIndex(x => new { x.BranchId, x.UserId, x.SpecimenTypeId, x.IndicatorId, x.TestMethodId })
                .IsUnique()
                .AreNullsDistinct(false)
                .HasFilter("\"IsDeleted\" = false AND \"IsRevoked\" = false");
        });

        builder.Entity<TechnicianCompetencyHistory>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "TechnicianCompetencyHistories", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.ItemName).IsRequired().HasMaxLength(TechnicianCompetencyConsts.MaxItemNameLength);
            b.Property(x => x.Detail).IsRequired().HasMaxLength(TechnicianCompetencyConsts.MaxDetailLength);
            b.Property(x => x.Reason).HasMaxLength(TechnicianCompetencyConsts.MaxReasonLength);
            b.Property(x => x.EvidenceFileId).HasMaxLength(TechnicianCompetencyConsts.MaxFileIdLength);
            b.Property(x => x.EvidenceFileName).HasMaxLength(TechnicianCompetencyConsts.MaxFileNameLength);

            b.HasIndex(x => new { x.BranchId, x.UserId, x.CreationTime });
            b.HasIndex(x => x.EvidenceFileId);
        });

        // Hồ sơ năng lực chung: 1 hồ sơ / nhân viên / chi nhánh
        builder.Entity<TechnicianCompetencyProfile>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "TechnicianCompetencyProfiles", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            // Qualification / Experience / Training lưu HTML (rich text), không giới hạn độ dài → cột text

            b.HasIndex(x => new { x.BranchId, x.UserId }).IsUnique().AreNullsDistinct(false);
        });

        // IndicatorGroup configuration
        builder.Entity<IndicatorGroup>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "IndicatorGroups", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Name).IsRequired().HasMaxLength(256);

            // Filtered unique index - only enforce uniqueness for non-deleted records
            b.HasIndex(x => new { x.BranchId, x.Name }).IsUnique().AreNullsDistinct(false).HasFilter("\"IsDeleted\" = false");
        });

        // Indicator configuration
        builder.Entity<Indicator>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "Indicators", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Code).IsRequired().HasMaxLength(50);
            b.Property(x => x.Name).IsRequired().HasMaxLength(256);
            b.Property(x => x.FormattedName).HasMaxLength(1000);
            b.Property(x => x.EnglishName).HasMaxLength(256);

            // Filtered unique index - only enforce uniqueness for non-deleted records
            b.HasIndex(x => new { x.BranchId, x.Code }).IsUnique().AreNullsDistinct(false).HasFilter("\"IsDeleted\" = false");
            b.HasIndex(x => x.IndicatorGroupId);
            b.HasIndex(x => x.LaboratoryId);
            b.HasIndex(x => x.IsActive);
            b.HasIndex(x => x.ParentIndicatorId);
        });

        // Organization configuration
        builder.Entity<Organization>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "Organizations", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Name).IsRequired().HasMaxLength(256);

            b.HasIndex(x => x.Name);
            b.HasIndex(x => x.IsActive);
        });

        // Laboratory (Phòng) configuration
        builder.Entity<Laboratory>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "Laboratories", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Code).IsRequired().HasMaxLength(20);
            b.Property(x => x.DepartmentId).IsRequired();

            // Filtered unique index - only enforce uniqueness for non-deleted records
            b.HasIndex(x => new { x.BranchId, x.Code }).IsUnique().AreNullsDistinct(false).HasFilter("\"IsDeleted\" = false");
            b.HasIndex(x => x.DepartmentId);
            b.HasIndex(x => x.IsActive);
        });

        // Standard (Tiêu chuẩn) configuration
        builder.Entity<Standard>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "Standards", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Code).IsRequired().HasMaxLength(50);
            b.Property(x => x.Name).IsRequired().HasMaxLength(256);
            b.Property(x => x.LimitDescription).HasMaxLength(500);

            // Filtered unique index - only enforce uniqueness for non-deleted records
            b.HasIndex(x => new { x.BranchId, x.Code }).IsUnique().AreNullsDistinct(false).HasFilter("\"IsDeleted\" = false");
            b.HasIndex(x => x.IsActive);
        });

        // StandardIndicator configuration (Junction Table for Many-to-Many)
        builder.Entity<StandardIndicator>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "StandardIndicators", LabSpecimenManagementConsts.DbSchema);

            b.Property(x => x.Unit).IsRequired().HasMaxLength(100);
            b.Property(x => x.ComparisonOperator).HasMaxLength(10);
            b.Property(x => x.AllowedLimit).HasMaxLength(256);
            b.Property(x => x.LowerOperator).HasMaxLength(10);
            b.Property(x => x.LowerLimit).HasMaxLength(256);
            b.Property(x => x.UpperOperator).HasMaxLength(10);
            b.Property(x => x.UpperLimit).HasMaxLength(256);

            b.HasIndex(x => x.StandardId);
            b.HasIndex(x => x.IndicatorId);
            b.HasIndex(x => x.TestMethodId);
            b.HasIndex(x => x.SpecimenTypeId);
            b.HasIndex(x => new { x.StandardId, x.IndicatorId, x.TestMethodId, x.SpecimenTypeId }).IsUnique();
        });

        // TestRequestIndicator configuration (Junction Table)
        builder.Entity<TestRequestIndicator>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "TestRequestIndicators", LabSpecimenManagementConsts.DbSchema);

            b.HasIndex(x => x.TestRequestId);
            b.HasIndex(x => x.IndicatorId);
            b.HasIndex(x => new { x.TestRequestId, x.IndicatorId }).IsUnique();
        });

        // ============ NCR CONFIGURATION ============

        builder.Entity<NCR>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "NCRs", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.NCRNumber).IsRequired().HasMaxLength(50);
            b.Property(x => x.Title).IsRequired().HasMaxLength(256);
            b.Property(x => x.Description).HasMaxLength(2000);
            b.Property(x => x.RootCause).HasMaxLength(2000);
            b.Property(x => x.CorrectiveAction).HasMaxLength(2000);
            b.Property(x => x.PreventiveAction).HasMaxLength(2000);
            b.Property(x => x.Notes).HasMaxLength(2000);
            b.Property(x => x.Department).HasMaxLength(256);
            b.Property(x => x.RelatedEntityType).HasMaxLength(100);
            b.Property(x => x.RelatedEntityCode).HasMaxLength(100);

            // Filtered unique index - only enforce uniqueness for non-deleted records
            b.HasIndex(x => new { x.BranchId, x.NCRNumber }).IsUnique().AreNullsDistinct(false).HasFilter("\"IsDeleted\" = false");
            b.HasIndex(x => x.Status);
            b.HasIndex(x => x.Severity);
            b.HasIndex(x => x.RelatedEntityId);
            b.HasIndex(x => x.AssignedToId);
        });

        // ============ NCR STATUS HISTORY CONFIGURATION (bug #67) ============

        builder.Entity<NCRStatusHistory>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "NCRStatusHistories", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Reason).HasMaxLength(2000);
            b.Property(x => x.Action).HasMaxLength(256);

            b.HasOne<NCR>().WithMany().HasForeignKey(x => x.NCRId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => x.NCRId);
        });

        // ============ REPORT CONFIGURATION ============

        builder.Entity<Report>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "Reports", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.ReportNumber).IsRequired().HasMaxLength(50);
            b.Property(x => x.Title).IsRequired().HasMaxLength(256);
            b.Property(x => x.CustomerName).IsRequired().HasMaxLength(256);
            b.Property(x => x.PdfPath).HasMaxLength(512);
            b.Property(x => x.QRCode).HasMaxLength(512);
            b.Property(x => x.Notes).HasMaxLength(2000);

            // Filtered unique index - only enforce uniqueness for non-deleted records
            b.HasIndex(x => new { x.BranchId, x.ReportNumber }).IsUnique().AreNullsDistinct(false).HasFilter("\"IsDeleted\" = false");
            b.HasIndex(x => x.TestRequestId);
            b.HasIndex(x => x.Status);
        });

        // ============ REPORT TEST RESULT CONFIGURATION (Junction Table) ============

        builder.Entity<ReportTestResult>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "ReportTestResults", LabSpecimenManagementConsts.DbSchema);
            
            // Configure composite primary key
            b.HasKey(x => new { x.ReportId, x.TestResultId });

            // Configure relationships
            b.HasOne(x => x.Report)
                .WithMany()
                .HasForeignKey(x => x.ReportId)
                .IsRequired();

            b.HasOne(x => x.TestResult)
                .WithMany()
                .HasForeignKey(x => x.TestResultId)
                .IsRequired();

            b.HasIndex(x => x.ReportId);
            b.HasIndex(x => x.TestResultId);
        });

        // ============ TASK ASSIGNMENT CONFIGURATION ============

        builder.Entity<TaskAssignment>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "TaskAssignments", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.TaskNumber).IsRequired().HasMaxLength(50);
            b.Property(x => x.Title).IsRequired().HasMaxLength(256);
            b.Property(x => x.Description).HasMaxLength(2000);
            b.Property(x => x.Department).IsRequired().HasMaxLength(256);
            b.Property(x => x.Notes).HasMaxLength(2000);

            // Filtered unique index - only enforce uniqueness for non-deleted records
            b.HasIndex(x => new { x.BranchId, x.TaskNumber }).IsUnique().AreNullsDistinct(false).HasFilter("\"IsDeleted\" = false");
            b.HasIndex(x => x.AssignedToId);
            b.HasIndex(x => x.AssignedById);
            b.HasIndex(x => x.Status);
            b.HasIndex(x => x.DueDate);
        });

        // ============ SUBCONTRACTOR CONFIGURATIONS ============

        builder.Entity<Subcontractor>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "Subcontractors", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Code).IsRequired().HasMaxLength(50);
            b.Property(x => x.Name).IsRequired().HasMaxLength(256);
            b.Property(x => x.Address).HasMaxLength(512);
            b.Property(x => x.Phone).HasMaxLength(50);
            b.Property(x => x.Email).HasMaxLength(256);
            b.Property(x => x.ContactPerson).HasMaxLength(256);
            b.Property(x => x.TaxCode).HasMaxLength(50);
            b.Property(x => x.Capabilities).HasMaxLength(2000);
            b.Property(x => x.Notes).HasMaxLength(2000);

            // Filtered unique index - only enforce uniqueness for non-deleted records
            b.HasIndex(x => new { x.BranchId, x.Code }).IsUnique().AreNullsDistinct(false).HasFilter("\"IsDeleted\" = false");
            b.HasIndex(x => x.IsActive);
        });

        builder.Entity<SubcontractorCertification>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "SubcontractorCertifications", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Name).IsRequired().HasMaxLength(256);
            b.Property(x => x.CertificateNumber).HasMaxLength(100);
            b.Property(x => x.IssuedBy).IsRequired().HasMaxLength(256);
            b.Property(x => x.FilePath).HasMaxLength(512);

            b.HasIndex(x => x.SubcontractorId);
            b.HasIndex(x => x.ExpiryDate);

            b.HasOne<Subcontractor>()
                .WithMany(x => x.Certifications)
                .HasForeignKey(x => x.SubcontractorId)
                .IsRequired();
        });

        // ============ LABORATORY TASK CONFIGURATION ============

        builder.Entity<LaboratoryTask>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "LaboratoryTasks", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.ContractNumber).HasMaxLength(100);
            b.Property(x => x.Notes).HasMaxLength(2000);

            b.HasIndex(x => x.TestRequestId);
            b.HasIndex(x => x.LaboratoryId);
            b.HasIndex(x => x.Status);
            b.HasIndex(x => x.TransferDate);
            b.HasIndex(x => x.RequestCompletionDate);

            b.HasOne(x => x.TestRequest)
                .WithMany()
                .HasForeignKey(x => x.TestRequestId)
                .IsRequired();

            b.HasOne(x => x.Laboratory)
                .WithMany()
                .HasForeignKey(x => x.LaboratoryId)
                .IsRequired();
        });

        builder.Entity<LaboratoryTaskIndicator>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "LaboratoryTaskIndicators", LabSpecimenManagementConsts.DbSchema);

            // String properties
            b.Property(x => x.Result).HasMaxLength(500);
            b.Property(x => x.SubContractMethodName).HasMaxLength(500);
            b.Property(x => x.SubContractNumber).HasMaxLength(200);
            b.Property(x => x.SubContractCost).HasPrecision(18, 2);
            // Unit: no length limit (text type) - copied from TestMethod which may have long values
            b.Property(x => x.RejectionReason).HasMaxLength(1000);

            // Indexes
            b.HasIndex(x => x.LaboratoryTaskId);
            b.HasIndex(x => x.TestRequestSampleIndicatorId);
            b.HasIndex(x => x.MethodId);
            b.HasIndex(x => x.TechnicianId);
            b.HasIndex(x => x.ApprovalStatus);

            // Foreign keys
            b.HasOne(x => x.LaboratoryTask)
                .WithMany(x => x.Indicators)
                .HasForeignKey(x => x.LaboratoryTaskId)
                .IsRequired();

            b.HasOne(x => x.TestRequestSampleIndicator)
                .WithMany()
                .HasForeignKey(x => x.TestRequestSampleIndicatorId)
                .IsRequired();
        });

        // ============ LABORATORY TASK SUPPORTER CONFIGURATION ============

        builder.Entity<LaboratoryTaskSupporter>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "LaboratoryTaskSupporters", LabSpecimenManagementConsts.DbSchema);

            b.HasIndex(x => x.LaboratoryTaskId);
            b.HasIndex(x => x.UserId);
            b.HasIndex(x => new { x.LaboratoryTaskId, x.UserId }).IsUnique();

            b.HasOne(x => x.LaboratoryTask)
                .WithMany(x => x.Supporters)
                .HasForeignKey(x => x.LaboratoryTaskId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ============ LABORATORY DEPARTMENT SUPPORTER CONFIGURATION ============

        builder.Entity<LaboratoryDepartmentSupporter>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "LaboratoryDepartmentSupporters", LabSpecimenManagementConsts.DbSchema);

            b.HasIndex(x => x.LaboratoryId);
            b.HasIndex(x => x.UserId);
            b.HasIndex(x => new { x.LaboratoryId, x.UserId }).IsUnique();
            b.HasIndex(x => x.ExpirationDate); // For efficient cleanup query
        });

        // ============ LABORATORY TASK SAMPLE RECEIVED CONFIGURATION ============

        builder.Entity<LaboratoryTaskSampleReceived>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "LaboratoryTaskSampleReceiveds", LabSpecimenManagementConsts.DbSchema);

            b.HasIndex(x => x.LaboratoryTaskId);
            b.HasIndex(x => x.SampleId);
            b.HasIndex(x => new { x.LaboratoryTaskId, x.SampleId }).IsUnique();

            b.Property(x => x.ReceivedByUserName).HasMaxLength(256);

            b.HasOne(x => x.LaboratoryTask)
                .WithMany()
                .HasForeignKey(x => x.LaboratoryTaskId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(x => x.Sample)
                .WithMany()
                .HasForeignKey(x => x.SampleId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ============ INDICATOR REJECTION HISTORY CONFIGURATION ============

        builder.Entity<IndicatorRejectionHistory>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "IndicatorRejectionHistories", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.RejectionReason).IsRequired().HasMaxLength(1000);
            b.Property(x => x.ReportedByRole).HasMaxLength(50);

            b.HasIndex(x => x.IndicatorId);
            b.HasIndex(x => x.RejectedDate);
            b.HasIndex(x => x.IsCannotTest);

            b.HasOne(x => x.Indicator)
                .WithMany(x => x.RejectionHistories)
                .HasForeignKey(x => x.IndicatorId)
                .IsRequired();
        });

        // ============ REJECTION HISTORY IMAGE CONFIGURATION ============

        builder.Entity<RejectionHistoryImage>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "RejectionHistoryImages", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.FileId).IsRequired().HasMaxLength(100);
            b.Property(x => x.FileName).IsRequired().HasMaxLength(255);
            b.Property(x => x.FilePath).IsRequired().HasMaxLength(500);

            b.HasIndex(x => x.RejectionHistoryId);

            b.HasOne(x => x.RejectionHistory)
                .WithMany(x => x.Images)
                .HasForeignKey(x => x.RejectionHistoryId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ============ METHOD CHANGE HISTORY CONFIGURATION ============

        builder.Entity<MethodChangeHistory>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "MethodChangeHistories", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.OldMethodName).HasMaxLength(500);
            b.Property(x => x.NewMethodName).IsRequired().HasMaxLength(500);
            b.Property(x => x.Reason).IsRequired().HasMaxLength(2000);
            b.Property(x => x.RequestedByUserName).IsRequired().HasMaxLength(256);
            b.Property(x => x.ConfirmedByUserName).HasMaxLength(256);

            b.HasIndex(x => x.IndicatorId);
            b.HasIndex(x => x.RequestedDate);
            b.HasIndex(x => x.IsApproved);

            b.HasOne(x => x.Indicator)
                .WithMany(x => x.MethodChangeHistories)
                .HasForeignKey(x => x.IndicatorId)
                .IsRequired();
        });

        builder.Entity<TechnicianAssignmentHistory>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "TechnicianAssignmentHistories", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.HasIndex(x => x.LaboratoryTaskIndicatorId);
        });

        // ============ MẪU THỬ (chỉ tiêu × mẫu tách theo Số mẫu lấy) ============

        builder.Entity<LaboratoryTaskIndicatorTrial>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "LaboratoryTaskIndicatorTrials", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Result).HasMaxLength(500);
            b.Property(x => x.Note).HasMaxLength(2000);
            b.Property(x => x.RejectionReason).HasMaxLength(1000);

            b.HasIndex(x => x.LaboratoryTaskId);
            b.HasIndex(x => new { x.LaboratoryTaskIndicatorId, x.TrialNo }).IsUnique();

            b.HasOne<LaboratoryTaskIndicator>()
                .WithMany()
                .HasForeignKey(x => x.LaboratoryTaskIndicatorId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<LaboratoryTaskIndicatorTrialAssignee>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "LaboratoryTaskIndicatorTrialAssignees", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.HasIndex(x => new { x.TrialId, x.UserId }).IsUnique();
            b.HasIndex(x => new { x.UserId, x.LaboratoryTaskId });
            b.HasIndex(x => x.LaboratoryTaskIndicatorId);
            b.HasIndex(x => x.LaboratoryTaskId);

            b.HasOne<LaboratoryTaskIndicatorTrial>()
                .WithMany()
                .HasForeignKey(x => x.TrialId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<LaboratoryTaskIndicatorTrialEvent>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "LaboratoryTaskIndicatorTrialEvents", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Result).HasMaxLength(500);
            b.Property(x => x.Comment).HasMaxLength(2000);
            b.Property(x => x.UserIds).HasMaxLength(4000);

            b.HasIndex(x => x.TrialId);
            b.HasIndex(x => x.LaboratoryTaskIndicatorId);

            b.HasOne<LaboratoryTaskIndicatorTrial>()
                .WithMany()
                .HasForeignKey(x => x.TrialId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ============ SAMPLE TESTING IMAGE CONFIGURATION ============

        builder.Entity<SampleTestingImage>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "SampleTestingImages", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.FileId).IsRequired().HasMaxLength(100);
            b.Property(x => x.FileName).IsRequired().HasMaxLength(255);
            b.Property(x => x.FilePath).IsRequired().HasMaxLength(500);

            b.HasIndex(x => x.LaboratoryTaskId);
            b.HasIndex(x => x.SampleId);
            b.HasIndex(x => new { x.LaboratoryTaskId, x.SampleId, x.ImageType });

            b.HasOne(x => x.LaboratoryTask)
                .WithMany()
                .HasForeignKey(x => x.LaboratoryTaskId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ============ TÀI LIỆU THỬ NGHIỆM (tài liệu dùng chung + lịch sử thay đổi) ============

        builder.Entity<LaboratoryTaskDocument>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "LaboratoryTaskDocuments", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.FileId).IsRequired().HasMaxLength(100);
            b.Property(x => x.FileName).IsRequired().HasMaxLength(255);
            b.Property(x => x.FilePath).IsRequired().HasMaxLength(500);

            b.HasIndex(x => x.LaboratoryTaskId);

            b.HasOne(x => x.LaboratoryTask)
                .WithMany()
                .HasForeignKey(x => x.LaboratoryTaskId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<LaboratoryTaskFileLog>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "LaboratoryTaskFileLogs", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Title).IsRequired().HasMaxLength(300);
            b.Property(x => x.Detail).HasMaxLength(500);
            b.Property(x => x.UserName).HasMaxLength(256);

            b.HasIndex(x => new { x.LaboratoryTaskId, x.CreationTime });

            b.HasOne<LaboratoryTask>()
                .WithMany()
                .HasForeignKey(x => x.LaboratoryTaskId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ============ INDICATOR IMAGE CONFIGURATION ============

        builder.Entity<IndicatorImage>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "IndicatorImages", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.FileId).IsRequired().HasMaxLength(100);
            b.Property(x => x.FileName).IsRequired().HasMaxLength(255);
            b.Property(x => x.FilePath).IsRequired().HasMaxLength(500);

            b.HasIndex(x => x.LaboratoryTaskIndicatorId);

            b.HasOne(x => x.LaboratoryTaskIndicator)
                .WithMany(x => x.Images)
                .HasForeignKey(x => x.LaboratoryTaskIndicatorId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ============ TEST REQUEST CHANGE HISTORY CONFIGURATION ============

        builder.Entity<TestRequestChangeHistory>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "TestRequestChangeHistories", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.FieldName).IsRequired().HasMaxLength(100);
            b.Property(x => x.OldValue).HasColumnType("text");
            b.Property(x => x.NewValue).HasColumnType("text");
            b.Property(x => x.RejectionReason).HasMaxLength(1000);

            b.HasIndex(x => x.TestRequestId);
            b.HasIndex(x => x.ApprovalStatus);
            b.HasIndex(x => x.CreationTime);

            b.HasOne<TestRequest>()
                .WithMany()
                .HasForeignKey(x => x.TestRequestId)
                .IsRequired();
        });

        // ============ NOTIFICATION CONFIGURATION ============

        builder.Entity<Notification>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "Notifications", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Title).IsRequired().HasMaxLength(256);
            b.Property(x => x.Message).IsRequired().HasMaxLength(2000);
            b.Property(x => x.ReferenceId).HasMaxLength(100);
            b.Property(x => x.ReferenceType).HasMaxLength(100);

            b.HasIndex(x => x.UserId);
            b.HasIndex(x => new { x.UserId, x.IsRead });
            b.HasIndex(x => new { x.UserId, x.BranchId, x.IsRead });
            b.HasIndex(x => x.CreationTime);
        });

        // ============ QUALITY MANAGEMENT CONFIGURATION ============

        builder.Entity<QualityManagementTask>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "QualityManagementTasks", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.ContractNumber).IsRequired().HasMaxLength(100);

            b.HasIndex(x => x.TestRequestId);
            b.HasIndex(x => x.ContractNumber);
            b.HasIndex(x => x.TaskType);
            b.HasIndex(x => x.Status);
            b.HasIndex(x => x.TransferDate);
            b.HasIndex(x => x.RequestCompletionDate);
            b.HasIndex(x => x.ChangeHistoryId);

            b.HasOne(x => x.TestRequest)
                .WithMany()
                .HasForeignKey(x => x.TestRequestId)
                .IsRequired();
        });

        builder.Entity<QualityManagementIndicator>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "QualityManagementIndicators", LabSpecimenManagementConsts.DbSchema);

            b.Property(x => x.ReferenceLimit).HasMaxLength(500);
            b.Property(x => x.RejectionReason).HasMaxLength(1000);

            b.HasIndex(x => x.QualityManagementTaskId);
            b.HasIndex(x => x.LaboratoryTaskIndicatorId);
            b.HasIndex(x => x.StandardId);
            b.HasIndex(x => x.ApprovalStatus);

            b.HasOne(x => x.QualityManagementTask)
                .WithMany(x => x.Indicators)
                .HasForeignKey(x => x.QualityManagementTaskId)
                .IsRequired();

            b.HasOne(x => x.LaboratoryTaskIndicator)
                .WithMany()
                .HasForeignKey(x => x.LaboratoryTaskIndicatorId)
                .IsRequired();
        });

        builder.Entity<QualityIndicatorStatusHistory>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "QualityIndicatorStatusHistories", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Comment).HasMaxLength(1000);

            b.HasIndex(x => x.QualityManagementIndicatorId);
            b.HasIndex(x => x.CreationTime);

            b.HasOne(x => x.QualityManagementIndicator)
                .WithMany()
                .HasForeignKey(x => x.QualityManagementIndicatorId)
                .IsRequired();
        });

        // ============ QUOTATION CONFIGURATION ============

        builder.Entity<Quotation>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "Quotations", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.QuotationNumber).IsRequired().HasMaxLength(50);
            b.Property(x => x.CustomerName).IsRequired().HasMaxLength(256);
            b.Property(x => x.ProvinceCode).HasMaxLength(10);
            b.Property(x => x.DistrictCode).HasMaxLength(10);
            b.Property(x => x.WardCode).HasMaxLength(10);
            b.Property(x => x.Address).HasMaxLength(500);
            b.Property(x => x.TaxCode).HasMaxLength(50);
            b.Property(x => x.ContactPerson).HasMaxLength(256);
            b.Property(x => x.Phone).HasMaxLength(50);
            b.Property(x => x.TotalCost).HasPrecision(18, 2);
            b.Property(x => x.Notes).HasMaxLength(2000);

            b.HasIndex(x => new { x.BranchId, x.QuotationNumber }).IsUnique().AreNullsDistinct(false);
            b.HasIndex(x => x.QuotationDate);
            b.HasIndex(x => x.CustomerName);
            b.HasIndex(x => x.Status);
            b.HasIndex(x => x.OrganizationId);

            b.HasOne(x => x.Organization)
                .WithMany()
                .HasForeignKey(x => x.OrganizationId)
                .IsRequired(false);
        });

        builder.Entity<QuotationSample>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "QuotationSamples", LabSpecimenManagementConsts.DbSchema);

            b.Property(x => x.SampleName).IsRequired().HasMaxLength(256);
            b.Property(x => x.TotalPrice).HasPrecision(18, 2);

            b.HasIndex(x => x.QuotationId);

            b.HasOne(x => x.Quotation)
                .WithMany(x => x.Samples)
                .HasForeignKey(x => x.QuotationId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<QuotationSampleIndicator>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "QuotationSampleIndicators", LabSpecimenManagementConsts.DbSchema);

            b.Property(x => x.IndicatorName).IsRequired().HasMaxLength(256);
            b.Property(x => x.TestMethodName).IsRequired().HasMaxLength(256);
            b.Property(x => x.UnitPrice).HasPrecision(18, 2);

            b.HasIndex(x => x.QuotationSampleId);
            b.HasIndex(x => x.IndicatorId);
            b.HasIndex(x => x.TestMethodId);

            b.HasOne(x => x.QuotationSample)
                .WithMany(x => x.Indicators)
                .HasForeignKey(x => x.QuotationSampleId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(x => x.Indicator)
                .WithMany()
                .HasForeignKey(x => x.IndicatorId)
                .IsRequired();

            b.HasOne(x => x.TestMethod)
                .WithMany()
                .HasForeignKey(x => x.TestMethodId)
                .IsRequired();

            b.Property(x => x.SpecimenTypeName).HasMaxLength(256);
            b.Property(x => x.Note).HasMaxLength(500);
            b.HasIndex(x => x.SpecimenTypeId);

            b.HasOne(x => x.SpecimenType)
                .WithMany()
                .HasForeignKey(x => x.SpecimenTypeId)
                .IsRequired(false);
        });

        // ============ RECEIPT CONFIGURATION ============

        builder.Entity<Receipt>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "Receipts", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.ReceiptNumber).HasMaxLength(50);
            b.Property(x => x.Notes).HasMaxLength(2000);

            b.HasIndex(x => x.TestRequestId).IsUnique();
            b.HasIndex(x => x.Status);
            b.HasIndex(x => x.ReceiptNumber);

            b.HasOne(x => x.TestRequest)
                .WithMany()
                .HasForeignKey(x => x.TestRequestId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ============ PAYMENT HISTORY CONFIGURATION ============

        builder.Entity<PaymentHistory>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "PaymentHistories", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Amount).HasPrecision(18, 2);
            b.Property(x => x.RemainingAmountBeforePayment).HasPrecision(18, 2);
            b.Property(x => x.Notes).HasMaxLength(1000);
            b.Property(x => x.ReceiptNumber).HasMaxLength(50);

            b.HasIndex(x => x.ReceiptId);
            b.HasIndex(x => x.ReceiptNumber);
            b.HasIndex(x => x.PaymentNumber);
            b.HasIndex(x => x.PaymentDate);

            b.HasOne(x => x.Receipt)
                .WithMany(x => x.PaymentHistories)
                .HasForeignKey(x => x.ReceiptId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ============ PUBLISHED REPORT CONFIGURATION ============

        builder.Entity<PublishedReport>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "PublishedReports", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.FileName).IsRequired().HasMaxLength(500);
            b.Property(x => x.ReportType).IsRequired().HasMaxLength(20);
            b.Property(x => x.PrintNote).HasMaxLength(1000);
            b.Property(x => x.IndicatorIds).IsRequired();

            b.HasIndex(x => x.TestRequestId);
            b.HasIndex(x => x.QualityManagementTaskId);
            b.HasIndex(x => x.CreationTime);

            b.HasOne(x => x.TestRequest)
                .WithMany()
                .HasForeignKey(x => x.TestRequestId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(x => x.QualityManagementTask)
                .WithMany()
                .HasForeignKey(x => x.QualityManagementTaskId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ============ PHIÊN BẢN BÁO CÁO KẾT QUẢ ============

        builder.Entity<ReportVersion>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "ReportVersions", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Code).IsRequired().HasMaxLength(ReportVersionConsts.MaxCodeLength);
            b.Property(x => x.PrinterName).HasMaxLength(ReportVersionConsts.MaxNameLength);
            b.Property(x => x.DestroyedByName).HasMaxLength(ReportVersionConsts.MaxNameLength);
            b.Property(x => x.VicePresidentName).HasMaxLength(ReportVersionConsts.MaxNameLength);
            b.Property(x => x.TemplateNames).HasMaxLength(ReportVersionConsts.MaxTemplateNamesLength);
            b.Property(x => x.SnapshotJson).IsRequired();

            // Số phiên bản unique theo phiếu → 2 lần in đồng thời không ra trùng V{n}
            b.HasIndex(x => new { x.TestRequestId, x.VersionNumber }).IsUnique();
            b.HasIndex(x => x.QualityManagementTaskId);

            b.HasMany(x => x.Files)
                .WithOne()
                .HasForeignKey(x => x.ReportVersionId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ReportVersionFile>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "ReportVersionFiles", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.StoredFileName).IsRequired().HasMaxLength(ReportVersionConsts.MaxFileNameLength);
            b.Property(x => x.TemplateName).HasMaxLength(ReportVersionConsts.MaxNameLength);
            b.Property(x => x.LaboratoryName).HasMaxLength(ReportVersionConsts.MaxNameLength);
            b.Property(x => x.SampleCodes).HasMaxLength(ReportVersionConsts.MaxSampleCodesLength);
            b.Property(x => x.SampleIds).IsRequired();
            b.Property(x => x.IndicatorIds).IsRequired();
        });

        builder.Entity<ReportVersionLog>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "ReportVersionLogs", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.CreatorName).HasMaxLength(ReportVersionConsts.MaxNameLength);

            b.HasIndex(x => new { x.ReportVersionId, x.CreationTime });
        });

        // ============ DỊCH VỤ KHÁC / TIÊU CHUẨN SO SÁNH CỦA PHIẾU ============

        builder.Entity<TestRequestOtherService>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "TestRequestOtherServices", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Name).IsRequired().HasMaxLength(256);
            b.Property(x => x.Price).HasPrecision(18, 2);

            b.HasIndex(x => x.TestRequestId);

            b.HasOne<TestRequest>()
                .WithMany()
                .HasForeignKey(x => x.TestRequestId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<TestRequestComparisonStandard>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "TestRequestComparisonStandards", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Name).IsRequired().HasMaxLength(500);

            b.HasIndex(x => x.TestRequestId);

            b.HasOne<TestRequest>()
                .WithMany()
                .HasForeignKey(x => x.TestRequestId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ============ DELIVERY (HANDOVER PRINT) HISTORY CONFIGURATION ============

        builder.Entity<TestRequestDeliveryHistory>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "TestRequestDeliveryHistories", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.PrintedByUserName).HasMaxLength(256);

            b.HasIndex(x => x.TestRequestId);

            b.HasOne<TestRequest>()
                .WithMany()
                .HasForeignKey(x => x.TestRequestId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ============ COST CHANGE HISTORY CONFIGURATION ============

        builder.Entity<CostChangeHistory>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "CostChangeHistories", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.AffectedIndicatorName).HasMaxLength(500);
            b.Property(x => x.Reason).HasMaxLength(1000);

            b.HasIndex(x => x.TestRequestId);
            b.HasIndex(x => x.CreationTime);

            b.HasOne(x => x.TestRequest)
                .WithMany()
                .HasForeignKey(x => x.TestRequestId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ============ INDICATOR NAME CHANGE HISTORY (admin sửa tên chỉ tiêu trên chứng từ) ============

        builder.Entity<IndicatorNameChangeHistory>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "IndicatorNameChangeHistories", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.HasIndex(x => new { x.Source, x.DocumentId });
            b.HasIndex(x => x.LineId);
        });

        // ============ TEMPORARY ACCESS GRANT CONFIGURATION ============

        builder.Entity<TemporaryAccessGrant>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "TemporaryAccessGrants", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.EmployeeFullName).IsRequired().HasMaxLength(256);
            b.Property(x => x.EmployeeEmail).HasMaxLength(256);
            b.Property(x => x.EmployeePhone).HasMaxLength(32);
            b.Property(x => x.ExternalUsername).HasMaxLength(256);
            b.Property(x => x.SelectedModules).IsRequired().HasColumnType("text");
            b.Property(x => x.GrantedPermissions).IsRequired().HasColumnType("text");
            b.Property(x => x.Reason).HasMaxLength(1000);
            b.Property(x => x.GrantedByName).HasMaxLength(256);

            b.HasIndex(x => x.Status);
            b.HasIndex(x => x.ExpiryDate);
            b.HasIndex(x => x.UserId);
        });

        // ============ SUPPLEMENTARY TASK CONFIGURATION ============
        builder.Entity<SupplementaryTask>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "SupplementaryTasks", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Title).IsRequired().HasMaxLength(500);
            b.Property(x => x.Description);
            b.Property(x => x.AssignedToName).IsRequired().HasMaxLength(256);
            b.Property(x => x.ImageUrls);
            b.Property(x => x.IsPrivate).HasDefaultValue(false);

            b.HasIndex(x => x.Status);
            b.HasIndex(x => x.AssignedToId);
            b.HasIndex(x => x.DueDate);
        });

        builder.Entity<SupplementaryTaskLog>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "SupplementaryTaskLogs", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.ChangedByName).IsRequired().HasMaxLength(256);
            b.Property(x => x.Note).HasMaxLength(512);

            b.HasIndex(x => x.TaskId);
        });

        builder.Entity<SamplingTicket>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "SamplingTickets", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.TicketNumber).IsRequired().HasMaxLength(SamplingTicketConsts.MaxTicketNumberLength);
            b.Property(x => x.ApprovedByName).HasMaxLength(SamplingTicketConsts.MaxNameLength);
            b.Property(x => x.RejectedByName).HasMaxLength(SamplingTicketConsts.MaxNameLength);
            b.Property(x => x.RejectionReason).HasMaxLength(SamplingTicketConsts.MaxReasonLength);
            b.Property(x => x.SamplerName).HasMaxLength(SamplingTicketConsts.MaxNameLength);

            b.HasOne(x => x.TestRequest).WithMany().HasForeignKey(x => x.TestRequestId).OnDelete(DeleteBehavior.Restrict);
            b.HasMany(x => x.Items).WithOne(x => x.SamplingTicket).HasForeignKey(x => x.SamplingTicketId).OnDelete(DeleteBehavior.Cascade);

            // Số phiếu = số PTN (có thể trùng số hợp đồng) → không unique; 1 PTN 1 phiếu đã chặn bằng index TestRequestId.
            b.HasIndex(x => new { x.BranchId, x.TicketNumber });
            b.HasIndex(x => x.TestRequestId).IsUnique().HasFilter("\"IsDeleted\" = false");
            b.HasIndex(x => new { x.Status, x.AppointmentDate });
        });

        builder.Entity<SamplingTicketItem>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "SamplingTicketItems", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.SampleCode).IsRequired().HasMaxLength(SamplingTicketConsts.MaxCodeLength);
            b.Property(x => x.SampleName).IsRequired().HasMaxLength(SamplingTicketConsts.MaxNameLength * 2);
            b.Property(x => x.SpecimenTypeName).HasMaxLength(SamplingTicketConsts.MaxNameLength);
            b.Property(x => x.Quantity).HasMaxLength(SamplingTicketConsts.MaxQuantityLength);
            b.Property(x => x.Condition).HasMaxLength(SamplingTicketConsts.MaxConditionLength);
            b.Property(x => x.TakenByName).HasMaxLength(SamplingTicketConsts.MaxNameLength);

            b.HasMany(x => x.Images).WithOne(x => x.Item).HasForeignKey(x => x.SamplingTicketItemId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => x.SamplingTicketId);
            b.HasIndex(x => x.TestRequestSampleId);
        });

        builder.Entity<SamplingTicketItemImage>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "SamplingTicketItemImages", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.FileId).IsRequired().HasMaxLength(100);
            b.Property(x => x.FileName).IsRequired().HasMaxLength(255);
            b.HasIndex(x => x.SamplingTicketItemId);
        });

        builder.Entity<SamplingTicketLog>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "SamplingTicketLogs", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.ChangedByName).IsRequired().HasMaxLength(SamplingTicketConsts.MaxNameLength);
            b.Property(x => x.Note).HasMaxLength(SamplingTicketConsts.MaxNoteLength);
            b.HasIndex(x => x.SamplingTicketId);
        });

        ConfigureBranches(builder);
    }

    private static void ConfigureBranches(ModelBuilder builder)
    {
        builder.Entity<Branch>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "Branches", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Code).IsRequired().HasMaxLength(BranchConsts.MaxCodeLength);
            b.Property(x => x.Name).IsRequired().HasMaxLength(BranchConsts.MaxNameLength);
            b.Property(x => x.Address).HasMaxLength(BranchConsts.MaxAddressLength);
            b.Property(x => x.Phone).HasMaxLength(BranchConsts.MaxPhoneLength);
            b.Property(x => x.Email).HasMaxLength(BranchConsts.MaxEmailLength);
            b.Property(x => x.Description).HasMaxLength(BranchConsts.MaxDescriptionLength);
            b.Property(x => x.Province).HasMaxLength(BranchConsts.MaxProvinceLength);
            b.Property(x => x.TaxCode).HasMaxLength(BranchConsts.MaxTaxCodeLength);

            b.HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.DirectorUserId).OnDelete(DeleteBehavior.SetNull);
            b.HasIndex(x => x.DirectorUserId);

            b.HasIndex(x => x.Code).IsUnique().HasFilter("\"IsDeleted\" = false");
        });

        builder.Entity<UserBranchAssignment>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "UserBranchAssignments", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Position).HasMaxLength(BranchConsts.MaxPositionLength);

            b.HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Department>().WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.SetNull);

            b.HasMany(x => x.Roles).WithOne().HasForeignKey(x => x.AssignmentId).OnDelete(DeleteBehavior.Cascade);

            // Mỗi user chỉ có 1 dòng / chi nhánh, và tối đa 1 dòng "Tất cả chi nhánh" (BranchId = null)
            b.HasIndex(x => new { x.UserId, x.BranchId }).IsUnique().AreNullsDistinct(false);
            b.HasIndex(x => x.BranchId);
        });

        builder.Entity<UserBranchAssignmentRole>(b =>
        {
            b.ToTable(LabSpecimenManagementConsts.DbTablePrefix + "UserBranchAssignmentRoles", LabSpecimenManagementConsts.DbSchema);
            b.ConfigureByConvention();

            b.HasKey(x => new { x.AssignmentId, x.RoleId });
            b.HasOne<IdentityRole>().WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => x.RoleId);
        });

        ConfigureMultiBranchEntities(builder);
    }
}
