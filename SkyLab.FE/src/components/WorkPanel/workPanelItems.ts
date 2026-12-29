import { LabTechManagerPendingTaskDto, LabTechnicianPendingTaskDto, LaboratoryTaskStatus } from "../../types/laboratoryTask";
import { QualityManagementStatus, QualityManagerPendingTaskDto } from "../../types/qualityManagement";
import { SampleReceiverPendingTaskDto, TestRequestStatus } from "../../types/testRequest";
import { PendingDestructionSummaryDto } from "../../types/reportVersion";
import { WorkItem, hasCount, withCount } from "./utils";

/**
 * Đổi danh sách việc của từng vai trò (cùng API với 4 popup nhắc việc) thành dòng của khung.
 * Phân loại theo trạng thái / loại việc, không theo chuỗi taskName của BE.
 *
 * QLKT không được xem tên khách hàng → việc của QLKT/KTV hiện tên phòng thử nghiệm,
 * và nếu tài khoản không có quyền xem Phiếu yêu cầu thì ẩn tên khách hàng ở mọi dòng (hideCustomer).
 */

const METHOD_SETUP_PREFIX = /^Cần cập nhật phương pháp:\s*/;

// Cùng điều kiện với API GetSampleReceiverPendingTasks (BE)
// Cần chuyển mẫu: đã thanh toán / mẫu nhiệm vụ không cần thanh toán
const SR_TRANSFER_STATUSES: TestRequestStatus[] = [TestRequestStatus.Paid, TestRequestStatus.NoPaymentRequired];
// Cần trả KQ: đã phát hành BC / mới trả 1 phần (ResultSent = trạng thái cũ, giữ cho dữ liệu cũ)
const SR_RETURN_STATUSES: TestRequestStatus[] = [
  TestRequestStatus.ReportPublished,
  TestRequestStatus.PartialResultSent,
  TestRequestStatus.ResultSent,
];

const contractOrNull =(value: string | null | undefined): string | null => value?.trim() || null;

export const mapSampleReceiverTasks = (
  tasks: SampleReceiverPendingTaskDto[],
  hideCustomer: boolean
): WorkItem[] =>
  tasks.flatMap((task): WorkItem[] => {
    const base = {
      contractNumber: contractOrNull(task.contractNumber),
      subtitle: hideCustomer ? null : task.customerName,
      dueDate: task.expectedCompletionDate ?? null,
      link: `/test-requests/${task.id}`,
    };
    if (SR_TRANSFER_STATUSES.includes(task.status)) {
      return [
        {
          ...base,
          key: `sr-transfer-${task.id}`,
          group: "transferSample",
          title: hasCount(task.sampleCount) ? `Chuyển ${task.sampleCount} mẫu thử nghiệm` : "Chuyển mẫu thử nghiệm",
        },
      ];
    }
    if (SR_RETURN_STATUSES.includes(task.status)) {
      return [{ ...base, key: `sr-return-${task.id}`, group: "returnResult", title: "Trả kết quả cho khách hàng" }];
    }
    return [];
  });

export const mapLabTechManagerTasks = (tasks: LabTechManagerPendingTaskDto[]): WorkItem[] =>
  tasks.map((task): WorkItem => {
    if (task.taskType === "IndicatorMethodSetup") {
      const indicatorName = task.taskName.replace(METHOD_SETUP_PREFIX, "").trim();
      return {
        key: `qlkt-method-${task.id}`,
        group: "methodSetup",
        title: indicatorName ? `Cập nhật phương pháp: ${indicatorName}` : "Cập nhật phương pháp",
        // contractNumber của dòng này là mã chỉ tiêu, không phải số HĐ
        contractNumber: null,
        subtitle: task.contractNumber ? `Mã chỉ tiêu ${task.contractNumber}` : null,
        dueDate: null,
        link: "/master-data?tab=indicators",
      };
    }

    const base = {
      contractNumber: contractOrNull(task.contractNumber),
      subtitle: task.laboratoryName,
      dueDate: task.requestCompletionDate ?? null,
      link: `/tasks/${task.id}`,
    };
    if (task.status === LaboratoryTaskStatus.WaitingApproval) {
      return { ...base, key: `qlkt-approve-${task.id}`, group: "approveResult", title: withCount("Duyệt kết quả", task.sampleCount, "mẫu") };
    }
    if (task.status === LaboratoryTaskStatus.UnderEvaluation) {
      return { ...base, key: `qlkt-assign-${task.id}`, group: "assign", title: hasCount(task.sampleCount) ? `Phân công ${task.sampleCount} mẫu` : "Phân công thử nghiệm" };
    }
    return { ...base, key: `qlkt-due-${task.id}`, group: "dueSoon", title: "Sắp tới ngày trả kết quả" };
  });

