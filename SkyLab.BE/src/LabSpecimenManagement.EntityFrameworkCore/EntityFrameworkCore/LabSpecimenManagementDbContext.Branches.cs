using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using LabSpecimenManagement.Branches;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp.Data;

namespace LabSpecimenManagement.EntityFrameworkCore;

/// <summary>
/// Tách dữ liệu theo chi nhánh cho mọi entity <see cref="IMultiBranch"/>:
/// <list type="bullet">
/// <item>Global filter: chỉ thấy dữ liệu của chi nhánh đang chọn, không bao giờ thấy dữ liệu của chi nhánh đã xoá
/// (xem <see cref="CreateFilterExpression{TEntity}"/>).</item>
/// <item>Khi thêm mới: tự gán <see cref="IMultiBranch.BranchId"/> + snapshot mã/tên chi nhánh.</item>
/// </list>
/// </summary>
public partial class LabSpecimenManagementDbContext
{
    protected ICurrentBranch? CurrentBranch => LazyServiceProvider?.LazyGetService<ICurrentBranch>();

    /// <summary>
    /// Tắt hẳn filter chi nhánh qua <c>IDataFilter&lt;IMultiBranch&gt;</c> → thấy mọi dữ liệu, kể cả của chi nhánh đã xoá.
    /// Đọc lại mỗi lần chạy query (EF tham số hoá member của DbContext).
    /// </summary>
    protected bool BranchFilterDisabled => !(DataFilter?.IsEnabled<IMultiBranch>() ?? false);

    /// <summary>
    /// Không giới hạn 1 chi nhánh: chưa có ngữ cảnh chi nhánh (job nền, request ẩn danh, seed, migration)
    /// hoặc đang xem "Tất cả chi nhánh". Khi đó vẫn ẩn dữ liệu của chi nhánh đã xoá.
    /// </summary>
    protected bool BranchFilterAllBranches =>
        CurrentBranch == null
        || !CurrentBranch.IsResolved
        || CurrentBranch.IsAllBranches;

    /// <summary>
    /// Chi nhánh dùng để lọc. User đã đăng nhập nhưng chưa được phân công chi nhánh nào
    /// → <see cref="Guid.Empty"/> → không thấy dữ liệu nào.
    /// </summary>
    protected Guid BranchFilterId => CurrentBranch?.Id ?? Guid.Empty;

    private static void ConfigureMultiBranchEntities(ModelBuilder builder)
    {
        foreach (var entityType in builder.Model.GetEntityTypes().ToList())
        {
            var clrType = entityType.ClrType;
            if (!typeof(IMultiBranch).IsAssignableFrom(clrType) || entityType.IsOwned())
            {
                continue;
            }

            var entity = builder.Entity(clrType);

            // Bảng đã có index (unique) bắt đầu bằng BranchId thì không cần thêm.
            var hasLeadingIndex = entityType.GetIndexes()
                .Any(i => i.Properties[0].Name == nameof(IMultiBranch.BranchId));
            if (!hasLeadingIndex)
            {
                entity.HasIndex(nameof(IMultiBranch.BranchId));
            }

            if (typeof(IHasBranchSnapshot).IsAssignableFrom(clrType))
            {
                entity.Property(nameof(IHasBranchSnapshot.BranchCode)).HasMaxLength(BranchConsts.MaxCodeLength);
                entity.Property(nameof(IHasBranchSnapshot.BranchName)).HasMaxLength(BranchConsts.MaxNameLength);
            }
        }
    }

    protected override bool ShouldFilterEntity<TEntity>(IMutableEntityType entityType)
    {
        if (typeof(IMultiBranch).IsAssignableFrom(typeof(TEntity)) || typeof(TEntity) == typeof(UserBranchAssignment))
        {
            return true;
        }

        return base.ShouldFilterEntity<TEntity>(entityType);
    }

