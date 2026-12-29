// @ts-nocheck
import React, { useState } from "react";
import {
  Card,
  Descriptions,
  Button,
  Tag,
  Space,
  Table,
  Alert,
  Tooltip,
  Popconfirm,
} from "antd";
import {
  ArrowLeftOutlined,
  EditOutlined,
  FileTextOutlined,
  HistoryOutlined,
  PrinterOutlined,
  CloudOutlined,
} from "../../../components/common/Icon";
import { useNavigate } from "react-router-dom";
import {
  TestRequestDto,
  TestRequestStatus,
  canEditTestRequest,
  canSendSample,
  canComplete,
  TestRequestSampleDto,
  canSendToAccounting,
  canSendToQLKT,
  canCancelRequest,
  isCancelledRequest,
} from "../../../types/testRequest";
import { IndicatorApprovalStatus } from "../../../types/laboratoryTask";
import { ReceiptStatus } from "../../../types/receipt";
import dayjs from "dayjs";
import { PATH_ROUTES } from "../../../constants";
import { getSampleColumns, hasSampleExtraCodes } from "../columns";
import { ColumnsType } from "antd/es/table";
import {
  ContractInfoSection,
  CustomerInfoSection,
  SampleTypeSection,
  MethodRequirementsSection,
  CustomerRequirementsSection,
  RecipientInvoiceSection,
  CostInfoSection,
  PostalImagesSection,
  getWorkflowStatusTag,
} from "./sections";
import "../../../styles/ListCard.css";

// Nhãn thanh toán cạnh tiêu đề. "Đã thanh toán 1 phần" lấy từ trạng thái phiếu thu
// vì paymentReceived chỉ true khi đã thu đủ (bug #16).
function getPaymentStatusTagClass(data: TestRequestDto): string {
  if (data.sampleTypeTask || data.status === TestRequestStatus.NoPaymentRequired) {
    return "payment-status-no-payment";
  }
  if (data.paymentReceived) {
    return "payment-status-paid";
  }
  if (data.receiptStatus === ReceiptStatus.PartiallyPaid) {
    return "payment-status-partial";
  }
  return "payment-status-unpaid";
}

function getPaymentStatusTagStyle(data: TestRequestDto): React.CSSProperties | undefined {
  if (!data.paymentReceived && data.receiptStatus === ReceiptStatus.PartiallyPaid) {
    // Dùng màu cam #FA8C16 cho "Đã thanh toán 1 phần" (xanh đã dùng cho "Không cần thanh toán")
    return { background: "#FA8C16", borderColor: "#FA8C16", color: "#fff" };
  }
  return undefined;
}

function getPaymentStatusTagLabel(data: TestRequestDto): string {
  if (data.sampleTypeTask || data.status === TestRequestStatus.NoPaymentRequired) {
    return "Không cần thanh toán";
  }
  if (data.paymentReceived) {
    return "Đã thanh toán";
  }
  if (data.receiptStatus === ReceiptStatus.PartiallyPaid) {
    return "Đã thanh toán 1 phần";
  }
  return "Chưa thanh toán";
}

interface TestRequestDetailContainerProps {
  data: TestRequestDto;
  id: string;
  printingTestRequest: boolean;
  sendingSample: boolean;
  sendingToAccounting: boolean;
  sendingToQLKT: boolean;
  cancellingRequest: boolean;
  onPrintTestRequest: () => void;
  onSendSample: () => void;
  onSendResult: () => void;
  onComplete: () => void;
  onOpenProcessTimeline: () => void;
  onViewSampleImages: (sample: TestRequestSampleDto) => void;
  onPrintSingle: () => void;
  onPrintMixed: () => void;
  onSendToAccounting: () => void;
  onSendToQLKT: () => void;
  onCancelRequest: () => void;
  onOpenCustomerConfirmation: () => void;
  onPrintHandover?: () => Promise<void>;
  onViewDeliveryHistory?: () => void;
  onViewCostHistory?: () => void;
  onOpenPaymentConfirmation?: () => void;
  canPrint: boolean;
  canPrintTestRequest: boolean;
  /** Quyền "In báo cáo" (TestResults.Print) — không có thì ẩn nút "In kết quả" */
  canPrintResult: boolean;
  // Permission flags theo Permission Matrix
  canEditRequest: boolean;
  canSendSampleAction: boolean;
  canCancelAction: boolean;
  canSendToAccountingAction: boolean;
  // Offline support
  isOnline?: boolean;
  isOfflineData?: boolean;
  onRetrySync?: () => Promise<void>;
  onDiscardOffline?: () => Promise<void>;
}

