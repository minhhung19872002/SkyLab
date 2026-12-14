import { SampleStorageOption, type TestRequestDto } from "../../../../types/testRequest";
import {
  normalizeComparisonStandards,
  normalizeOtherServices,
  sumOtherServices,
} from "../components/costUtils";

const str = (v: unknown) => (typeof v === "string" ? v : v == null ? undefined : String(v));

/**
 * Giá trị form cho các trường "Yêu cầu của khách hàng" / Đơn vị nhận báo cáo / Xuất hoá đơn /
 * Dịch vụ khác / Tiêu chuẩn so sánh lấy từ phiếu (sửa phiếu + nhân bản).
 * Phiếu cũ (trước khi có các trường này) trả null → quy về mặc định để radio/checkbox hiển thị đúng
 * và Form.List không nhận null.
 */
export function toCustomerRequirementFormValues(data: Partial<TestRequestDto> | null | undefined) {
  const d = data || {};
  return {
    reportRecipientIsOther: !!d.reportRecipientIsOther,
    reportRecipientName: str(d.reportRecipientName),
    reportRecipientAddress: str(d.reportRecipientAddress),
    reportRecipientContactPerson: str(d.reportRecipientContactPerson),
    reportRecipientPhone: str(d.reportRecipientPhone),
    reportRecipientEmail: str(d.reportRecipientEmail),
    invoiceIsOther: !!d.invoiceIsOther,
    invoiceCompanyName: str(d.invoiceCompanyName),
    invoiceTaxCode: str(d.invoiceTaxCode),
    invoiceContactPerson: str(d.invoiceContactPerson),
    invoicePhone: str(d.invoicePhone),
    invoiceEmail: str(d.invoiceEmail),
    deliveryDirectPickup: !!d.deliveryDirectPickup,
    deliveryPostal: !!d.deliveryPostal,
    deliveryEmail: !!d.deliveryEmail,
    deliveryFax: !!d.deliveryFax,
    publicResultViaQr: !!d.publicResultViaQr,
    returnStoredSample: !!d.returnStoredSample,
    // DTO tên "sampleStorage", form tên "sampleStorageOption" (trước đây màn sửa không map → luôn hiện "Không")
    sampleStorageOption:
      d.sampleStorage === SampleStorageOption.Yes ? SampleStorageOption.Yes : SampleStorageOption.No,
    sampleStorageDays:
      d.sampleStorage === SampleStorageOption.Yes &&
      typeof d.sampleStorageDays === "number" &&
      d.sampleStorageDays > 0
        ? d.sampleStorageDays
        : null,
    subcontractor: str(d.subcontractor),
    otherRequirements: str(d.otherRequirements),
    otherServices: (Array.isArray(d.otherServices) ? d.otherServices : []).map((s) => ({
      name: s?.name ?? "",
      price: typeof s?.price === "number" ? s.price : null,
    })),
    comparisonStandards: (Array.isArray(d.comparisonStandards) ? d.comparisonStandards : [])
      .filter((s) => s && typeof s.name === "string" && s.name.trim())
      .map((s) => ({ standardId: s.standardId || undefined, name: s.name })),
  };
}

const text = (v: unknown): string | undefined => {
  if (v == null) return undefined;
  const s = String(v).trim();
  return s ? s : undefined;
};

/**
 * Phần payload (Create/Update) cho các trường mới, từ giá trị form.
 * - "Như trên" (IsOther=false) → không gửi các ô của khối (BE cũng xoá trắng).
 * - Số ngày lưu mẫu chỉ gửi khi Lưu mẫu = Có.
 * - Dịch vụ khác / tiêu chuẩn: chuẩn hoá (trim, bỏ dòng rỗng) — luôn gửi mảng (kể cả rỗng = xoá hết).
 */
export function toCustomerRequirementPayload(values: Record<string, any>) {
  const reportRecipientIsOther = !!values.reportRecipientIsOther;
  const invoiceIsOther = !!values.invoiceIsOther;
  const storing = values.sampleStorageOption === SampleStorageOption.Yes;
  const otherServices = normalizeOtherServices(values.otherServices);
  return {
    reportRecipientIsOther,
    reportRecipientName: reportRecipientIsOther ? text(values.reportRecipientName) : undefined,
    reportRecipientAddress: reportRecipientIsOther ? text(values.reportRecipientAddress) : undefined,
    reportRecipientContactPerson: reportRecipientIsOther ? text(values.reportRecipientContactPerson) : undefined,
    reportRecipientPhone: reportRecipientIsOther ? text(values.reportRecipientPhone) : undefined,
    reportRecipientEmail: reportRecipientIsOther ? text(values.reportRecipientEmail) : undefined,
    invoiceIsOther,
    invoiceCompanyName: invoiceIsOther ? text(values.invoiceCompanyName) : undefined,
    invoiceTaxCode: invoiceIsOther ? text(values.invoiceTaxCode) : undefined,
    invoiceContactPerson: invoiceIsOther ? text(values.invoiceContactPerson) : undefined,
    invoicePhone: invoiceIsOther ? text(values.invoicePhone) : undefined,
    invoiceEmail: invoiceIsOther ? text(values.invoiceEmail) : undefined,
    deliveryEmail: !!values.deliveryEmail,
    deliveryFax: !!values.deliveryFax,
    publicResultViaQr: !!values.publicResultViaQr,
    sampleStorageDays:
      storing && Number(values.sampleStorageDays) > 0 ? Math.trunc(Number(values.sampleStorageDays)) : undefined,
    otherServices,
    comparisonStandards: normalizeComparisonStandards(values.comparisonStandards),
  };
}

/** Tổng phiếu = tổng chỉ tiêu + dịch vụ khác; mẫu nhiệm vụ = 0 (BE cũng tự tính lại) */
export function computeTotalCost(totalSampleCost: number, otherServicesRaw: unknown, isTask: boolean) {
  if (isTask) return 0;
  return (Number(totalSampleCost) || 0) + sumOtherServices(otherServicesRaw as any[]);
}
