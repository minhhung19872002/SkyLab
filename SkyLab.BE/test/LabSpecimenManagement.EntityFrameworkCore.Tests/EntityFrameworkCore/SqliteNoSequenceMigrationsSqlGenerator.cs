using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Sqlite.Migrations.Internal;
using Microsoft.EntityFrameworkCore.Update;

namespace LabSpecimenManagement.EntityFrameworkCore;

/// <summary>
/// DbContext khai báo sequence (AppServiceCodeSeq...) cho SQL Server — SQLite không hỗ trợ
/// nên khi tạo bảng cho DB test thì bỏ qua lệnh tạo sequence.
/// </summary>
#pragma warning disable EF1001 // SqliteMigrationsSqlGenerator là API internal của EF
public class SqliteNoSequenceMigrationsSqlGenerator : SqliteMigrationsSqlGenerator
{
    public SqliteNoSequenceMigrationsSqlGenerator(
        MigrationsSqlGeneratorDependencies dependencies,
        IRelationalAnnotationProvider migrationsAnnotations)
        : base(dependencies, migrationsAnnotations)
    {
    }

    protected override void Generate(CreateSequenceOperation operation, IModel? model, MigrationCommandListBuilder builder)
    {
    }
}
#pragma warning restore EF1001
