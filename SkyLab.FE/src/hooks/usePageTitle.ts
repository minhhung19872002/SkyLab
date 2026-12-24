import React, {
  createContext,
  useContext,
  useEffect,
  useMemo,
  useState,
} from "react";
import { matchPath, useLocation } from "react-router-dom";

export const APP_NAME = "SkyLab";

type PageTitleRoute = {
  path: string;
  title: string;
  end?: boolean;
};

type PageTitleOverrideContextValue = {
  pageTitleOverride: string;
  setPageTitleOverride: (title: string) => void;
  clearPageTitleOverride: () => void;
};

const ROUTE_TITLES: PageTitleRoute[] = [
  { path: "/dashboard", title: "Tổng quan", end: false },
  { path: "/quotations/create", title: "Tạo báo giá" },
  { path: "/quotations/duplicate/:id", title: "Nhân bản báo giá" },
  { path: "/quotations/edit/:id", title: "Sửa báo giá" },
  { path: "/quotations/view/:id", title: "Xem báo giá" },
  { path: "/quotations", title: "Báo giá", end: false },
  { path: "/test-requests/create", title: "Tạo mới phiếu thử nghiệm" },
  { path: "/test-requests/edit/:id", title: "Sửa phiếu yêu cầu" },
  { path: "/test-requests/:id", title: "Chi tiết phiếu yêu cầu" },
  { path: "/test-requests", title: "Phiếu yêu cầu thử nghiệm", end: false },
  { path: "/specimens/create", title: "Tạo mẫu" },
  { path: "/specimens/edit/:id", title: "Sửa mẫu" },
  { path: "/specimens/:id", title: "Chi tiết mẫu" },
  { path: "/specimens", title: "Quản lý mẫu", end: false },
  { path: "/tests/create", title: "Tạo thử nghiệm" },
  { path: "/tests/edit/:id", title: "Sửa thử nghiệm" },
  { path: "/tests/:id", title: "Chi tiết thử nghiệm" },
  { path: "/tests", title: "Thử nghiệm", end: false },
  { path: "/test-results/create", title: "Tạo kết quả" },
  { path: "/test-results/edit/:id", title: "Sửa kết quả" },
  { path: "/test-results/:id", title: "Chi tiết kết quả" },
  { path: "/test-results", title: "Kết quả thử nghiệm", end: false },
  { path: "/specimen-histories/create", title: "Tạo lịch sử mẫu" },
  { path: "/specimen-histories/edit/:id", title: "Sửa lịch sử mẫu" },
  { path: "/specimen-histories/:id", title: "Chi tiết lịch sử mẫu" },
  { path: "/specimen-histories", title: "Lịch sử mẫu", end: false },
  { path: "/tasks/:id", title: "Chi tiết công việc" },
  { path: "/tasks", title: "Quản lý công việc", end: false },
  { path: "/testing/:id", title: "Chi tiết thử nghiệm" },
  { path: "/testing", title: "Quản lý thử nghiệm", end: false },
  { path: "/quality-management/:id", title: "Chi tiết quản lý báo cáo kết quả" },
  { path: "/quality-management", title: "Quản lý báo cáo kết quả", end: false },
  { path: "/reports", title: "Báo cáo", end: false },
  { path: "/statistics", title: "Thống kê", end: false },
  { path: "/lab-report", title: "Báo cáo phòng Lab", end: false },
  { path: "/supplementary-tasks", title: "Công việc bổ sung", end: false },
  { path: "/ncr", title: "Báo cáo NCR", end: false },
  { path: "/sampling-tickets/create", title: "Tạo phiếu lấy mẫu" },
  { path: "/sampling-tickets/:id/edit", title: "Sửa phiếu lấy mẫu" },
  { path: "/sampling-tickets/:id/sampling", title: "Nhập lấy mẫu" },
  { path: "/sampling-tickets/:id", title: "Phiếu lấy mẫu" },
  { path: "/sampling-tickets", title: "Quản lý lấy mẫu", end: false },
  { path: "/receipts/:id", title: "Chi tiết phiếu thu" },
  { path: "/receipts", title: "Phiếu thu", end: false },
  { path: "/subcontractors", title: "Nhà thầu phụ", end: false },
  { path: "/master-data", title: "Ngân hàng dữ liệu", end: false },
  { path: "/organizations/:id", title: "Chi tiết Cơ sở / Doanh nghiệp" },
  { path: "/organizations", title: "Cơ sở / Doanh nghiệp", end: false },
  { path: "/audit-log", title: "Lịch sử thay đổi", end: false },
  { path: "/employees/:id", title: "Chi tiết nhân viên" },
  { path: "/employees", title: "Nhân viên", end: false },
  { path: "/role-management/:id", title: "Chi tiết nhóm quyền" },
  { path: "/role-management", title: "Phân quyền", end: false },
  { path: "/branches", title: "Quản lý chi nhánh", end: false },
  { path: "/settings", title: "Cài đặt", end: false },
  { path: "/login", title: "Đăng nhập" },
];

