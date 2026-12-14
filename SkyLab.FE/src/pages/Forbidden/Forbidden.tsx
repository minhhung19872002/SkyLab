import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { getDefaultRouteForUser, hasAnyAccessAtCurrentBranch } from '../../constants/permissions';
import { authService, type UserInfo } from '../../services/authService';
import { branchSelectionFromUser, getBranchLabel } from '../../services/branchContext';
import { useBranchSwitch } from '../../hooks/useBranchSwitch';
import { useUserInfoRefresh } from '../../hooks/useUserInfoRefresh';
import ForbiddenView from './Forbidden/ForbiddenView';
import { buildBranchOptions, getForbiddenMessage, resolveForbiddenReason } from './Forbidden/utils';

/**
 * Trang 403. Quyền tính theo chi nhánh nên ngoài báo lỗi còn cho chuyển sang chi nhánh khác
 * thay vì bắt đăng xuất (trang này nằm ngoài MainLayout nên không có ô chọn chi nhánh ở header).
 */
const Forbidden: React.FC = () => {
  const navigate = useNavigate();
  const [userInfo, setUserInfo] = useState<UserInfo | null>(() => authService.getUserInfo());
  const { switching, selectBranch } = useBranchSwitch({ userInfo, onUserRefreshed: setUserInfo });
  // Đang ở 403 mà admin vừa gán quyền → F5 / quay lại tab là có nút về trang chủ, không phải đăng nhập lại
  useUserInfoRefresh();

  const isLoggedIn = authService.isAuthenticated() && !!userInfo;
  const currentSelection = branchSelectionFromUser(userInfo);
  const branchOptions = isLoggedIn
    ? buildBranchOptions(userInfo?.branches, userInfo?.canViewAllBranches)
    : [];
  const otherBranches = branchOptions.filter((option) => option.value !== currentSelection);
  const homeRoute =
    isLoggedIn && hasAnyAccessAtCurrentBranch(userInfo?.roles ?? [], userInfo?.permissions ?? [])
      ? getDefaultRouteForUser(userInfo?.roles ?? [])
      : null;

  const reason = resolveForbiddenReason({
    isLoggedIn,
    currentSelection,
    branchOptionCount: branchOptions.length,
    homeRoute,
  });

  const handleGoHome = () => {
    if (homeRoute) navigate(homeRoute, { replace: true });
  };

  return (
    <ForbiddenView
      reason={reason}
      message={getForbiddenMessage(
        reason,
        currentSelection ? getBranchLabel(userInfo) : null,
        otherBranches.length > 0
      )}
      canGoHome={!!homeRoute}
      otherBranches={otherBranches}
      switching={switching}
      onGoHome={handleGoHome}
      onSelectBranch={selectBranch}
      onLogout={authService.logout}
    />
  );
};

export default Forbidden;