    /// <summary>
    /// Xoá chi nhánh = xoá mềm, dữ liệu vẫn giữ nguyên nhưng không ai xem được nữa:
    /// <list type="bullet">
    /// <item>Dữ liệu chi nhánh: ở 1 chi nhánh cụ thể chỉ thấy chi nhánh đó (middleware không cho chọn chi nhánh đã xoá);
    /// ở "Tất cả chi nhánh" thấy dữ liệu của mọi chi nhánh chưa xoá (+ bản ghi cũ chưa gán chi nhánh).</item>
    /// <item>Phân công nhân viên tại chi nhánh đã xoá coi như đã xoá (tắt filter xoá mềm mới thấy lại).</item>
    /// </list>
    /// "Chi nhánh chưa xoá" dùng chính filter xoá mềm của <see cref="Branch"/>.
    /// </summary>
    protected override Expression<Func<TEntity, bool>>? CreateFilterExpression<TEntity>(ModelBuilder modelBuilder)
    {
        var expression = base.CreateFilterExpression<TEntity>(modelBuilder);

        Expression<Func<TEntity, bool>>? branchFilter = null;
        if (typeof(IMultiBranch).IsAssignableFrom(typeof(TEntity)))
        {
            branchFilter = e =>
                BranchFilterDisabled
                || (BranchFilterAllBranches
                    && (EF.Property<Guid?>(e, nameof(IMultiBranch.BranchId)) == null
                        || Set<Branch>().Select(b => (Guid?)b.Id).Contains(EF.Property<Guid?>(e, nameof(IMultiBranch.BranchId)))))
                || (!BranchFilterAllBranches && EF.Property<Guid?>(e, nameof(IMultiBranch.BranchId)) == BranchFilterId);
        }
        else if (typeof(TEntity) == typeof(UserBranchAssignment))
        {
            branchFilter = e =>
                !IsSoftDeleteFilterEnabled
                || EF.Property<Guid?>(e, nameof(UserBranchAssignment.BranchId)) == null
                || Set<Branch>().Select(b => (Guid?)b.Id).Contains(EF.Property<Guid?>(e, nameof(UserBranchAssignment.BranchId)));
        }

        if (branchFilter != null)
        {
            expression = expression == null ? branchFilter : QueryFilterExpressionHelper.CombineExpressions(expression, branchFilter);
        }

        return expression;
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        AssignBranchToAddedEntitiesAsync(CancellationToken.None, isAsync: false).GetAwaiter().GetResult();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        await AssignBranchToAddedEntitiesAsync(cancellationToken, isAsync: true);
        return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>
    /// Gán chi nhánh cho các entity mới thêm chưa có BranchId:
    /// <list type="number">
    /// <item>Đang ở 1 chi nhánh cụ thể → chi nhánh đó.</item>
    /// <item>Ngược lại suy ra từ entity cha (khoá ngoại) hoặc từ các entity đang được theo dõi
    /// cùng 1 chi nhánh duy nhất (vd. đang xem "Tất cả chi nhánh" mà sửa 1 phiếu → lịch sử theo phiếu).</item>
    /// <item>Không suy ra được: đang ở "Tất cả chi nhánh" → chặn, yêu cầu chọn 1 chi nhánh;
    /// chưa có ngữ cảnh (job nền, seed) → để trống + ghi log cảnh báo.</item>
    /// </list>
    /// Sau đó điền snapshot mã/tên chi nhánh cho <see cref="IHasBranchSnapshot"/>.
    /// </summary>
    private async Task AssignBranchToAddedEntitiesAsync(CancellationToken cancellationToken, bool isAsync)
    {
        var added = ChangeTracker.Entries()
            .Where(e => e.State == EntityState.Added && e.Entity is IMultiBranch)
            .ToList();
        if (added.Count == 0)
        {
            return;
        }

        var pending = added.Where(e => ((IMultiBranch)e.Entity).BranchId == null).ToList();
        if (pending.Count > 0)
        {
            var currentBranch = CurrentBranch;
            if (currentBranch?.Id is { } branchId)
            {
                foreach (var entry in pending)
                {
                    ((IMultiBranch)entry.Entity).BranchId = branchId;
                }
            }
            else
            {
                await InferBranchAsync(pending, cancellationToken, isAsync);

                var unresolved = pending.Where(e => ((IMultiBranch)e.Entity).BranchId == null).ToList();
                if (unresolved.Count > 0)
                {
                    if (currentBranch is { IsResolved: true })
                    {
                        // Đang xem "Tất cả chi nhánh" (hoặc user chưa có chi nhánh) mà tạo dữ liệu gốc.
                        throw new Common.Exceptions.ValidationException(BranchConsts.SelectBranchErrorField, BranchConsts.SelectBranchToCreateMessage);
                    }

                    var logger = LazyServiceProvider?.LazyGetService<ILogger<LabSpecimenManagementDbContext>>()
                                 ?? NullLogger<LabSpecimenManagementDbContext>.Instance;
                    logger.LogWarning(
                        "Tạo {Count} bản ghi không có chi nhánh ngoài ngữ cảnh request: {Types}",
                        unresolved.Count,
                        string.Join(", ", unresolved.Select(e => e.Entity.GetType().Name).Distinct()));
                }
            }
        }

        await FillBranchSnapshotsAsync(added, cancellationToken, isAsync);
    }

    private async Task InferBranchAsync(List<EntityEntry> pending, CancellationToken cancellationToken, bool isAsync)
    {
        // Lặp vì entity cha có thể cũng vừa được thêm và chỉ nhận BranchId ở vòng trước.
        bool progressed;
        do
        {
            progressed = false;
            foreach (var entry in pending)
            {
                var entity = (IMultiBranch)entry.Entity;
                if (entity.BranchId != null)
                {
                    continue;
                }

                var inferred = await FindPrincipalBranchIdAsync(entry, cancellationToken, isAsync);
                if (inferred != null)
                {
                    entity.BranchId = inferred;
                    progressed = true;
                }
            }
        } while (progressed && pending.Any(e => ((IMultiBranch)e.Entity).BranchId == null));

        if (pending.All(e => ((IMultiBranch)e.Entity).BranchId != null))
        {
            return;
        }

        // Không có khoá ngoại (vd. bảng lịch sử chỉ lưu Id): dùng chi nhánh duy nhất của các entity đang theo dõi.
        var trackedBranchIds = ChangeTracker.Entries()
            .Where(e => e.Entity is IMultiBranch && e.State != EntityState.Detached)
            .Select(e => ((IMultiBranch)e.Entity).BranchId)
            .Where(id => id != null)
            .Distinct()
            .Take(2)
            .ToList();

        if (trackedBranchIds.Count == 1)
        {
            foreach (var entry in pending.Where(e => ((IMultiBranch)e.Entity).BranchId == null))
            {
                ((IMultiBranch)entry.Entity).BranchId = trackedBranchIds[0];
            }
        }
    }

    private async Task<Guid?> FindPrincipalBranchIdAsync(EntityEntry entry, CancellationToken cancellationToken, bool isAsync)
    {
        foreach (var foreignKey in entry.Metadata.GetForeignKeys())
        {
            var principalType = foreignKey.PrincipalEntityType.ClrType;
            if (!typeof(IMultiBranch).IsAssignableFrom(principalType))
            {
                continue;
            }

            var keyValues = foreignKey.Properties
                .Select(p => entry.Property(p.Name).CurrentValue)
                .ToArray();
            if (keyValues.Any(v => v == null))
            {
                continue;
            }

            // Find: lấy từ ChangeTracker trước, không có mới truy vấn DB.
            var principal = isAsync
                ? await FindAsync(principalType, keyValues, cancellationToken)
                : Find(principalType, keyValues);

            if (principal is IMultiBranch { BranchId: { } branchId })
            {
                return branchId;
            }
        }

        return null;
    }

    private async Task FillBranchSnapshotsAsync(List<EntityEntry> added, CancellationToken cancellationToken, bool isAsync)
    {
        var snapshots = added
            .Select(e => e.Entity)
            .OfType<IHasBranchSnapshot>()
            .Where(e => e.BranchId != null && (e.BranchCode == null || e.BranchName == null))
            .ToList();
        if (snapshots.Count == 0)
        {
            return;
        }

        var branchIds = snapshots.Select(e => e.BranchId!.Value).Distinct().ToList();
        var query = Set<Branch>().AsNoTracking()
            .IgnoreQueryFilters()
            .Where(b => branchIds.Contains(b.Id))
            .Select(b => new { b.Id, b.Code, b.Name });
        var branches = isAsync
            ? await query.ToListAsync(cancellationToken)
            : query.ToList();
        var byId = branches.ToDictionary(b => b.Id);

        foreach (var entity in snapshots)
        {
            if (byId.TryGetValue(entity.BranchId!.Value, out var branch))
            {
                entity.BranchCode ??= branch.Code;
                entity.BranchName ??= branch.Name;
            }
        }
    }
}

/// <summary>Ghép 2 biểu thức filter bằng AND, thay tham số của biểu thức thứ 2 bằng tham số của biểu thức thứ 1.</summary>
internal static class QueryFilterExpressionHelper
{
    public static Expression<Func<T, bool>> CombineExpressions<T>(Expression<Func<T, bool>> left, Expression<Func<T, bool>> right)
    {
        var parameter = left.Parameters[0];
        var rightBody = new ReplaceParameterVisitor(right.Parameters[0], parameter).Visit(right.Body)!;
        return Expression.Lambda<Func<T, bool>>(Expression.AndAlso(left.Body, rightBody), parameter);
    }

    private sealed class ReplaceParameterVisitor : ExpressionVisitor
    {
        private readonly ParameterExpression _from;
        private readonly ParameterExpression _to;

        public ReplaceParameterVisitor(ParameterExpression from, ParameterExpression to)
        {
            _from = from;
            _to = to;
        }

        protected override Expression VisitParameter(ParameterExpression node) => node == _from ? _to : base.VisitParameter(node);
    }
}
