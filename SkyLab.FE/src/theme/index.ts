import type { ThemeConfig } from 'antd';

/**
 * Ant Design theme.
 *
 * Màu: bảng màu cũ của app (xanh #096DD9, nền #F0F2F5, thẻ trắng) — BA chốt dùng lại
 * màu cũ (09/12/2026). Kích thước / bo góc / menu giữ theo bố cục mới (sidebar dọc).
 * Mã màu ở đây phải khớp `src/styles/variables.css` và `src/styles/tokens.css`.
 */
export const colors = {
  primary: '#096DD9',
  primaryLight: '#1890FF',
  primaryBg: '#E6F7FF',

  white: '#FFFFFF',
  bgPage: '#F0F2F5',
  bgCard: '#FFFFFF',
  border: '#D9D9D9',
  borderLight: '#F0F0F0',

  textPrimary: 'rgba(0, 0, 0, 0.85)',
  textSecondary: '#595959',
  textMuted: '#8C8C8C',

  success: '#389E0D',
  error: '#CF1322',
  warning: '#D46B08',
};

export const typography = {
  fontFamily: "'Inter', 'Inter Variable', system-ui, -apple-system, 'Segoe UI', sans-serif",
  fontFamilyCode: "'JetBrains Mono', 'JetBrains Mono Variable', ui-monospace, Consolas, monospace",
};

export const radius = {
  sm: 8,
  md: 8,
  lg: 12,
  xl: 12,
  pill: 999,
};

export const shadows = {
  card: '0px 2px 8px rgba(0, 0, 0, 0.08)',
  dropdown: '0px 2px 8px rgba(0, 0, 0, 0.15)',
  button: '0px 2px 4px rgba(0, 0, 0, 0.08)',
};

export const theme: ThemeConfig = {
  token: {
    // Màu
    colorPrimary: colors.primary,
    colorError: colors.error,
    colorWarning: colors.warning,
    colorInfo: colors.primary,
    colorBgContainer: colors.bgCard,
    colorBgLayout: colors.bgPage,
    colorBgBase: colors.white,
    colorText: colors.textPrimary,
    colorTextSecondary: colors.textSecondary,
    colorBorder: colors.border,
    colorBorderSecondary: colors.borderLight,

    // Chữ
    fontFamily: typography.fontFamily,
    fontFamilyCode: typography.fontFamilyCode,
    fontSize: 14,
    lineHeight: 22 / 14,
    fontSizeHeading1: 28,
    fontSizeHeading2: 24,
    fontSizeHeading3: 20,
    fontSizeHeading4: 16,
    fontSizeHeading5: 15,

    // Bo góc
    borderRadius: radius.md,
    borderRadiusLG: radius.lg,
    borderRadiusSM: radius.sm,
    borderRadiusXS: 6,

    // Kích thước điều khiển
    controlHeight: 44,
    controlHeightSM: 32,
    controlHeightLG: 52,

    // Bóng
    boxShadow: shadows.card,
    boxShadowSecondary: shadows.dropdown,

    // Khoảng cách
    padding: 16,
    paddingLG: 24,
    margin: 16,
    marginLG: 24,
  },
  components: {
    Layout: {
      siderBg: colors.white,
      headerBg: colors.white,
      bodyBg: colors.bgPage,
      triggerBg: colors.primary,
      triggerColor: colors.white,
    },
    Menu: {
      itemBg: 'transparent',
      subMenuItemBg: 'transparent',
      itemColor: colors.textPrimary,
      itemHoverBg: colors.bgPage,
      itemHoverColor: colors.primary,
      itemSelectedBg: colors.primary,
      itemSelectedColor: colors.white,
      itemActiveBg: colors.primary,
      groupTitleColor: colors.textMuted,
      groupTitleFontSize: 11,
      iconSize: 19,
      collapsedIconSize: 19,
      itemHeight: 48,
      itemBorderRadius: radius.lg,
      subMenuItemBorderRadius: radius.sm,
      itemMarginInline: 0,
      itemPaddingInline: 12,
    },
    Card: {
      borderRadiusLG: radius.xl,
      boxShadowTertiary: shadows.card,
    },
    Button: {
      primaryShadow: shadows.button,
      borderRadius: radius.md,
      borderRadiusSM: radius.sm,
      borderRadiusLG: radius.md,
    },
    Table: {
      borderRadiusLG: radius.xl,
      headerBg: colors.bgPage,
      headerColor: colors.textPrimary,
      rowHoverBg: '#F5FAFF',
      rowSelectedBg: '#EBF5FF',
      rowSelectedHoverBg: '#E1F0FF',
      borderColor: colors.borderLight,
    },
    Pagination: {
      itemSize: 32,
      itemSizeSM: 24,
    },
    Modal: {
      borderRadiusLG: radius.xl,
      titleFontSize: 20,
    },
    Drawer: {
      colorBgElevated: colors.white,
    },
    Tabs: {
      itemSelectedColor: colors.primary,
      itemHoverColor: colors.primaryLight,
      inkBarColor: colors.primary,
    },
    Tag: {
      borderRadiusSM: 4,
    },
    Statistic: {
      titleFontSize: 14,
      contentFontSize: 28,
    },
  },
};

export default theme;