/** 1 phiếu công việc của KTV tách tối đa 3 dòng: làm lại / cần gửi / cần làm */
export const mapLabTechnicianTasks = (tasks: LabTechnicianPendingTaskDto[]): WorkItem[] =>
  tasks.flatMap((task): WorkItem[] => {
    const base = {
      contractNumber: contractOrNull(task.contractNumber),
      subtitle: task.laboratoryName,
      dueDate: task.requestCompletionDate ?? null,
      link: `/testing/${task.id}`,
    };
    const items: WorkItem[] = [];
    if (task.rejectedCount > 0) {
      items.push({ ...base, key: `ktv-redo-${task.id}`, group: "redo", title: `Thực hiện lại ${task.rejectedCount} chỉ tiêu` });
    }
    if (task.enteredCount > 0) {
      items.push({ ...base, key: `ktv-send-${task.id}`, group: "sendResult", title: `Gửi kết quả ${task.enteredCount} chỉ tiêu` });
    }
    if (task.pendingCount > 0) {
      items.push({ ...base, key: `ktv-do-${task.id}`, group: "doTest", title: `Thực hiện ${task.pendingCount} chỉ tiêu` });
    }
    return items;
  });

const QLCL_HANDOVER_STATUSES = [
  QualityManagementStatus.PendingPublish,
  QualityManagementStatus.PartialPublished,
  QualityManagementStatus.FullyPublished,
];

export const mapQualityManagerTasks = (
  tasks: QualityManagerPendingTaskDto[],
  hideCustomer: boolean
): WorkItem[] =>
  tasks.map((task): WorkItem => {
    const base = {
      contractNumber: contractOrNull(task.contractNumber),
      subtitle: hideCustomer ? null : task.customerName,
      dueDate: task.requestCompletionDate ?? null,
      link: `/quality-management/${task.id}`,
    };
    if (task.status === QualityManagementStatus.PendingApproval) {
      return { ...base, key: `qlcl-approve-${task.id}`, group: "approveResult", title: withCount("Duyệt kết quả", task.sampleCount, "mẫu") };
    }
    if (QLCL_HANDOVER_STATUSES.includes(task.status)) {
      return { ...base, key: `qlcl-handover-${task.id}`, group: "handover", title: withCount("Bàn giao kết quả", task.sampleCount, "mẫu") };
    }
    return { ...base, key: `qlcl-due-${task.id}`, group: "dueSoon", title: "Sắp tới ngày trả kết quả" };
  });

export const mapPendingDestruction = (
  summaries: PendingDestructionSummaryDto[],
  hideCustomer: boolean
): WorkItem[] =>
  summaries
    .filter((summary) => summary.pendingCount > 0)
    .map(
      (summary): WorkItem => ({
        key: `destroy-${summary.testRequestId}`,
        group: "reportVersion",
        title: `Tiêu hủy ${summary.pendingCount} phiên bản cũ`,
        contractNumber: contractOrNull(summary.contractNumber),
        subtitle: hideCustomer ? null : summary.customerName,
        // Bản cũ không có hạn trả kết quả → Thường
        dueDate: null,
        link: `/quality-management/${summary.qualityManagementTaskId}?tab=versions`,
      })
    );
