import React, { useState, useMemo, useEffect, useRef } from "react";
import {
  Menu,
  MenuProps,
  Dropdown,
  Avatar,
  Space,
  Modal,
  Form,
  Input,
  message,
  Button,
  Drawer,
  Tooltip,
} from "antd";
import Icon, {
  SettingOutlined,
  TeamOutlined,
  DatabaseOutlined,
  AuditOutlined,
  UserOutlined,
  LogoutOutlined,
  KeyOutlined,
  DownOutlined,
  MenuOutlined,
  CloseOutlined,
} from "../common/Icon";
import { useTranslation } from "react-i18next";
import { Outlet, useNavigate, useLocation } from "react-router-dom";
import { authService, UserInfo } from "../../services/authService";
import { signalRService } from "../../services/signalRService";
import { NotificationBell } from "../Notification";
import { OfflineIndicator, ClearCacheButton } from "../common";
import { OFFLINE_ENABLED } from "../../config/features";
import WorkReminderModal, {
  LabTechManagerReminderModal,
  LabTechnicianReminderModal,
  QualityManagerReminderModal,
} from "../WorkReminderModal";
import { useWorkReminderPopup } from "../../hooks/useWorkReminderPopup";
import { useLabTechManagerReminderPopup } from "../../hooks/useLabTechManagerReminderPopup";
import { useLabTechnicianReminderPopup } from "../../hooks/useLabTechnicianReminderPopup";
import { useQualityManagerReminderPopup } from "../../hooks/useQualityManagerReminderPopup";
import {
  useSupporterStatus,
  clearSupporterCache,
} from "../../hooks/useSupporterStatus";
import { useBranchSwitch } from "../../hooks/useBranchSwitch";
import {
  branchSelectionFromUser,
  getBranchLabel,
} from "../../services/branchContext";
import BranchSwitcher from "./BranchSwitcher";
import "./MainLayout.css";
import {
  PATH_ROUTES,
  ROLES,
  getRoleDisplayName,
  STORAGE_KEYS,
} from "../../constants";
import { MENU_PERMISSION_MAP } from "../../constants/permissionMapping";
import { Helmet } from "react-helmet-async";
import {
  usePageTitle,
  usePageHeading,
  usePageCrumbs,
} from "../../hooks/usePageTitle";
import PageHeading from "./PageHeading";
import { useNavLayout } from "../../hooks/useNavLayout";
import { HeaderHeightContext } from "../../hooks/useHeaderHeight";

type MenuItem = Required<MenuProps>["items"][number];

// Extended menu item type with roles and permissions
interface MenuItemWithRoles {
  key: string;
  icon: React.ReactNode;
  label: React.ReactNode;
  onClick?: () => void;
  roles: string[];
  permissions?: string[]; // NEW: Optional permission-based access
  children?: MenuItemWithRoles[];
  supporterAllowed?: boolean; // If true, supporters can also access this menu item
  alwaysShow?: boolean; // If true, show to all authenticated users (for [Authorize]-only endpoints)
}

// Map routes to menu keys
const routeToKeyMap: Record<string, string> = {
  "/dashboard": "dashboard",
  "/quotations": "quotations",
  "/test-requests": "requests",
  "/tasks": "taskManagement",
  "/testing": "testManagement",
  "/quality-management": "qualityManagement",
  "/specimens": "specimens",
  "/tests": "tests",
  "/specimen-histories": "specimenHistories",
  "/test-results": "results",
  "/reports": "reports",
  "/ncr": "ncr",
  "/receipts": "receipts",
  "/sampling-tickets": "samplingTickets",
  "/statistics": "statistics",
  "/lab-report": "lab-report",
  "/supplementary-tasks": "supplementary-tasks",
  "/subcontractors": "subcontractors",
  "/master-data": "masterData",
  "/organizations": "organizations",
  "/audit-log": "auditLog",
  "/settings": "settings",
  "/employees": "employees",
  "/role-management": "roleManagement",
  "/branches": "branches",
};

