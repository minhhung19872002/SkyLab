using System;
using System.Threading;
using Volo.Abp.DependencyInjection;

namespace LabSpecimenManagement.Branches;

public class CurrentBranch : ICurrentBranch, ISingletonDependency
{
    private static readonly AsyncLocal<BranchScope?> CurrentScope = new();

    public Guid? Id => CurrentScope.Value?.BranchId;

    public bool IsAllBranches => CurrentScope.Value?.IsAllBranches ?? false;

    /// <summary>Đã có ngữ cảnh chi nhánh (request đã qua CurrentBranchMiddleware hoặc đã gọi <see cref="Change"/>).</summary>
    public bool IsResolved => CurrentScope.Value != null;

    public IDisposable Change(Guid? branchId, bool isAllBranches = false)
    {
        var parent = CurrentScope.Value;
        CurrentScope.Value = new BranchScope(isAllBranches ? null : branchId, isAllBranches);
        return new DisposeAction(() => CurrentScope.Value = parent);
    }

    private sealed record BranchScope(Guid? BranchId, bool IsAllBranches);

    private sealed class DisposeAction : IDisposable
    {
        private readonly Action _action;
        public DisposeAction(Action action) => _action = action;
        public void Dispose() => _action();
    }
}
