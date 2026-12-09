import type { ThemeConfig } from 'antd';

/**
 * Sky Lab design system → Ant Design theme.
 *
 * antd cần mã màu thật (không nhận var()) để tự sinh dải màu hover/active,
 * nên giá trị ở đây PHẢI khớp `src/styles/tokens.css`. Sửa màu thì sửa cả hai.
 * Trong CSS/JSX của trang, dùng `var(--token)` thay vì import các hằng này.
 */
export const tokens = {
  sky50: '#e6f2f9',
  sky100: '#cfe7f5',
  sky200: '#b6dbef',
  sky300: '#76b5d8',
  sky400: '#5fa3cc',
  sky500: '#3aa8dc',
  sky600: '#0a84d0',

  n0: '#ebf1f5',
  n25: '#d9e4ec',
  n50: '#e0e9f0',
  n100: '#bccddb',
  n150: '#c5d6e3',
  n200: '#a9c2d3',
  n600: '#3b5568',
  n700: '#213b4d',
  n900: '#0b2233',

  successFg: '#146c43',
  successBg: '#d9eee2',
  warningFg: '#7a4e00',
  warningBg: '#f6e6c4',
  dangerFg: '#a52015',
  dangerBg: '#f6d5d5',
  pendingFg: '#553c8b',
  pendingBg: '#e4def0',
  pendingBgHover: '#d8cfe8',

  chartBlue: '#2a82c6',
  chartOrange: '#c76400',
  chartGreen: '#0d6b47',
  chartMagenta: '#a8457f',
  chartOchre: '#8a6d00',
  chartPurple: '#6c55b0',
  chartOlive: '#5f7f00',
  chartTeal: '#0f766e',
  chartAmber: '#d97706',

  // Mở rộng SkyLab
  link: '#0064ad',
  linkHover: '#004f8a',
} as const;

export const colors = {
  primary: tokens.sky600,
  primaryBg: tokens.sky100,
  primaryHover: tokens.sky200,
  onPrimary: tokens.n900,
  focus: tokens.sky600,
  link: tokens.link,

  bgApp: tokens.n25,
  bgCard: tokens.n0,
  bgSubtle: tokens.n50,
  border: tokens.n100,
  borderInput: tokens.n150,
  borderLight: tokens.n50,

  text: tokens.n900,
  textBody: tokens.n700,
  textMuted: tokens.n600,

  success: tokens.successFg,
  successBg: tokens.successBg,
  warning: tokens.warningFg,
  warningBg: tokens.warningBg,
  error: tokens.dangerFg,
  errorBg: tokens.dangerBg,
};

/**
 * Dãy màu phân loại (xem tokens.css): gán theo đúng thứ tự, không xoay vòng.
 * Loại thứ 8 trở đi gom vào "Khác" với màu `chartOther`. Luôn kèm chú giải.
 * 4 màu đầu là màu chi nhánh (Hà Nội, TP. HCM, Đà Nẵng, Cần Thơ).
 */
export const chartPalette = [
  tokens.chartBlue,
  tokens.chartOrange,
  tokens.chartGreen,
  tokens.chartMagenta,
  tokens.chartOchre,
  tokens.chartPurple,
  tokens.chartOlive,
] as const;

/** Màu lát / cột "Khác". */
export const chartOther = tokens.n600;

export const typography = {
  fontFamily: "'Inter', 'Inter Variable', system-ui, -apple-system, 'Segoe UI', sans-serif",
  fontFamilyCode: "'JetBrains Mono', 'JetBrains Mono Variable', ui-monospace, Consolas, monospace",
};

export const spacing = {
  pagePadding: 24,
  cardPadding: 24,
  gap: 24,
  gapSmall: 16,
  gapLarge: 32,
};

export const radius = {
  sm: 8,
  md: 10,
  lg: 14,
  xl: 20,
  pill: 999,
};

export const shadows = {
  float: '0 1px 2px rgba(11, 34, 51, 0.06), 0 10px 28px rgba(11, 34, 51, 0.06)',
  menu: '0 12px 32px rgba(15, 42, 61, 0.14)',
};

