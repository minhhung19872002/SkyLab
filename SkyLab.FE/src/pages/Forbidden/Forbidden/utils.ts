import { ALL_BRANCHES, ENABLE_ALL_BRANCHES_VIEW, type BranchSummary } from '../../../services/branchContext';

/** Lý do hiển thị trang 403 */
export type ForbiddenReason =
  /** Không còn phiên đăng nhập (mất token / user trên máy) */
  | 'session'
  /** Tài khoản chưa được phân công chi nhánh nào */
  | 'noBranch'
  /** Có chi nhánh nhưng chưa có nhóm quyền / trang nào ở chi nhánh đang chọn */
  | 'noAccessHere'
  /** Có quyền ở chi nhánh, chỉ thiếu quyền vào trang vừa mở */
  | 'page';

export interface BranchOption {
  value: string;
  label: string;
}

/** Các lựa chọn chi nhánh user được chuyển sang (giống menu chi nhánh trên header) */
export const buildBranchOptions = (
  branches: BranchSummary[] | undefined,
  canViewAllBranches: boolean | undefined
): BranchOption[] => [
  ...(ENABLE_ALL_BRANCHES_VIEW && canViewAllBranches ? [{ value: ALL_BRANCHES, label: 'Tất cả chi nhánh' }] : []),
  ...(branches ?? []).map((branch) => ({ value: branch.id, label: branch.name })),
];

interface ResolveReasonInput {
  isLoggedIn: boolean;
  currentSelection: string | null;
  branchOptionCount: number;
  homeRoute: string | null;
}

export const resolveForbiddenReason = ({
  isLoggedIn,
  currentSelection,
  branchOptionCount,
  homeRoute,
}: ResolveReasonInput): ForbiddenReason => {
  if (!isLoggedIn) return 'session';
  if (!currentSelection && branchOptionCount === 0) return 'noBranch';
  if (!homeRoute) return 'noAccessHere';
  return 'page';
};

/** Câu giải thích cho từng lý do */
export const getForbiddenMessage = (
  reason: ForbiddenReason,
  /** null khi chưa có chi nhánh đang chọn */
  branchLabel: string | null,
  canSwitchBranch: boolean
): string => {
  const switchHint = canSwitchBranch ? ' Hãy chọn chi nhánh khác để tiếp tục làm việc.' : '';

  switch (reason) {
    case 'session':
      return 'Phiên đăng nhập không còn hợp lệ. Vui lòng đăng nhập lại.';
    case 'noBranch':
      return 'Tài khoản của bạn chưa được phân công vào chi nhánh nào. Vui lòng liên hệ quản trị viên.';
    case 'noAccessHere':
      if (!branchLabel) return 'Bạn chưa chọn chi nhánh làm việc.' + switchHint;
      return (
        `Bạn chưa được cấp quyền nào tại "${branchLabel}".` +
        (canSwitchBranch ? switchHint : ' Vui lòng liên hệ quản trị viên để được cấp quyền.')
      );
    case 'page':
    default: {
      const pageHint = canSwitchBranch ? ' Bạn có thể về trang chủ hoặc chuyển sang chi nhánh khác.' : '';
      return branchLabel
        ? `Bạn không có quyền truy cập trang này tại "${branchLabel}".` + pageHint
        : 'Bạn không có quyền truy cập trang này.' + pageHint;
    }
  }
};