const PageTitleOverrideContext =
  createContext<PageTitleOverrideContextValue | null>(null);

export const PageTitleProvider: React.FC<{ children: React.ReactNode }> = ({
  children,
}) => {
  const [pageTitleOverride, setPageTitleOverrideState] = useState("");

  const value = useMemo<PageTitleOverrideContextValue>(
    () => ({
      pageTitleOverride,
      setPageTitleOverride: (title: string) =>
        setPageTitleOverrideState(title.trim()),
      clearPageTitleOverride: () => setPageTitleOverrideState(""),
    }),
    [pageTitleOverride],
  );

  return React.createElement(
    PageTitleOverrideContext.Provider,
    { value },
    children,
  );
};

function usePageTitleContext(): PageTitleOverrideContextValue {
  const context = useContext(PageTitleOverrideContext);

  if (!context) {
    throw new Error("usePageTitle must be used within a PageTitleProvider");
  }

  return context;
}

export function getTitleForPath(pathname: string): string {
  for (const route of ROUTE_TITLES) {
    const matched = matchPath(
      { path: route.path, end: route.end ?? true },
      pathname,
    );

    if (matched) {
      return route.title;
    }
  }

  return "";
}

/** Tên trang hiện tại, không kèm tên ứng dụng ("" nếu route chưa khai báo) */
export const usePageHeading = (): string => {
  const { pathname } = useLocation();
  const { pageTitleOverride } = usePageTitleContext();

  return useMemo(
    () => pageTitleOverride || getTitleForPath(pathname),
    [pageTitleOverride, pathname],
  );
};

export type PageCrumb = { title: string; path: string };

/** Mục cha cho breadcrumb: trang danh sách của route con (/quotations/edit/1 → /quotations) */
export function getParentCrumb(pathname: string): PageCrumb | null {
  const [first, ...rest] = pathname.split("/").filter(Boolean);
  if (!first || rest.length === 0) return null;
  const path = `/${first}`;
  const title = getTitleForPath(path);
  return title ? { title, path } : null;
}

/** Breadcrumb trước tên trang: Trang chủ › (trang danh sách cha) */
export const usePageCrumbs = (): PageCrumb[] => {
  const { pathname } = useLocation();
  return useMemo(() => {
    const parent = getParentCrumb(pathname);
    const home: PageCrumb = { title: "Trang chủ", path: "/" };
    return parent ? [home, parent] : [home];
  }, [pathname]);
};

export const usePageTitle = (): string => {
  const heading = usePageHeading();
  return heading ? `${heading} - ${APP_NAME}` : APP_NAME;
};

export const usePageTitleOverride = (title?: string | null): void => {
  const { setPageTitleOverride, clearPageTitleOverride } = usePageTitleContext();

  useEffect(() => {
    const normalizedTitle = title?.trim();

    if (normalizedTitle) {
      setPageTitleOverride(normalizedTitle);
    } else {
      clearPageTitleOverride();
    }

    return () => {
      clearPageTitleOverride();
    };
  }, [clearPageTitleOverride, setPageTitleOverride, title]);
};

export default usePageTitle;
