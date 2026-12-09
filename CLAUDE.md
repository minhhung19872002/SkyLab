## Cấu trúc repo (monorepo)

- `SkyLab.BE/`  — ABP .NET (trước đây repo `LabSpecimenManagementDaklak.BE`)
- `SkyLab.FE/` — React + Vite + antd (trước đây repo `LabSpecimenManagementDaklak.FE`)
- `.github/workflows/cd-bluestar.yml` — push `main` = build 3 image lên GHCR rồi deploy lên https://skylab.bluestar.com.vn (xem `docs/deploy-bluestar.md`). `ci.yml` build thử cho PR/nhánh khác.
- tihelab.vn (VM 42.96.16.210) là project khác — SkyLab **không** deploy lên đó.
- Nhánh: `main` (code lấy từ nhánh `main` = PROD của 2 repo cũ).
- Lịch sử 2 repo cũ được giữ nguyên (subtree merge) → SHA commit cũ vẫn tra được bằng `git show <sha>`.

## ProjectMind memory
Dự án này có project_id = "proj_76d2aa6c" trong ProjectMind (MCP server "projectmind").
Khi hoàn thành 1 task đáng kể, tự gọi tool `save_session_summary` với project_id này
để lưu lại tóm tắt công việc. Khi bắt đầu task mới liên quan tới module nào,
gọi `get_module_context` để lấy context trước khi code.

## Frontend Component Pattern

Mọi page phức tạp (có filter bar + nhiều section) phải theo **Container/Presentational** pattern:

```
pages/<Module>/
  <Module>Page.tsx          ← Container: useState, useEffect, useCallback, API calls. KHÔNG có JSX layout.
  <Module>/
    <Module>View.tsx         ← Presentational root: layout shell, ghép các section, nhận toàn bộ props từ Container.
    <Module>Toolbar.tsx      ← Filter bar / action bar riêng (select, date range, buttons).
    <Section>Chart.tsx       ← Từng chart/table section riêng.
    <Section>Table.tsx
    <Section>DetailPanel.tsx
    utils.ts                 ← Pure functions: format, date range helpers, constants.
```

**Quy tắc:**
- Container (`*Page.tsx`) chỉ return `<XxxView {...allProps} />`, không chứa JSX layout.
- Presentational components không có `useState`, `useEffect`, `useCallback`, không gọi API.
- Toolbar tách riêng file nếu có từ 3 control trở lên.
- Mỗi section (chart, table, panel) là 1 file riêng.
- Shared helpers (formatCurrency, getDateRange...) để trong `utils.ts` cùng thư mục.
- Props interface export cùng file với component (`export interface XxxProps`).

**Ví dụ tham khảo:** `SkyLab.FE/src/pages/Statistics/LabReportPage.tsx` + `SkyLab.FE/src/pages/Statistics/LabReport/`

## Async Button — Self-loading Pattern

Khi button gọi API (submit, save, delete...), **KHÔNG drill loading state từ parent xuống**. Thay vào đó, tạo component `React.memo` nhỏ cho button, tự quản `loading` bằng local `useState`.

```tsx
const SubmitButton = React.memo<{
  id: string;
  label: string;
  onSubmit: (id: string) => Promise<void>;
  disabled?: boolean;
}>(function SubmitButton({ id, label, onSubmit, disabled }) {
  const [loading, setLoading] = useState(false);
  return (
    <Button
      type="primary"
      size="small"
      loading={loading}
      disabled={disabled || loading}
      onClick={async (e) => {
        e.stopPropagation();
        setLoading(true);
        try {
          await onSubmit(id);
        } finally {
          setLoading(false);
        }
      }}
    >
      {label}
    </Button>
  );
});
```

**Quy tắc:**
- Callback `onSubmit` phải return `Promise<void>` để button `await` được.
- Handler ở parent phải có `try/catch` bên trong (không re-throw) → Promise luôn resolve → `finally` luôn chạy.
- `disabled` prop chỉ dùng cho trạng thái ngoài (vd: bulk submit đang chạy), không dùng cho loading của chính nó.
- Mỗi button instance có state riêng → click nhiều button cùng lúc, mỗi cái loading độc lập.
- `React.memo` ngăn re-render khi parent thay đổi state không liên quan.

**Lý do:**
- Drill `submittingIds: Set<string>` qua N tầng component → mỗi lần Set thay đổi, **toàn bộ** component tree re-render (Set tạo reference mới → break React.memo).
- Pattern này: chỉ **đúng 1 button** re-render khi click → tối ưu cho máy lag.

**Ví dụ tham khảo:** `SkyLab.FE/src/pages/Testing/components/IndicatorEditTable.tsx` (`SubmitIndicatorButton`), `SkyLab.FE/src/pages/Testing/components/BatchIndicatorTable.tsx` (`SubmitBatchItemButton`)

## Numeric Input (tiền / số lượng)

Dùng `NumericFormat` từ `react-number-format` (đã có trong project) cho mọi input nhập số tiền hoặc số lượng có format. **Không dùng `InputNumber` của antd** khi cần format nghìn/thập phân hoặc addon.

```tsx
import { NumericFormat } from "react-number-format";
import { Input } from "antd";

<NumericFormat
  value={field.value ?? ""}
  onValueChange={(values) => field.onChange(values.floatValue ?? null)}
  allowNegative={false}
  decimalScale={2}          // số chữ số thập phân
  thousandSeparator="."     // chuẩn vi-VN: dấu chấm phân cách hàng nghìn
  decimalSeparator=","      // chuẩn vi-VN: dấu phẩy cho thập phân
  customInput={Input}       // dùng Ant Design Input để đảm bảo full-width & styling
  addonAfter="đ"            // addon nằm ngoài input box (optional)
  style={{ width: "100%" }}
  placeholder="..."
  disabled={isReadonly}
  status={fieldState.error ? "error" : undefined}
/>
```

**Lý do:**
- `InputNumber` antd + `addonAfter` không render full-width đúng trong Form.Item flex container.
- `NumericFormat` + `customInput={Input}` forward toàn bộ props xuống `Input` → full-width tự nhiên.
- Định dạng vi-VN: `4.234.324,12 đ` (`.` nghìn, `,` thập phân).
- `values.floatValue` trong `onValueChange` trả về số thực (không có ký tự format) để lưu vào form state.

## Modal — luôn căn giữa

**Mọi modal phải căn giữa màn hình** (cả `<Modal>`, `Modal.confirm/info/warning/error`, `App.useApp().modal`).

- Đã bật toàn cục trong `SkyLab.FE/src/main.tsx`: `ConfigProvider modal={{ centered: true }}` + `ConfigProvider.config({ holderRender })` (static `Modal.confirm` render ngoài cây React nên phải qua `holderRender` mới nhận được).
- **Không** đặt `centered={false}` hay `style={{ top: ... }}` để kéo modal lên trên. Không cần tự thêm `centered` cho modal mới.
- Nếu tự dựng popup/dialog không dùng antd Modal → cũng phải căn giữa.