const CONTROL_HEIGHT = 44;
const CONTROL_HEIGHT_SM = 32;
const CONTROL_HEIGHT_LG = 52;
/** Vòng focus 2px: viền 1px + bóng 1px cùng màu. */
const FOCUS_SHADOW = `0 0 0 1px ${tokens.sky600}`;

export const theme: ThemeConfig = {
  token: {
    // Màu
    colorPrimary: tokens.sky600,
    colorPrimaryBg: tokens.sky50,
    colorPrimaryBgHover: tokens.sky100,
    colorPrimaryBorder: tokens.sky200,
    colorPrimaryBorderHover: tokens.sky300,
    colorInfo: tokens.sky600,
    colorInfoBg: tokens.sky50,
    colorInfoBorder: tokens.sky200,
    colorSuccess: tokens.successFg,
    colorSuccessBg: tokens.successBg,
    colorWarning: tokens.chartAmber,
    colorWarningBg: tokens.warningBg,
    colorError: tokens.dangerFg,
    colorErrorBg: tokens.dangerBg,
    colorLink: tokens.link,
    colorLinkHover: tokens.linkHover,
    colorLinkActive: tokens.linkHover,

    colorBgLayout: tokens.n25,
    colorBgContainer: tokens.n0,
    colorBgElevated: tokens.n0,
    colorBgSpotlight: tokens.n900,
    colorFillAlter: tokens.n50,

    colorText: tokens.n900,
    colorTextHeading: tokens.n900,
    colorTextSecondary: tokens.n600,
    colorTextLabel: tokens.n600,
    colorTextDescription: tokens.n600,
    colorIcon: tokens.n600,
    colorIconHover: tokens.n900,

    colorBorder: tokens.n150,
    colorBorderSecondary: tokens.n100,
    colorSplit: tokens.n100,

    controlItemBgHover: tokens.sky50,
    controlItemBgActive: tokens.sky100,
    controlItemBgActiveHover: tokens.sky200,
    controlOutline: tokens.sky200,
    controlOutlineWidth: 2,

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
    controlHeight: CONTROL_HEIGHT,
    controlHeightSM: CONTROL_HEIGHT_SM,
    controlHeightLG: CONTROL_HEIGHT_LG,

    // Bóng: thẻ thường không bóng, chỉ menu/hộp thoại
    boxShadow: shadows.menu,
    boxShadowSecondary: shadows.menu,
    boxShadowTertiary: 'none',

    // Khoảng cách
    padding: 16,
    paddingLG: 24,
    margin: 16,
    marginLG: 24,
  },
  components: {
    Layout: {
      bodyBg: tokens.n25,
      headerBg: tokens.n0,
      siderBg: tokens.n0,
      triggerBg: tokens.n0,
      triggerColor: tokens.n600,
    },
    Menu: {
      itemBg: 'transparent',
      subMenuItemBg: 'transparent',
      popupBg: tokens.n0,
      itemColor: tokens.n700,
      itemHoverBg: tokens.sky50,
      itemHoverColor: tokens.n900,
      itemSelectedBg: tokens.sky100,
      itemSelectedColor: tokens.n900,
      itemActiveBg: tokens.sky100,
      groupTitleColor: tokens.n600,
      groupTitleFontSize: 11,
      iconSize: 19,
      collapsedIconSize: 19,
      itemHeight: 48,
      itemBorderRadius: radius.lg,
      subMenuItemBorderRadius: radius.sm,
      itemMarginInline: 0,
      itemPaddingInline: 12,
    },
    Button: {
      // Nền nút chính (sky-100) + chữ mực: đặt qua biến CSS trong skylab-antd.css,
      // vì đổi colorPrimary ở đây sẽ kéo theo nút link/text/outlined.
      primaryColor: tokens.n900,
      primaryShadow: 'none',
      defaultShadow: 'none',
      dangerShadow: 'none',
      fontWeight: 600,
      defaultBg: tokens.n0,
      defaultColor: tokens.n900,
      defaultBorderColor: tokens.n100,
      defaultHoverBg: tokens.sky50,
      defaultHoverColor: tokens.n900,
      defaultHoverBorderColor: tokens.sky300,
      defaultActiveBg: tokens.sky100,
      defaultActiveColor: tokens.n900,
      defaultActiveBorderColor: tokens.sky600,
      textHoverBg: tokens.sky50,
      borderRadius: radius.md,
      borderRadiusSM: radius.sm,
      borderRadiusLG: radius.md,
    },
    Input: {
      hoverBorderColor: tokens.sky300,
      activeBorderColor: tokens.sky600,
      activeShadow: FOCUS_SHADOW,
      errorActiveShadow: `0 0 0 1px ${tokens.dangerFg}`,
      warningActiveShadow: `0 0 0 1px ${tokens.chartAmber}`,
    },
    InputNumber: {
      hoverBorderColor: tokens.sky300,
      activeBorderColor: tokens.sky600,
      activeShadow: FOCUS_SHADOW,
      errorActiveShadow: `0 0 0 1px ${tokens.dangerFg}`,
      warningActiveShadow: `0 0 0 1px ${tokens.chartAmber}`,
    },
    DatePicker: {
      hoverBorderColor: tokens.sky300,
      activeBorderColor: tokens.sky600,
      activeShadow: FOCUS_SHADOW,
      errorActiveShadow: `0 0 0 1px ${tokens.dangerFg}`,
      warningActiveShadow: `0 0 0 1px ${tokens.chartAmber}`,
      cellActiveWithRangeBg: tokens.sky50,
    },
    Select: {
      hoverBorderColor: tokens.sky300,
      activeBorderColor: tokens.sky600,
      activeOutlineColor: tokens.sky200,
      optionSelectedBg: tokens.sky100,
      optionSelectedColor: tokens.n900,
      optionActiveBg: tokens.sky50,
      multipleItemBg: tokens.n50,
    },
    Card: {
      borderRadiusLG: radius.xl,
      headerBg: 'transparent',
      headerFontSize: 15,
      colorBorderSecondary: tokens.n100,
    },
    Table: {
      borderRadiusLG: radius.xl,
      headerBg: tokens.n25,
      headerColor: tokens.n600,
      headerSortActiveBg: tokens.n50,
      headerSortHoverBg: tokens.n50,
      headerSplitColor: 'transparent',
      bodySortBg: 'transparent',
      rowHoverBg: tokens.sky50,
      rowSelectedBg: tokens.sky100,
      rowSelectedHoverBg: tokens.sky200,
      borderColor: tokens.n50,
      fixedHeaderSortActiveBg: tokens.n50,
      footerBg: tokens.n25,
    },
    Pagination: {
      itemSize: 32,
      itemSizeSM: 24,
      itemActiveBg: tokens.sky100,
      itemActiveColor: tokens.n900,
      itemActiveColorHover: tokens.n900,
    },
    Tabs: {
      itemColor: tokens.n600,
      itemSelectedColor: tokens.n900,
      itemHoverColor: tokens.n900,
      itemActiveColor: tokens.n900,
      inkBarColor: tokens.sky600,
    },
    Radio: {
      buttonSolidCheckedBg: tokens.sky100,
      buttonSolidCheckedColor: tokens.n900,
      buttonSolidCheckedHoverBg: tokens.sky200,
      buttonSolidCheckedActiveBg: tokens.sky200,
      buttonCheckedBg: tokens.sky100,
    },
    Segmented: {
      trackBg: tokens.n50,
      itemSelectedBg: tokens.n0,
      itemSelectedColor: tokens.n900,
      itemColor: tokens.n600,
    },
    Tag: {
      defaultBg: tokens.n50,
      defaultColor: tokens.n700,
      borderRadiusSM: radius.sm,
    },
    Modal: {
      borderRadiusLG: radius.xl,
      contentBg: tokens.n0,
      headerBg: tokens.n0,
      footerBg: 'transparent',
      titleFontSize: 20,
    },
    Drawer: {
      colorBgElevated: tokens.n0,
    },
    Dropdown: {
      controlItemBgHover: tokens.sky50,
      controlItemBgActive: tokens.sky100,
    },
    Tooltip: {
      colorBgSpotlight: tokens.n900,
    },
    Alert: {
      withDescriptionPadding: '16px 20px',
    },
    Statistic: {
      titleFontSize: 14,
      contentFontSize: 28,
    },
    Form: {
      labelColor: tokens.n700,
      labelFontSize: 13,
    },
  },
};

export default theme;
