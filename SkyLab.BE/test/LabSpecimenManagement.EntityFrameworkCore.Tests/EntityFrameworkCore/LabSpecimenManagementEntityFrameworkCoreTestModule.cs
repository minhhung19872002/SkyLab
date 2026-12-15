using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Sqlite;
using Volo.Abp.FeatureManagement;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.SettingManagement;
using Volo.Abp.Uow;

namespace LabSpecimenManagement.EntityFrameworkCore;

[DependsOn(
    typeof(LabSpecimenManagementApplicationTestModule),
    typeof(LabSpecimenManagementEntityFrameworkCoreModule),
    typeof(AbpEntityFrameworkCoreSqliteModule)
    )]
public class LabSpecimenManagementEntityFrameworkCoreTestModule : AbpModule
{
    private SqliteConnection? _sqliteConnection;

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<FeatureManagementOptions>(options =>
        {
            options.SaveStaticFeaturesToDatabase = false;
            options.IsDynamicFeatureStoreEnabled = false;
        });
        Configure<PermissionManagementOptions>(options =>
        {
            options.SaveStaticPermissionsToDatabase = false;
            options.IsDynamicPermissionStoreEnabled = false;
        });
        Configure<SettingManagementOptions>(options =>
        {
            options.SaveStaticSettingsToDatabase = false;
            options.IsDynamicSettingStoreEnabled = false;
        });
        context.Services.AddAlwaysDisableUnitOfWorkTransaction();
        // AuthAppService cần IHttpContextAccessor (Host mới đăng ký); ngoài request thì HttpContext = null.
        context.Services.AddHttpContextAccessor();

        ConfigureInMemorySqlite(context.Services);
    }

    private void ConfigureInMemorySqlite(IServiceCollection services)
    {
        _sqliteConnection = CreateDatabaseAndGetConnection();

        services.Configure<AbpDbContextOptions>(options =>
        {
            options.Configure(context =>
            {
                context.DbContextOptions.UseSqlite(_sqliteConnection);
            });
        });
    }

    public override void OnApplicationShutdown(ApplicationShutdownContext context)
    {
        _sqliteConnection?.Dispose();
    }

    private static SqliteConnection CreateDatabaseAndGetConnection()
    {
        var connection = new AbpUnitTestSqliteConnection("Data Source=:memory:");
        connection.Open();

        // Giả lập 2 hàm PostgreSQL dùng trong DEFAULT sinh mã (vd TestMethodIndicator.ServiceCode = 'DV' || app_pad_code(nextval(...))).
        long sequence = 0;
        connection.CreateFunction("nextval", (string _) => System.Threading.Interlocked.Increment(ref sequence));
        connection.CreateFunction("app_pad_code", (long n) => n.ToString("D6"));

        var options = new DbContextOptionsBuilder<LabSpecimenManagementDbContext>()
            .UseSqlite(connection)
            .ReplaceService<IMigrationsSqlGenerator, SqliteNoSequenceMigrationsSqlGenerator>()
            .Options;

        using (var context = new LabSpecimenManagementDbContext(options))
        {
            context.GetService<IRelationalDatabaseCreator>().CreateTables();
        }

        return connection;
    }
}
