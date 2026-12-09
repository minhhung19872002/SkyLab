using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using LabSpecimenManagement.Branches;
using LabSpecimenManagement.Common;
using Microsoft.AspNetCore.Http;
using Volo.Abp.Users;

namespace LabSpecimenManagement.Middlewares;

/// <summary>
/// Xác định chi nhánh đang làm việc cho request từ header <see cref="BranchConsts.HeaderName"/>
/// (Guid chi nhánh hoặc "all" = Tất cả chi nhánh).
/// <list type="bullet">
/// <item>Không gửi header → chi nhánh mặc định của user (xem <see cref="UserBranchAccess.ResolveDefault"/>).</item>
/// <item>Gửi chi nhánh user không được phân công / "all" khi không có quyền → 403 mã <see cref="BranchConsts.ForbiddenErrorCode"/>,
/// FE xoá chi nhánh đã lưu và tải lại.</item>
/// </list>
/// Phải đặt sau UseAuthentication/UseDynamicClaims (cần user) và trước UseAuthorization (quyền phụ thuộc chi nhánh).
/// </summary>
public class CurrentBranchMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly RequestDelegate _next;

    public CurrentBranchMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(
        HttpContext context,
        ICurrentUser currentUser,
        ICurrentBranch currentBranch,
        IUserBranchAccessProvider branchAccessProvider)
    {
        if (!currentUser.IsAuthenticated || !currentUser.Id.HasValue)
        {
            await _next(context);
            return;
        }

        var access = await branchAccessProvider.GetAsync(currentUser.Id.Value);
        var header = context.Request.Headers[BranchConsts.HeaderName].ToString().Trim();

        Guid? branchId;
        bool isAllBranches;

        if (string.IsNullOrEmpty(header))
        {
            (branchId, isAllBranches) = access.ResolveDefault();
        }
        else if (string.Equals(header, BranchConsts.AllBranchesValue, StringComparison.OrdinalIgnoreCase))
        {
            if (!access.CanViewAllBranches)
            {
                await WriteForbiddenAsync(context, "Bạn không có quyền xem tất cả chi nhánh.");
                return;
            }

            (branchId, isAllBranches) = (null, true);
        }
        else if (Guid.TryParse(header, out var requested) && access.CanAccess(requested))
        {
            (branchId, isAllBranches) = (requested, false);
        }
        else
        {
            await WriteForbiddenAsync(context, "Bạn không được phân công vào chi nhánh này hoặc chi nhánh đã ngưng hoạt động.");
            return;
        }

        using (currentBranch.Change(branchId, isAllBranches))
        {
            await _next(context);
        }
    }

    private static async Task WriteForbiddenAsync(HttpContext context, string message)
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        context.Response.ContentType = "application/json; charset=utf-8";

        var body = ApiResponse<object>.Fail(new Dictionary<string, List<string>>
        {
            { BranchConsts.ForbiddenErrorCode, new List<string> { message } }
        }, StatusCodes.Status403Forbidden);

        await context.Response.WriteAsync(JsonSerializer.Serialize(body, JsonOptions));
    }
}