const MainLayout: React.FC = () => {
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);
  const [openMenuKey, setOpenMenuKey] = useState<string | null>(null);
  const [isScrolled, setIsScrolled] = useState(false);
  const [userInfo, setUserInfo] = useState<UserInfo | null>(null);
  const [changePasswordVisible, setChangePasswordVisible] = useState(false);
  const [changePasswordLoading, setChangePasswordLoading] = useState(false);
  const [changePasswordForm] = Form.useForm();
  const { t } = useTranslation();
  const navigate = useNavigate();
  const location = useLocation();

  // Chi nhánh làm việc (đổi chi nhánh, đồng bộ giữa các tab, nâng cấp phiên cũ)
  const { switching: branchSwitching, selectBranch } = useBranchSwitch({
    userInfo,
    onUserRefreshed: setUserInfo,
  });

  // Dynamic page title
  const pageTitle = usePageTitle();
  const pageHeading = usePageHeading();
  const pageCrumbs = usePageCrumbs();

  // Kiểu menu (dọc/ngang) + responsive của menu dọc
  const {
    navMode,
    setNavMode,
    isMobile,
    showSidebar,
    collapsed: sidebarCollapsed,
    overlay: sidebarOverlay,
    toggleSidebar,
    closeOverlay: closeSidebarOverlay,
  } = useNavLayout();

  // Header height measurement for scroll background
  const headerRef = useRef<HTMLElement>(null);
  const [headerBgHeight, setHeaderBgHeight] = useState(88);

  useEffect(() => {
    const el = headerRef.current;
    if (!el) return;
    const update = () => {
      const top = parseFloat(getComputedStyle(el).top) || 0;
      setHeaderBgHeight(Math.ceil(top + el.offsetHeight));
    };
    update();
    const ro = new ResizeObserver(update);
    ro.observe(el);
    return () => ro.disconnect();
  }, []);

  // Work reminder popup for SampleReceiver
  const {
    open: workReminderOpen,
    tasks: workReminderTasks,
    closePopup: closeWorkReminder,
  } = useWorkReminderPopup();

  // Work reminder popup for Lab Technical Manager
  const {
    open: labTechReminderOpen,
    tasks: labTechReminderTasks,
    closePopup: closeLabTechReminder,
  } = useLabTechManagerReminderPopup();

  // Work reminder popup for Lab Technician (KTV)
  const {
    open: labTechnicianReminderOpen,
    tasks: labTechnicianReminderTasks,
    closePopup: closeLabTechnicianReminder,
  } = useLabTechnicianReminderPopup();

  // Work reminder popup for Quality Manager (QLCL)
  const {
    open: qualityManagerReminderOpen,
    tasks: qualityManagerReminderTasks,
    closePopup: closeQualityManagerReminder,
  } = useQualityManagerReminderPopup();

  // Check if current user is a supporter for any incomplete task
  const { isSupporter } = useSupporterStatus();

  // Close mobile menu on route change
  useEffect(() => {
    setMobileMenuOpen(false);
    closeSidebarOverlay();
  }, [location.pathname, closeSidebarOverlay]);

  // Esc đóng menu dọc đang nổi (màn vừa)
  useEffect(() => {
    if (!sidebarOverlay) return;
    const onKey = (e: KeyboardEvent) => {
      if (e.key === "Escape") closeSidebarOverlay();
    };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [sidebarOverlay, closeSidebarOverlay]);

  // Detect scroll to add shadow to header
  useEffect(() => {
    const handleScroll = () => {
      setIsScrolled(window.scrollY > 10);
    };
    window.addEventListener("scroll", handleScroll);
    return () => window.removeEventListener("scroll", handleScroll);
  }, []);

  // Load user info from localStorage
  useEffect(() => {
    const storedUser = localStorage.getItem(STORAGE_KEYS.USER_INFO);
    if (storedUser) {
      try {
        setUserInfo(JSON.parse(storedUser));
      } catch {
        // Ignore parsing errors
      }
    }
  }, []);

  // Connect to SignalR when user is authenticated
  useEffect(() => {
    if (userInfo) {
      signalRService.connect();
    }

    return () => {
      signalRService.disconnect();
    };
  }, [userInfo]);

  // Force logout when external temporary account expires mid-session
  useEffect(() => {
    const unsubscribe = signalRService.onAccountExpired(() => {
      let logoutCalled = false;
      const doLogout = () => {
        if (logoutCalled) return;
        logoutCalled = true;
        authService.logout();
      };
      // Auto-logout after 8 seconds if user doesn't click OK
      const autoTimer = setTimeout(() => {
        Modal.destroyAll();
        doLogout();
      }, 8000);
      Modal.error({
        title: "Tài khoản tạm thời hết hiệu lực",
        content:
          "Tài khoản tạm thời của bạn đã hết hiệu lực. Bạn sẽ được đăng xuất khỏi hệ thống.",
        okText: "Đăng xuất",
        centered: true,
        onOk: () => {
          clearTimeout(autoTimer);
          doLogout();
        },
        afterClose: () => clearTimeout(autoTimer),
      });
    });
    return () => {
      unsubscribe();
    };
  }, []);

  // Handle logout
  const handleLogout = () => {
    Modal.confirm({
      title: "Xác nhận đăng xuất",
      content: "Bạn có chắc chắn muốn đăng xuất khỏi hệ thống?",
      okText: "Đăng xuất",
      cancelText: "Hủy",
      okButtonProps: { danger: true },
      centered: true,
      onOk: async () => {
        clearSupporterCache(); // Clear supporter cache on logout
        await authService.logout();
      },
    });
  };

  // Handle change password
  const handleChangePassword = async (values: {
    currentPassword: string;
    newPassword: string;
  }) => {
    setChangePasswordLoading(true);
    try {
      await authService.changePassword(values);
      message.success("Đổi mật khẩu thành công!");
      setChangePasswordVisible(false);
      changePasswordForm.resetFields();
    } catch (error: any) {
      const errorMessage =
        error.response?.data?.message ||
        "Đổi mật khẩu thất bại. Vui lòng thử lại.";
      message.error(errorMessage);
    } finally {
      setChangePasswordLoading(false);
    }
  };

  // Get user display name
  const getUserDisplayName = () => {
    if (userInfo?.fullName) return userInfo.fullName;
    if (userInfo?.name || userInfo?.surname)
      return `${userInfo.surname || ""} ${userInfo.name || ""}`.trim();
    return userInfo?.userName || "User";
  };

  // Get user role display
  const getUserRole = () => {
    if (userInfo?.roles && userInfo.roles.length > 0) {
      return getRoleDisplayName(userInfo.roles[0]);
    }
    return "";
  };

  // Get avatar letter
  const getAvatarLetter = () => {
    const name = getUserDisplayName();
    return name.charAt(0).toUpperCase();
  };

  // Determine selected key based on current path
  const selectedKey = useMemo(() => {
    const pathname = location.pathname;

    // Check exact match first
    if (routeToKeyMap[pathname]) {
      return routeToKeyMap[pathname];
    }

    // Check prefix match for nested routes (e.g., /test-request/123)
    // Sort routes by length (longest first) to avoid matching shorter prefixes
    const sortedRoutes = Object.keys(routeToKeyMap).sort(
      (a, b) => b.length - a.length
    );
    for (const route of sortedRoutes) {
      if (pathname.startsWith(route + "/") || pathname === route) {
        return routeToKeyMap[route];
      }
    }

    // Default to dashboard
    return "dashboard";
  }, [location.pathname]);

  // Helper to create label with tooltip
  const menuLabel = (text: string) => <span title={text}>{text}</span>;

  // All roles shorthand
  const ALL_ROLES = [
    ROLES.ADMIN,
    ROLES.QUALITY_MANAGER,
    ROLES.LAB_TECHNICAL_MANAGER,
    ROLES.SAMPLE_RECEIVER,
    ROLES.LAB_TECHNICIAN,
    ROLES.ACCOUNTANT,
  ];

  // Menu items configuration with roles
  const allMenuItems: MenuItemWithRoles[] = [
    {
      key: "overview",
      icon: <Icon name="layout-wtf" />,
      label: menuLabel(t("menu.overview")),
      roles: ALL_ROLES,
      children: [
        {
          key: "dashboard",
          icon: <Icon name="layout-wtf" />,
          label: menuLabel(t("menu.dashboard")),
          onClick: () => navigate(PATH_ROUTES.dashboard),
          roles: [
            ROLES.ADMIN,
            ROLES.QUALITY_MANAGER,
            ROLES.LAB_TECHNICAL_MANAGER,
          ],
        },
        {
          key: "statistics",
          icon: <Icon name="bar-chart-line" />,
          label: menuLabel(t("menu.statistics")),
          onClick: () => navigate(PATH_ROUTES.statistics),
          roles: [ROLES.ADMIN, ROLES.QUALITY_MANAGER],
        },
        {
          key: "lab-report",
          icon: <Icon name="clipboard-data" />,
          label: menuLabel("Báo cáo phòng Lab"),
          onClick: () => navigate(PATH_ROUTES.labReport),
          roles: [ROLES.ADMIN, ROLES.QUALITY_MANAGER, ROLES.LAB_TECHNICAL_MANAGER],
        },
        {
          key: "supplementary-tasks",
          icon: <Icon name="check2-square" />,
          label: menuLabel("Công việc bổ sung"),
          onClick: () => navigate(PATH_ROUTES.supplementaryTasks),
          roles: ALL_ROLES,
        },
      ],
    },
    {
      key: "lab",
      icon: <Icon name="flask-florence" />,
      label: menuLabel(t("menu.labOperations")),
      roles: [...ALL_ROLES, ROLES.ACCOUNTANT],
      children: [
        {
          key: "quotations",
          icon: <Icon name="currency-dollar" />,
          label: menuLabel("Báo giá"),
          onClick: () => navigate(PATH_ROUTES.quotations.index),
          roles: [...ALL_ROLES, ROLES.ACCOUNTANT],
        },
        {
          key: "receipts",
          icon: <Icon name="journal-text" />,
          label: menuLabel("Quản lý phiếu thu"),
          onClick: () => navigate(PATH_ROUTES.receipts.index),
          roles: [ROLES.ADMIN, ROLES.ACCOUNTANT],
        },
        {
          key: "requests",
          icon: <Icon name="file-earmark-text" />,
          label: menuLabel(t("menu.requests")),
          onClick: () => navigate(PATH_ROUTES.testRequests.index),
          roles: [ROLES.ADMIN, ROLES.QUALITY_MANAGER, ROLES.SAMPLE_RECEIVER],
        },
        {
          key: "samplingTickets",
          icon: <Icon name="geo-alt" />,
          label: menuLabel("Quản lý lấy mẫu"),
          onClick: () => navigate(PATH_ROUTES.samplingTickets.index),
          roles: [ROLES.ADMIN, ROLES.QUALITY_MANAGER, ROLES.SAMPLE_RECEIVER],
        },
        {
          key: "taskManagement",
          icon: <Icon name="check2-square" />,
          label: menuLabel("Quản lý công việc"),
          onClick: () => navigate(PATH_ROUTES.tasks.index),
          roles: [ROLES.ADMIN, ROLES.LAB_TECHNICAL_MANAGER],
          supporterAllowed: true, // Người hỗ trợ có quyền truy cập
        },
        {
          key: "testManagement",
          icon: <Icon name="flask-florence" />,
          label: menuLabel("Quản lý thử nghiệm"),
          onClick: () => navigate(PATH_ROUTES.testing.index),
          roles: [
            ROLES.ADMIN,
            ROLES.LAB_TECHNICAL_MANAGER,
            ROLES.LAB_TECHNICIAN,
          ],
          supporterAllowed: true, // Người hỗ trợ có quyền truy cập
        },
        {
          key: "qualityManagement",
          icon: <Icon name="shield-check" />,
          label: menuLabel("Quản lý chất lượng"),
          onClick: () => navigate(PATH_ROUTES.qualityManagement.index),
          roles: [ROLES.ADMIN, ROLES.QUALITY_MANAGER],
        },
        {
          key: "specimens",
          icon: <Icon name="droplet-half" />,
          label: menuLabel(t("menu.specimens")),
          onClick: () => navigate(PATH_ROUTES.specimens.index),
          roles: [
            ROLES.ADMIN,
            ROLES.QUALITY_MANAGER,
            ROLES.LAB_TECHNICAL_MANAGER,
            ROLES.LAB_TECHNICIAN,
          ],
        },
        {
          key: "specimenHistories",
          icon: <Icon name="clock" />,
          label: menuLabel("Lịch sử lưu mẫu"),
          onClick: () => navigate(PATH_ROUTES.specimenHistories.index),
          roles: [ROLES.ADMIN, ROLES.QUALITY_MANAGER],
        },
        {
          key: "ncr",
          icon: <Icon name="exclamation-diamond" />,
          label: menuLabel("Báo cáo NCR"),
          onClick: () => navigate(PATH_ROUTES.ncr),
          roles: [ROLES.ADMIN, ROLES.QUALITY_MANAGER],
        },
      ],
    },
    {
      key: "management",
      icon: <Icon name="ui-checks-grid" />,
      label: menuLabel(t("menu.management")),
      roles: [ROLES.ADMIN],
      children: [
        {
          key: "subcontractors",
          icon: <TeamOutlined />,
          label: menuLabel(t("menu.subcontractors")),
          onClick: () => navigate(PATH_ROUTES.subcontractors),
          roles: [ROLES.ADMIN, ROLES.QUALITY_MANAGER],
        },
        {
          key: "masterData",
          icon: <DatabaseOutlined />,
          label: menuLabel(t("menu.masterData")),
          onClick: () => navigate(PATH_ROUTES.masterData),
          roles: [ROLES.ADMIN, ROLES.QUALITY_MANAGER],
        },
        {
          key: "organizations",
          icon: <Icon name="building" />,
          label: menuLabel("Cơ sở/Doanh nghiệp"),
          onClick: () => navigate(PATH_ROUTES.organizations.index),
          roles: [ROLES.ADMIN, ROLES.QUALITY_MANAGER],
        },
        {
          key: "auditLog",
          icon: <AuditOutlined />,
          label: menuLabel(t("menu.auditLog")),
          onClick: () => navigate(PATH_ROUTES.auditLog),
          roles: [ROLES.ADMIN, ROLES.QUALITY_MANAGER],
        },
      ],
    },
    {
      key: "admin",
      icon: <Icon name="database" />,
      label: menuLabel(t("menu.administration")),
      roles: ALL_ROLES,
      children: [
        {
          key: "employees",
          icon: <TeamOutlined />,
          label: menuLabel(t("menu.employees")),
          onClick: () => navigate(PATH_ROUTES.employees.index),
          roles: [ROLES.ADMIN],
        },
        {
          key: "roleManagement",
          icon: <Icon name="shield-check" />,
          label: menuLabel("Quản lý phân quyền"),
          onClick: () => navigate(PATH_ROUTES.roleManagement.index),
          roles: [ROLES.ADMIN],
        },
        {
          key: "branches",
          icon: <Icon name="building" />,
          label: menuLabel("Quản lý chi nhánh"),
          onClick: () => navigate(PATH_ROUTES.branches),
          roles: [ROLES.ADMIN],
        },
        {
          key: "settings",
          icon: <SettingOutlined />,
          label: menuLabel(t("menu.settings")),
          onClick: () => navigate(PATH_ROUTES.settings),
          roles: ALL_ROLES,
        },
      ],
    },
  ];

  // Build header menu groups with filtered children
  const headerMenuGroups = useMemo(() => {
    const userRoles = userInfo?.roles || [];

    return allMenuItems
      .map((group) => {
        // Filter children based on user roles and permissions
        const filteredChildren = (group.children || []).filter((child) => {
          // alwaysShow: visible to all authenticated users
          if (child.alwaysShow && userInfo) return true;
          // Check role-based access
          const hasRoleAccess = child.roles.some((role) =>
            userRoles.includes(role)
          );
          // Check supporter access
          const hasSupporterAccess = child.supporterAllowed && isSupporter;
          // Check permission-based access
          const childPermissions = MENU_PERMISSION_MAP[child.key as keyof typeof MENU_PERMISSION_MAP];
          const hasPermissionAccess = childPermissions
            ? authService.hasAnyPermission([...childPermissions])
            : false;

          return hasRoleAccess || hasSupporterAccess || hasPermissionAccess;
        });

        // Group is accessible if it has at least one accessible child
        if (filteredChildren.length === 0) return null;

        return {
          ...group,
          children: filteredChildren,
        };
      })
      .filter(Boolean) as MenuItemWithRoles[];
  }, [userInfo, isSupporter]);

  // Check if a group has selected child
  const isGroupActive = (group: MenuItemWithRoles) => {
    return group.children?.some((child) => child.key === selectedKey) || false;
  };

  // Menu dọc (sidebar + ngăn kéo mobile): nhóm = tiêu đề overline, mục con = dòng có ô icon
  const sidebarMenuItems: MenuItem[] = useMemo(
    () =>
      headerMenuGroups.map((group) => ({
        type: "group" as const,
        key: group.key,
        label: group.label,
        children: (group.children || []).map((item) => ({
          key: item.key,
          icon: item.icon,
          label: item.label,
          onClick: item.onClick,
        })),
      })),
    [headerMenuGroups]
  );

  // Nhóm chứa trang hiện tại (hiện trên header khi dùng menu dọc)

  const sidebarLogo = (showText: boolean) => (
    <div className="sidebar-logo">
      <div className="sidebar-logo-icon">
        <Icon name="flask-florence" />
      </div>
      {showText && (
        <div className="sidebar-logo-text">
          <span className="sidebar-logo-title">StarLab</span>
          <span className="sidebar-logo-subtitle">{t("common.subName")}</span>
        </div>
      )}
    </div>
  );

  const sidebarMenu = (inlineCollapsed: boolean) => (
    <nav className="sidebar-menu-wrapper" aria-label="Menu chính">
      <Menu
        mode="inline"
        inlineCollapsed={inlineCollapsed}
        selectedKeys={[selectedKey]}
        items={sidebarMenuItems}
      />
    </nav>
  );

  // Mobile sidebar content component
  const mobileSidebarContent = (
    <>
      {sidebarLogo(true)}
      {sidebarMenu(false)}
    </>
  );

  return (
    <div className={`main-layout nav-${navMode}`}>
      <Helmet>
        <title>{pageTitle}</title>
      </Helmet>
      {/* Mobile Drawer */}
      <Drawer
        placement="left"
        open={mobileMenuOpen}
        onClose={() => setMobileMenuOpen(false)}
        width={260}
        className="mobile-menu-drawer"
        styles={{
          body: { padding: 0, background: "var(--bg-card)" },
          header: { display: "none" },
        }}
        closeIcon={<CloseOutlined style={{ color: "var(--text-muted)" }} />}
      >
        <div className="mobile-sidebar">{mobileSidebarContent}</div>
      </Drawer>

      {/* Menu dọc: màn rộng mở đủ / thu gọn; màn vừa là dải icon, mở ra thì nổi đè */}
      {showSidebar && sidebarOverlay && (
        <div className="main-sidebar-backdrop" onClick={closeSidebarOverlay} />
      )}
      {showSidebar && (
        <aside
          className={`main-sidebar${sidebarCollapsed ? " collapsed" : ""}${
            sidebarOverlay ? " overlay" : ""
          }`}
        >
          <div className="sidebar-head">
            {sidebarLogo(!sidebarCollapsed)}
            <Tooltip
              title={sidebarCollapsed ? "Mở rộng menu" : "Thu gọn menu"}
              placement="right"
            >
              <Button
                type="text"
                className="sidebar-toggle-btn"
                aria-label={sidebarCollapsed ? "Mở rộng menu" : "Thu gọn menu"}
                aria-expanded={!sidebarCollapsed}
                icon={
                  <Icon
                    name={
                      sidebarCollapsed ? "layout-sidebar" : "layout-sidebar-inset"
                    }
                  />
                }
                onClick={toggleSidebar}
              />
            </Tooltip>
          </div>
          {sidebarMenu(sidebarCollapsed)}
        </aside>
      )}

      {/* Main Content Area */}
      <div className="main-content-wrapper">
        {/* Header background strip - full width white when scrolled */}
        {isScrolled && <div className="header-scroll-bg" style={{ height: headerBgHeight }} />}

        {/* Header */}
        <header ref={headerRef} className={`main-header ${isScrolled ? "scrolled" : ""}`}>
          <div className="header-left">
            {/* Mobile menu button - visible only on mobile via CSS */}
            <Button
              type="text"
              icon={<MenuOutlined style={{ fontSize: 20 }} />}
              onClick={() => setMobileMenuOpen(true)}
              className="mobile-menu-btn"
            />
            {/* Logo */}
            <div className="header-logo">
              <div className="header-logo-icon">
                <Icon name="flask-florence" />
              </div>
              <div className="header-logo-text">
                <span className="header-logo-title">StarLab</span>
                <span className="header-logo-subtitle">
                  {t("common.subName")}
                </span>
              </div>
            </div>
          </div>

          {/* Menu dọc: header hiện breadcrumb + tên trang thay cho menu */}
          {showSidebar && pageHeading && (
            <PageHeading
              className="header-page-heading"
              heading={pageHeading}
              crumbs={pageCrumbs}
            />
          )}

          {/* Header Navigation Menu - Desktop only */}
          {navMode === "top" && (
          <nav className="header-nav">
            {headerMenuGroups.map((group) => (
              <Dropdown
                key={group.key}
                open={openMenuKey === group.key}
                onOpenChange={(open) => {
                  if (!open) setOpenMenuKey(null);
                }}
                dropdownRender={() => (
                  <div
                    className="header-menu-dropdown"
                    onMouseLeave={() => setOpenMenuKey(null)}
                  >
                    {group.children?.map((item) => (
                      <div
                        key={item.key}
                        className={`menu-dropdown-item ${
                          selectedKey === item.key ? "selected" : ""
                        }`}
                        onClick={() => {
                          item.onClick?.();
                          setOpenMenuKey(null);
                        }}
                      >
                        {item.icon}
                        <span>{item.label}</span>
                      </div>
                    ))}
                  </div>
                )}
              >
                <div
                  className={`header-nav-item ${
                    isGroupActive(group) ? "active" : ""
                  }`}
                  onMouseEnter={() => setOpenMenuKey(group.key)}
                >
                  {group.icon}
                  <span>{group.label}</span>
                  <DownOutlined className="nav-arrow" />
                </div>
              </Dropdown>
            ))}
          </nav>
          )}

          <div className="header-right">
            {userInfo && (
              <BranchSwitcher
                branches={userInfo.branches ?? []}
                canViewAll={!!userInfo.canViewAllBranches}
                value={branchSelectionFromUser(userInfo)}
                label={getBranchLabel(userInfo)}
                switching={branchSwitching}
                onSelect={selectBranch}
              />
            )}
            {/* Offline tạm tắt → ẩn trạng thái mạng/đồng bộ + nút xoá cache */}
            {OFFLINE_ENABLED && <OfflineIndicator />}
            {OFFLINE_ENABLED && <ClearCacheButton />}
            <NotificationBell />
            <Dropdown
              menu={{
                items: [
                  {
                    key: "user-info",
                    label: (
                      <div className="user-dropdown-header">
                        <div className="user-dropdown-name">
                          {getUserDisplayName()}
                        </div>
                        <div className="user-dropdown-email">
                          {userInfo?.email}
                        </div>
                        {getUserRole() && (
                          <div className="user-dropdown-role">
                            {getUserRole()}
                          </div>
                        )}
                      </div>
                    ),
                    disabled: true,
                  },
                  { type: "divider" },
                  // Màn hẹp luôn dùng ngăn kéo → không cần đổi kiểu menu
                  ...(isMobile
                    ? []
                    : [
                        {
                          key: "nav-mode",
                          icon: (
                            <Icon
                              name={
                                navMode === "side"
                                  ? "segmented-nav"
                                  : "layout-sidebar"
                              }
                            />
                          ),
                          label:
                            navMode === "side"
                              ? "Menu ngang"
                              : "Menu dọc",
                          onClick: () =>
                            setNavMode(navMode === "side" ? "top" : "side"),
                        },
                      ]),
                  {
                    key: "change-password",
                    icon: <KeyOutlined />,
                    label: "Đổi mật khẩu",
                    onClick: () => setChangePasswordVisible(true),
                  },
                  {
                    key: "settings",
                    icon: <SettingOutlined />,
                    label: "Cài đặt",
                    onClick: () => navigate(PATH_ROUTES.settings),
                  },
                  { type: "divider" },
                  {
                    key: "logout",
                    icon: <LogoutOutlined />,
                    label: "Đăng xuất",
                    danger: true,
                    onClick: handleLogout,
                  },
                ],
              }}
              trigger={["click"]}
              placement="bottomRight"
            >
              <div className="user-dropdown-trigger">
                <Avatar
                  size={32}
                  icon={<UserOutlined />}
                  className="user-avatar"
                >
                  {getAvatarLetter()}
                </Avatar>
                <div className="user-info-text">
                  <span className="user-name">{getUserDisplayName()}</span>
                  {getUserRole() && (
                    <span className="user-role">{getUserRole()}</span>
                  )}
                </div>
                <DownOutlined className="dropdown-arrow" />
              </div>
            </Dropdown>
          </div>
        </header>

        {/* Page Content */}
        {/* Menu ngang / điện thoại: tên trang nằm trên nội dung */}
        {!showSidebar && pageHeading && (
          <PageHeading
            className="content-page-heading"
            heading={pageHeading}
            crumbs={pageCrumbs}
          />
        )}

        <main className="main-content">
          <HeaderHeightContext.Provider value={headerBgHeight}>
            <Outlet />
          </HeaderHeightContext.Provider>
        </main>

        {/* Change Password Modal */}
        <Modal
          title="Đổi mật khẩu"
          open={changePasswordVisible}
          onCancel={() => {
            setChangePasswordVisible(false);
            changePasswordForm.resetFields();
          }}
          footer={null}
          destroyOnClose
          centered
          className="change-password-modal"
        >
          <Form
            form={changePasswordForm}
            layout="vertical"
            onFinish={handleChangePassword}
          >
            <Form.Item
              name="currentPassword"
              label="Mật khẩu hiện tại"
              rules={[
                { required: true, message: "Vui lòng nhập mật khẩu hiện tại" },
              ]}
            >
              <Input.Password placeholder="Nhập mật khẩu hiện tại" />
            </Form.Item>
            <Form.Item
              name="newPassword"
              label="Mật khẩu mới"
              rules={[
                { required: true, message: "Vui lòng nhập mật khẩu mới" },
                { min: 6, message: "Mật khẩu phải có ít nhất 6 ký tự" },
              ]}
            >
              <Input.Password placeholder="Nhập mật khẩu mới" />
            </Form.Item>
            <Form.Item
              name="confirmPassword"
              label="Xác nhận mật khẩu mới"
              dependencies={["newPassword"]}
              rules={[
                { required: true, message: "Vui lòng xác nhận mật khẩu mới" },
                ({ getFieldValue }) => ({
                  validator(_, value) {
                    if (!value || getFieldValue("newPassword") === value) {
                      return Promise.resolve();
                    }
                    return Promise.reject(
                      new Error("Mật khẩu xác nhận không khớp")
                    );
                  },
                }),
              ]}
            >
              <Input.Password placeholder="Nhập lại mật khẩu mới" />
            </Form.Item>
            <Form.Item style={{ marginBottom: 0, textAlign: "right" }}>
              <Space>
                <Button
                  onClick={() => {
                    setChangePasswordVisible(false);
                    changePasswordForm.resetFields();
                  }}
                >
                  Hủy
                </Button>
                <Button
                  type="primary"
                  htmlType="submit"
                  loading={changePasswordLoading}
                >
                  Đổi mật khẩu
                </Button>
              </Space>
            </Form.Item>
          </Form>
        </Modal>

        {/* Work Reminder Modal for SampleReceiver */}
        <WorkReminderModal
          open={workReminderOpen}
          tasks={workReminderTasks}
          onClose={closeWorkReminder}
        />

        {/* Work Reminder Modal for Lab Technical Manager */}
        <LabTechManagerReminderModal
          open={labTechReminderOpen}
          tasks={labTechReminderTasks}
          onClose={closeLabTechReminder}
        />

        {/* Work Reminder Modal for Lab Technician (KTV) */}
        <LabTechnicianReminderModal
          open={labTechnicianReminderOpen}
          tasks={labTechnicianReminderTasks}
          onClose={closeLabTechnicianReminder}
        />

        {/* Work Reminder Modal for Quality Manager (QLCL) */}
        <QualityManagerReminderModal
          open={qualityManagerReminderOpen}
          tasks={qualityManagerReminderTasks}
          onClose={closeQualityManagerReminder}
        />
      </div>
    </div>
  );
};

export default MainLayout;