// Thử đồng bộ lại phiếu tạo offline bị lỗi - tự quản loading
const RetrySyncButton = React.memo<{
  onSubmit: () => Promise<void>;
  disabled?: boolean;
}>(function RetrySyncButton({ onSubmit, disabled }) {
  const [loading, setLoading] = useState(false);
  return (
    <Button
      size="small"
      danger
      loading={loading}
      disabled={disabled || loading}
      onClick={async () => {
        setLoading(true);
        try {
          await onSubmit();
        } finally {
          setLoading(false);
        }
      }}
    >
      Thử đồng bộ lại
    </Button>
  );
});

// In phiếu bàn giao - tự quản loading, không drill state từ parent
const PrintHandoverButton = React.memo<{
  onSubmit: () => Promise<void>;
  disabled?: boolean;
}>(function PrintHandoverButton({ onSubmit, disabled }) {
  const [loading, setLoading] = useState(false);
  return (
    <Button
      type="primary"
      icon={<PrinterOutlined />}
      loading={loading}
      disabled={disabled || loading}
      onClick={async () => {
        setLoading(true);
        try {
          await onSubmit();
        } finally {
          setLoading(false);
        }
      }}
    >
      In phiếu bàn giao
    </Button>
  );
});

const TestRequestDetailContainer: React.FC<TestRequestDetailContainerProps> = ({
  data,
  id,
  printingTestRequest,
  sendingSample,
  sendingToAccounting,
  sendingToQLKT,
  cancellingRequest,
  onPrintTestRequest,
  onSendSample,
  onSendResult,
  onComplete,
  onOpenProcessTimeline,
  onViewSampleImages,
  onPrintSingle,
  onPrintMixed,
  onSendToAccounting,
  onSendToQLKT,
  onCancelRequest,
  onOpenCustomerConfirmation,
  onPrintHandover,
  onViewDeliveryHistory,
  onViewCostHistory,
  onOpenPaymentConfirmation,
  canPrint,
  canPrintTestRequest,
  canPrintResult,
  // Permission flags
  canEditRequest,
  canSendSampleAction,
  canCancelAction,
  canSendToAccountingAction,
  // Offline support
  isOnline = true,
  isOfflineData = false,
  onRetrySync,
  onDiscardOffline,
}) => {
  const navigate = useNavigate();

  const sortedSamples = React.useMemo(
    () => (data.samples || [])
      .filter((s) => !s.isCancelled)
      .sort((a, b) => (a.sampleCode || "").localeCompare(b.sampleCode || "")),
    [data.samples]
  );

  // Render action buttons based on status
  // Thứ tự ưu tiên: Primary actions > In phiếu > In KQ > Hủy yêu cầu (danger cuối cùng)
  const renderActionButtons = () => {
    const buttons: React.ReactNode[] = [];

    // Nếu đã bị hủy thì không hiện action buttons
    if (isCancelledRequest(data.status)) {
      return null;
    }

    // === 1. PRIMARY ACTIONS (ưu tiên cao nhất) ===

    // [COMMENTED] Gửi kế toán - Đã thay bằng "Xác nhận thanh toán" với modal thanh toán từng phần
    // if (
    //   canSendToAccounting(data.status, data.sentToAccounting) &&
    //   canSendToAccountingAction
    // ) {
    //   buttons.push(
    //     <Button
    //       key="send-to-accounting"
    //       type="primary"
    //       onClick={onSendToAccounting}
    //       loading={sendingToAccounting}
    //     >
    //       Gửi kế toán
    //     </Button>
    //   );
    // }

    // Xác nhận thanh toán / Lịch sử thanh toán
    // - Hiển thị "Xác nhận thanh toán" khi chưa thanh toán đủ
    // - Hiển thị "Lịch sử thanh toán" khi đã thanh toán đủ (paymentReceived = true) hoặc mẫu nhiệm vụ (chi phí = 0)
    // - Ẩn khi status = Cancelled hoặc NoPaymentRequired
    // - Sử dụng paymentReceived thay vì status vì status có thể đã chuyển sang trạng thái khác sau thanh toán
    const isPaid =
      data.paymentReceived === true || data.sampleTypeTask === true;
    const canShowPaymentButton =
      data.status !== TestRequestStatus.Cancelled &&
      data.status !== TestRequestStatus.NoPaymentRequired &&
      canSendToAccountingAction &&
      onOpenPaymentConfirmation;

    if (canShowPaymentButton) {
      const paymentButton = (
        <Button
          key="payment-confirmation"
          type={isPaid ? "default" : "primary"}
          onClick={onOpenPaymentConfirmation}
          disabled={!isOnline && !isPaid}
        >
          {isPaid ? "Lịch sử thanh toán" : "Xác nhận thanh toán"}
        </Button>
      );
      buttons.push(
        !isOnline && !isPaid ? (
          <Tooltip
            key="payment-confirmation-tooltip"
            title="Không khả dụng khi offline"
          >
            {paymentButton}
          </Tooltip>
        ) : (
          paymentButton
        ),
      );
    }

    // Gửi QLKT - khi status cho phép gửi lần đầu, hoặc khi có chỉ tiêu chưa gửi phòng.
    // "Đã gửi" = tồn tại LaboratoryTaskIndicator (isSentToQLKT), không dựa vào cờ sentToDepartment.
    // Bỏ qua mẫu đã huỷ (giống BE SendToQLKTAsync chỉ lấy mẫu !IsCancelled && !IsCustomerCancelled).
    const hasUnsentIndicators = data.samples?.some(
      (sample) =>
        !sample.isCancelled &&
        !sample.isCustomerCancelled &&
        sample.indicators?.some(
          (ind) =>
            (ind.approvalStatus === undefined || ind.approvalStatus === null) &&
            !ind.isSentToQLKT,
        ),
    );
    const showSendToQLKT =
      !!hasUnsentIndicators &&
      ((canSendToQLKT(data.status) && canSendToAccountingAction) ||
        (data.status !== TestRequestStatus.Completed &&
          data.status !== TestRequestStatus.Cancelled));

    if (showSendToQLKT) {
      const sendToQLKTButton = (
        <Button
          key="send-to-qlkt"
          type="primary"
          onClick={onSendToQLKT}
          loading={sendingToQLKT}
          disabled={!isOnline}
        >
          Gửi QLKT
        </Button>
      );
      buttons.push(
        !isOnline ? (
          <Tooltip
            key="send-to-qlkt-tooltip"
            title="Không khả dụng khi offline"
          >
            {sendToQLKTButton}
          </Tooltip>
        ) : (
          sendToQLKTButton
        ),
      );
    }

    // Xác nhận KH - khi còn chỉ tiêu chờ KH xác nhận VÀ có quyền sendToAccounting (BPGN).
    // Không chỉ lúc "Chờ KH xác nhận": sau khi gửi mẫu QLKT vẫn có thể từ chối TN / đổi PP / YC bổ sung
    if (
      (data.status === TestRequestStatus.WaitingCustomerConfirm ||
        data.hasIndicatorsPendingConfirmation) &&
      canSendToAccountingAction
    ) {
      const confirmCustomerButton = (
        <Button
          key="confirm-customer"
          type="primary"
          onClick={onOpenCustomerConfirmation}
          disabled={!isOnline}
        >
          Xác nhận KH
        </Button>
      );
      buttons.push(
        !isOnline ? (
          <Tooltip
            key="confirm-customer-tooltip"
            title="Không khả dụng khi offline"
          >
            {confirmCustomerButton}
          </Tooltip>
        ) : (
          confirmCustomerButton
        ),
      );
    }

    // Gửi mẫu - khi status = RequestApproved (Đã duyệt yêu cầu)
    const hasAcceptedForTestingIndicators = data.samples?.some((sample) =>
      sample.indicators?.some(
        (ind) =>
          ind.approvalStatus === IndicatorApprovalStatus.AcceptedForTesting,
      ),
    );
    const shouldShowSendSample =
      canSendSample(data.status) ||
      (hasAcceptedForTestingIndicators &&
        data.status !== TestRequestStatus.SampleSent &&
        data.status !== TestRequestStatus.InProgress &&
        data.status !== TestRequestStatus.Completed &&
        data.status !== TestRequestStatus.Cancelled);

    if (shouldShowSendSample && canSendSampleAction) {
      const sendSampleButton = (
        <Button
          key="send-sample"
          type="primary"
          onClick={onSendSample}
          loading={sendingSample}
          disabled={!isOnline}
        >
          Gửi mẫu
        </Button>
      );
      buttons.push(
        !isOnline ? (
          <Tooltip key="send-sample-tooltip" title="Không khả dụng khi offline">
            {sendSampleButton}
          </Tooltip>
        ) : (
          sendSampleButton
        ),
      );
    }

    // Gửi kết quả - khi status = Approved
    if (data.status === TestRequestStatus.Approved) {
      const sendResultButton = (
        <Button
          key="send-result"
          type="primary"
          onClick={onSendResult}
          disabled={!isOnline}
        >
          Gửi kết quả
        </Button>
      );
      buttons.push(
        !isOnline ? (
          <Tooltip key="send-result-tooltip" title="Không khả dụng khi offline">
            {sendResultButton}
          </Tooltip>
        ) : (
          sendResultButton
        ),
      );
    }

    // Hoàn thành - khi status = ResultSent
    if (canComplete(data.status)) {
      const completeButton = (
        <Button
          key="complete"
          type="primary"
          onClick={onComplete}
          disabled={!isOnline}
        >
          Hoàn thành
        </Button>
      );
      buttons.push(
        !isOnline ? (
          <Tooltip key="complete-tooltip" title="Không khả dụng khi offline">
            {completeButton}
          </Tooltip>
        ) : (
          completeButton
        ),
      );
    }

    // In phiếu bàn giao (BM03 - Sổ quản lý mẫu) - BPGN
    // Chỉ in + ghi lịch sử, không đổi trạng thái
    if (
      (data.status === TestRequestStatus.ReportPublished ||
        data.status === TestRequestStatus.PartialResultSent ||
        data.status === TestRequestStatus.Completed) &&
      onPrintHandover
    ) {
      buttons.push(
        !isOnline ? (
          <Tooltip
            key="print-handover-tooltip"
            title="Không khả dụng khi offline"
          >
            <PrintHandoverButton onSubmit={onPrintHandover} disabled />
          </Tooltip>
        ) : (
          <PrintHandoverButton key="print-handover" onSubmit={onPrintHandover} />
        ),
      );
    }

    // === 2. IN PHIẾU TN (ưu tiên trung bình) ===

    // In phiếu TN - chỉ admin hoặc SampleReceiver mới thấy
    if (canPrintTestRequest) {
      const printButton = (
        <Button
          key="print"
          icon={<FileTextOutlined />}
          onClick={onPrintTestRequest}
          loading={printingTestRequest}
          disabled={!isOnline}
        >
          In phiếu TN
        </Button>
      );
      buttons.push(
        !isOnline ? (
          <Tooltip key="print-tooltip" title="Không khả dụng khi offline">
            {printButton}
          </Tooltip>
        ) : (
          printButton
        ),
      );
    }

    // === 3. IN KẾT QUẢ (ưu tiên thấp hơn) ===

    // In kết quả - hiển thị từ trạng thái PendingApproval trở đi, chỉ khi có quyền "In báo cáo"
    if (
      canPrintResult &&
      (data.status === TestRequestStatus.PendingApproval ||
        data.status === TestRequestStatus.Approved ||
        data.status === TestRequestStatus.ResultSent ||
        data.status === TestRequestStatus.Completed)
    ) {
      const printSingleButton = (
        <Button
          key="print-single"
          icon={<PrinterOutlined />}
          onClick={onPrintSingle}
          disabled={!canPrint || !isOnline}
        >
          In kết quả
        </Button>
      );
      buttons.push(
        !isOnline ? (
          <Tooltip
            key="print-single-tooltip"
            title="Không khả dụng khi offline"
          >
            {printSingleButton}
          </Tooltip>
        ) : (
          printSingleButton
        ),
      );

      // "In KQ Hỗn hợp" đã ẩn — in gộp nhiều mẫu dùng template QT.10-BM02
    }

    // === 4. HỦY YÊU CẦU (danger - cuối cùng) ===

    // Hủy yêu cầu - hiển thị ở tất cả status trừ Completed, ResultSent và Cancelled VÀ có quyền cancel
    if (canCancelRequest(data.status) && canCancelAction) {
      const cancelButton = (
        <Button
          key="cancel-request"
          danger
          onClick={onCancelRequest}
          loading={cancellingRequest}
          disabled={!isOnline}
        >
          Hủy yêu cầu
        </Button>
      );
      buttons.push(
        !isOnline ? (
          <Tooltip
            key="cancel-request-tooltip"
            title="Không khả dụng khi offline"
          >
            {cancelButton}
          </Tooltip>
        ) : (
          cancelButton
        ),
      );
    }

    return buttons.length > 0 ? <Space wrap>{buttons}</Space> : null;
  };

  const sampleColumns: ColumnsType<TestRequestSampleDto> = getSampleColumns({
    onViewImages: onViewSampleImages,
    isTestRequestCancelled: isCancelledRequest(data.status),
    showSamplingAddress: (data.samples || []).some((s) => s.samplingAddress?.trim()),
    showExtraCodes: hasSampleExtraCodes(data.samples),
  });

  return (
    <div className="test-request-detail">
      {/* Back button and Process Timeline */}
      <div
        style={{
          marginBottom: 16,
          display: "flex",
          justifyContent: "space-between",
          alignItems: "center",
        }}
      >
        <Button
          icon={<ArrowLeftOutlined />}
          onClick={() => navigate(PATH_ROUTES.testRequests.index)}
        >
          Quay lại
        </Button>
        <Button icon={<HistoryOutlined />} onClick={onOpenProcessTimeline}>
          Xem tiến trình
        </Button>
      </div>

      <Card
        className="list-card"
        title={
          <div className="card-header-flex">
            <Space wrap>
              <span>Chi tiết yêu cầu thử nghiệm</span>
              {getWorkflowStatusTag(data)}
              <Tag
                className={`payment-status-tag ${getPaymentStatusTagClass(data)}`}
                style={getPaymentStatusTagStyle(data)}
              >
                {getPaymentStatusTagLabel(data)}
              </Tag>
            </Space>
            <Space wrap>
              {renderActionButtons()}
              {canEditTestRequest(data.status) &&
                !isCancelledRequest(data.status) &&
                canEditRequest && (
                  <Button
                    type="primary"
                    icon={<EditOutlined />}
                    onClick={() => navigate(PATH_ROUTES.testRequests.edit(id))}
                  >
                    Chỉnh sửa
                  </Button>
                )}
            </Space>
          </div>
        }
      >
        {/* Thông báo khi có thay đổi đang chờ phê duyệt */}
        {data.status === TestRequestStatus.PendingChangeApproval && (
          <Alert
            message="Có thay đổi đang chờ phê duyệt"
            description="Dữ liệu hiển thị bên dưới là dữ liệu gốc trước khi thay đổi. Vui lòng vào trang 'Quản lý báo cáo kết quả' để phê duyệt hoặc từ chối các thay đổi."
            type="warning"
            showIcon
            style={{ marginBottom: 16 }}
          />
        )}

        {/* Thông báo khi đang offline hoặc xem dữ liệu cache */}
        {!isOnline && (
          <Alert
            message={
              <Space>
                <CloudOutlined />
                <span>
                  Bạn đang offline. Một số thao tác sẽ không khả dụng.
                </span>
              </Space>
            }
            type="warning"
            showIcon={false}
            style={{ marginBottom: 16 }}
          />
        )}

        {data.syncStatus === "failed" && (
          <Alert
            data-testid="sync-failed-alert"
            type="error"
            showIcon
            style={{ marginBottom: 16 }}
            message="Phiếu tạo offline chưa đồng bộ được lên máy chủ"
            description={
              <Space direction="vertical">
                <span>Lỗi: {data.syncError || "Không xác định"}</span>
                <span>Phiếu vẫn được lưu trên máy này. Sửa lỗi (nếu cần) rồi thử đồng bộ lại.</span>
              </Space>
            }
            action={
              <Space direction="vertical">
                {isOnline && onRetrySync && <RetrySyncButton onSubmit={onRetrySync} />}
                {onDiscardOffline && (
                  <Popconfirm
                    title="Xóa phiếu tạo offline này?"
                    description="Phiếu chưa lên máy chủ, xóa rồi sẽ không khôi phục được."
                    okText="Xóa"
                    okButtonProps={{ danger: true }}
                    cancelText="Hủy"
                    onConfirm={onDiscardOffline}
                  >
                    <Button size="small" data-testid="discard-offline-button">
                      Xóa phiếu này
                    </Button>
                  </Popconfirm>
                )}
              </Space>
            }
          />
        )}

        {(data.syncStatus === "pending" || data.syncStatus === "syncing") && (
          <Alert
            data-testid="sync-pending-alert"
            type="warning"
            showIcon
            style={{ marginBottom: 16 }}
            message={
              isOnline
                ? "Phiếu tạo offline đang được đồng bộ lên máy chủ..."
                : "Phiếu tạo offline - sẽ tự đồng bộ khi có mạng"
            }
          />
        )}

        {isOfflineData && isOnline && !data.syncStatus && (
          <Alert
            message={
              <Space>
                <CloudOutlined />
                <span>
                  Đang xem dữ liệu đã lưu trong bộ nhớ đệm. Thông tin có thể
                  chưa được cập nhật.
                </span>
              </Space>
            }
            type="info"
            showIcon={false}
            style={{ marginBottom: 16 }}
          />
        )}

        {/* Thông tin hợp đồng / Khách hàng / Loại hình mẫu */}
        <div className="detail-sections-row">
          <div className="detail-sections-flex">
            <ContractInfoSection data={data} />
          </div>
          <div className="detail-sections-flex">
            <CustomerInfoSection data={data} />
          </div>
          <div className="detail-sections-fixed">
            <SampleTypeSection data={data} />
          </div>
        </div>

        {/* Bảng mẫu */}
        <Card
          className="list-card"
          title={
            <span>
              Thông tin mẫu (
              {data.totalSampleCount || data.samples?.length || 0} mẫu)
            </span>
          }
          style={{ marginBottom: 24 }}
          styles={{ body: { padding: 0 } }}
        >
          <Table
            dataSource={sortedSamples}
            columns={sampleColumns}
            rowKey="id"
            pagination={false}
            scroll={{ x: 1600 }}
            size="small"
            bordered
            locale={{ emptyText: "Không có mẫu nào" }}
          />
        </Card>

        {/* Layout: Yêu cầu bên trái, Chi phí bên phải */}
        <div className="detail-bottom-row">
          <div className="detail-bottom-left">
            <CustomerRequirementsSection data={data} />
            <RecipientInvoiceSection data={data} />
            {/* Yêu cầu phương pháp đã bỏ khỏi form mới — chỉ hiện ở phiếu cũ có chọn PP theo KH */}
            {(data.methodCustomer || data.methodCustomerDetail?.trim()) && (
              <MethodRequirementsSection data={data} />
            )}
          </div>
          <div className="detail-bottom-right">
            <CostInfoSection
              data={data}
              onViewCostHistory={onViewCostHistory}
            />
          </div>
        </div>

        {/* Hình ảnh gửi bưu điện */}
        <PostalImagesSection data={data} />

        {/* Thông tin hệ thống */}
        <div style={{ background: "#FAFAFA", borderRadius: 8, padding: 16 }}>
          <Descriptions size="small" column={{ xs: 1, md: 2 }}>
            <Descriptions.Item label="Ngày tạo">
              {data.creationTime
                ? dayjs(data.creationTime).format("DD/MM/YYYY HH:mm:ss")
                : "-"}
            </Descriptions.Item>
            <Descriptions.Item label="Cập nhật lần cuối">
              {data.lastModificationTime
                ? dayjs(data.lastModificationTime).format("DD/MM/YYYY HH:mm:ss")
                : "-"}
            </Descriptions.Item>
            {onViewDeliveryHistory && (
              <Descriptions.Item label="Phiếu bàn giao">
                <Button
                  type="link"
                  size="small"
                  icon={<HistoryOutlined />}
                  onClick={onViewDeliveryHistory}
                  style={{ padding: 0, height: "auto" }}
                >
                  Lịch sử in
                </Button>
              </Descriptions.Item>
            )}
          </Descriptions>
        </div>
      </Card>
    </div>
  );
};

export default TestRequestDetailContainer;
