import React, { useState, useEffect, useCallback, useMemo, useRef } from "react";
import { useParams, useNavigate, useSearchParams } from "react-router-dom";
import {
  Card,
  Button,
  Space,
  Tag,
  Typography,
  Spin,
  message,
  Row,
  Col,
  Alert,
  Tooltip,
  Tabs,
  Badge,
} from "antd";

import StatusTag from "../../components/common/StatusTag";
import {
  ArrowLeftOutlined,
  PrinterOutlined,
  SafetyCertificateOutlined,
  CheckCircleOutlined,
} from "../../components/common/Icon";
import { qualityManagementService } from "../../services/qualityManagementService";
import { formatDate } from "../../utils/formatters";
import { buildSubParentIndex } from "../../utils/subIndicatorParent";
import {
  QualityManagementTaskDto,
  QualityManagementIndicatorDto,
  QualityManagementStatus,
  QualityManagementStatusLabels,
  QualityManagementStatusColors,
  QualityTaskType,
  QualityIndicatorApprovalStatus,
} from "../../types/qualityManagement";
import { TestRequestStatus } from "../../types/testRequest";
import IndicatorTable from "./components/IndicatorTable";
import {
  countReportStatuses,
  filterReportVisibleIndicators,
  ReportStatus,
  ReportStatusColors,
  ReportStatusLabels,
} from "./components/reportStatus";
import PrintModal from "./components/PrintModal";
import PrintMixedModal from "./components/PrintMixedModal";
import { PATH_ROUTES } from "../../constants";
import { authService } from "../../services/authService";
import { ROLES } from "../../constants/roles";
import { useActionPermission } from "../../hooks/useActionPermission";
import { useReportVersions } from "./ReportVersions/useReportVersions";
import ReportVersionView from "./ReportVersions/ReportVersionView";

import "../../styles/ListCard.css";
import "./QualityManagement.css";

const { Title, Text } = Typography;

// QLCL không còn duyệt kết quả: QLKT duyệt + gửi là chỉ tiêu tự động "đã duyệt" (BE).
// Trang chi tiết chỉ còn xem + In kết quả, danh sách chỉ tiêu là lịch sử báo cáo đã xuất.
const INDICATORS_TAB = "indicators";
const VERSIONS_TAB = "versions";

const QualityManagementDetail: React.FC = () => {
  const { id } = useParams<{ id: string }>();
  // Quyền "In báo cáo" (TestResults.Print) — không có thì ẩn nút "In kết quả" ở header
  const { canAll: canPrintResult } = useActionPermission("qualityManagement", "printResult");
  const navigate = useNavigate();

  // QLKT không được xem tên khách hàng (đảm bảo duyệt khách quan)
  const isQLKT = authService.getUserRoles().includes(ROLES.LAB_TECHNICAL_MANAGER);

  // State
  const [loading, setLoading] = useState(false);
  const [task, setTask] = useState<QualityManagementTaskDto | null>(null);

  // Modals
  const [printModalVisible, setPrintModalVisible] = useState(false);
  const [printMixedModalVisible, setPrintMixedModalVisible] = useState(false);

  // Load data
  const loadData = useCallback(async () => {
    if (!id) return;
    setLoading(true);
    try {
      const result = await qualityManagementService.getFullDetail(id);
      setTask(result);
    } catch (error) {
      console.error("Error loading task:", error);
      message.error("Không thể tải dữ liệu");
    } finally {
      setLoading(false);
    }
  }, [id]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  // Tab "Quản lý phiên bản báo cáo" — mỗi lần "In kết quả" tạo 1 phiên bản (chỉ task duyệt KQ)
  const reportVersions = useReportVersions(id, task?.taskType === QualityTaskType.ResultApproval);
  const reloadReportVersions = reportVersions.reload;
  const handlePrintSuccess = useCallback(() => {
    void loadData();
    void reloadReportVersions();
  }, [loadData, reloadReportVersions]);
  const pendingDestructionCount = reportVersions.data?.pendingDestructionCount ?? 0;

  // ?tab=versions (vd. từ việc "Tiêu hủy N phiên bản cũ" ở khung Việc cần làm) → mở thẳng tab phiên bản
  const [searchParams, setSearchParams] = useSearchParams();
  const tabParam = searchParams.get("tab");
  const [activeTab, setActiveTab] = useState<string>(() =>
    tabParam === VERSIONS_TAB ? VERSIONS_TAB : INDICATORS_TAB
  );
  // Ref: chỉ chạy khi ?tab= đổi; lần tải đầu do useReportVersions tự lo (tránh gọi API 2 lần)
  const reloadReportVersionsRef = useRef(reloadReportVersions);
  reloadReportVersionsRef.current = reloadReportVersions;
  useEffect(() => {
    if (tabParam !== VERSIONS_TAB) return;
    setActiveTab(VERSIONS_TAB);
    // Đang ở trang này mà bấm việc tiêu hủy → phiên bản có thể vừa đổi
    void reloadReportVersionsRef.current();
  }, [tabParam]);

  // Handlers
  const handleBack = () => {
    navigate(PATH_ROUTES.qualityManagement.index);
  };

  const handlePrintSingle = () => {
    setPrintModalVisible(true);
  };

  // Computed
  const qualityIndicators = useMemo(() => task?.indicators || [], [task]);
  // Chỉ hiện chỉ tiêu đã tới bước "Chờ duyệt KQ" (QLCV) trở đi — chưa có KQ / đang TN / huỷ → ẩn
  const displayIndicators = useMemo(
    () =>
      filterReportVisibleIndicators(
        task?.allIndicators && task.allIndicators.length > 0
          ? task.allIndicators
          : qualityIndicators,
      ),
    [task, qualityIndicators],
  );

  // In kết quả theo mẫu: mẫu còn chỉ tiêu chưa được QLKT duyệt thì không hiện trong modal In
  const { printableIndicators, notPrintableSampleCodes } = useMemo(() => {
    const notReady = new Set(task?.notReadyToPrintSampleIds ?? []);
    const printable: QualityManagementIndicatorDto[] = [];
    const hiddenCodes = new Set<string>();
    qualityIndicators.forEach((ind) => {
      if (!notReady.has(ind.sampleId)) {
        printable.push(ind);
      } else if (ind.approvalStatus === QualityIndicatorApprovalStatus.Approved) {
        // Chỉ báo mẫu lẽ ra đã hiện trong modal (có chỉ tiêu đã duyệt)
        hiddenCodes.add(ind.sampleCode || "");
      }
    });
    return {
      printableIndicators: printable,
      notPrintableSampleCodes: [...hiddenCodes].filter(Boolean).sort(),
    };
  }, [qualityIndicators, task?.notReadyToPrintSampleIds]);

  // Đếm theo chỉ tiêu phụ: bỏ dòng cha có con (chỉ là dòng nhóm).
  // Ghép chỉ tiêu phụ ↔ dòng cha (cùng mẫu + chỉ tiêu + PP; nhiều dòng cha → ưu tiên cùng nền mẫu)
  const {
    approvedCount,
    printedCount,
    notPrintedCount,
    waitingApprovalCount,
    rejectedCount,
  } = useMemo(() => {
      const isCountable = (
        list: QualityManagementIndicatorDto[],
      ): QualityManagementIndicatorDto[] => {
        const index = buildSubParentIndex(list);
        return list.filter(
          (ind) => ind.parentIndicatorId || !index.hasSubs(ind.id),
        );
      };
      const activeQuality = isCountable(qualityIndicators);
      const reportCounts = countReportStatuses(displayIndicators);
      return {
        approvedCount: activeQuality.filter(
          (ind) => ind.approvalStatus === QualityIndicatorApprovalStatus.Approved,
        ).length,
        printedCount: reportCounts.issuedCount,
        notPrintedCount: reportCounts.notIssuedCount,
        waitingApprovalCount: reportCounts.waitingApprovalCount,
        // Dữ liệu cũ: QLCL đã trả lại, QLKT chưa gửi lại
        rejectedCount: activeQuality.filter(
          (ind) => ind.approvalStatus === QualityIndicatorApprovalStatus.Rejected,
        ).length,
      };
    }, [qualityIndicators, displayIndicators]);

  // Check if test request is cancelled
  const isTestRequestCancelled = task?.testRequestStatus === TestRequestStatus.Cancelled;

  // In KQ: cho phép in nếu có ÍT NHẤT 1 chỉ tiêu đã duyệt (QLKT duyệt + gửi)
  const canPrint = approvedCount > 0;

  // Status tag
  const getStatusTag = (status: QualityManagementStatus) => (
    <StatusTag
      color={QualityManagementStatusColors[status]}
      style={{ fontSize: 14, padding: "2px 10px" }}
    >
      {QualityManagementStatusLabels[status]}
    </StatusTag>
  );

  if (loading && !task) {
    return (
      <div className="page-wrapper" style={{ textAlign: "center" }}>
        <Spin size="large" />
      </div>
    );
  }

  if (!task) {
    return (
      <div className="page-wrapper">
        <Alert type="error" message="Không tìm thấy dữ liệu" showIcon />
      </div>
    );
  }

  return (
    <div>
      {/* Back Button */}
      <div style={{ marginBottom: 16 }}>
        <Tooltip title="Quay lại">
          <Button
            shape="circle"
            icon={<ArrowLeftOutlined />}
            onClick={handleBack}
          />
        </Tooltip>
      </div>

      <Card
        className="list-card quality-detail-card"
        title={
          <Space align="center" wrap size={[8, 4]}>
            <SafetyCertificateOutlined />
            Quản lý báo cáo kết quả: {task.contractNumber}
            {getStatusTag(task.status)}
            {task.taskType === QualityTaskType.ChangeApproval && (
              <Tag color="orange">Phê duyệt thay đổi</Tag>
            )}
          </Space>
        }
        extra={
          <Space>
            {canPrintResult && (
              <Button
                icon={<PrinterOutlined />}
                onClick={handlePrintSingle}
                disabled={!canPrint}
              >
                In kết quả
              </Button>
            )}
            {/* "In KQ Hỗn hợp" đã ẩn — in gộp nhiều mẫu dùng template QT.10-BM02 */}
          </Space>
        }
      >
        {/* Task Info */}
        <Card
          size="small"
          style={{
            marginBottom: 16,
            background: "#FAFAFA",
            borderColor: "#D9D9D9",
          }}
        >
          <Title level={5} style={{ margin: "0 0 16px 0" }}>
            Thông tin hợp đồng
          </Title>
          <Row gutter={[48, 12]}>
            <Col xs={24} md={12}>
              <div
                style={{ display: "flex", flexDirection: "column", gap: 12 }}
              >
                {!isQLKT && (
                <Row>
                  <Col flex="150px">
                    <Text type="secondary">Khách hàng:</Text>
                  </Col>
                  <Col flex="auto">
                    <Text>{task.customerName || "-"}</Text>
                  </Col>
                </Row>
                )}
                <Row>
                  <Col flex="150px">
                    <Text type="secondary">Tổng mẫu:</Text>
                  </Col>
                  <Col flex="auto">
                    <Text>{task.totalSampleCount}</Text>
                  </Col>
                </Row>
                <Row>
                  <Col flex="150px">
                    <Text type="secondary">Tổng chỉ tiêu:</Text>
                  </Col>
                  <Col flex="auto">
                    <Text>{task.totalIndicatorCount}</Text>
                  </Col>
                </Row>
                <Row>
                  <Col flex="150px">
                    <Text type="secondary">Phòng:</Text>
                  </Col>
                  <Col flex="auto">
                    <Text>{task.laboratoryNames || "-"}</Text>
                  </Col>
                </Row>
                <Row>
                  <Col flex="150px">
                    <Text type="secondary">Ngày chuyển đi:</Text>
                  </Col>
                  <Col flex="auto">
                    <Text>{formatDate(task.transferDate)}</Text>
                  </Col>
                </Row>
              </div>
            </Col>
            <Col xs={24} md={12}>
              <div
                style={{ display: "flex", flexDirection: "column", gap: 12 }}
              >
                <Row>
                  <Col flex="150px">
                    <Text type="secondary">Ngày YC xong:</Text>
                  </Col>
                  <Col flex="auto">
                    <Text>{formatDate(task.requestCompletionDate)}</Text>
                  </Col>
                </Row>
                <Row>
                  <Col flex="150px">
                    <Text type="secondary">Ngày giao BPGN:</Text>
                  </Col>
                  <Col flex="auto">
                    <Text>{formatDate(task.handoverDate)}</Text>
                  </Col>
                </Row>
                <Row>
                  <Col flex="150px">
                    <Text type="secondary">Người giao BPGN:</Text>
                  </Col>
                  <Col flex="auto">
                    <Text>{task.handoverByUserName || "-"}</Text>
                  </Col>
                </Row>
                <Row>
                  <Col flex="150px">
                    <Text type="secondary">QLKT:</Text>
                  </Col>
                  <Col flex="auto">
                    <Text>{task.technicalManagerNames || "-"}</Text>
                  </Col>
                </Row>
              </div>
            </Col>
          </Row>
        </Card>

        {/* Alert khi phiếu yêu cầu đã bị hủy */}
        {isTestRequestCancelled && (
          <Alert
            message="Phiếu yêu cầu đã bị hủy"
            description="Phiếu yêu cầu đã bị hủy. Không thể thực hiện bất kỳ thao tác nào."
            type="error"
            showIcon
            style={{ marginBottom: 16 }}
          />
        )}

        {task.taskType === QualityTaskType.ResultApproval &&
          task.status === QualityManagementStatus.HandedOver && (
            <Alert
              type="info"
              message={`Đã giao BPGN${task.handoverNote ? ` - Ghi chú: ${task.handoverNote}` : ""}`}
              showIcon
              icon={<CheckCircleOutlined />}
              style={{ marginBottom: 16, padding: "4px 12px" }}
            />
          )}

        {/* Indicator Table + Phiên bản báo cáo (for ResultApproval tasks) */}
        {task.taskType === QualityTaskType.ResultApproval && (
          <Tabs
            activeKey={activeTab}
            onChange={(key) => {
              setActiveTab(key);
              // Giữ ?tab= khớp tab đang mở → bấm lại việc "Tiêu hủy phiên bản cũ" ở khung Việc cần làm vẫn chuyển tab
              setSearchParams(
                (prev) => {
                  const next = new URLSearchParams(prev);
                  if (key === VERSIONS_TAB) next.set("tab", VERSIONS_TAB);
                  else next.delete("tab");
                  return next;
                },
                { replace: true }
              );
              // Phiên bản có thể vừa được in ở PYC / máy khác
              if (key === VERSIONS_TAB) void reloadReportVersions();
            }}
            items={[
              {
                key: "indicators",
                label: "Danh sách chỉ tiêu",
                children: (
          <Card
            size="small"
            className="quality-indicator-card"
            style={{ overflow: "hidden" }}
            title={
              <Space wrap size={[8, 4]}>
                <span>Danh sách chỉ tiêu</span>
                <StatusTag color={ReportStatusColors[ReportStatus.Issued]}>
                  {printedCount} {ReportStatusLabels[ReportStatus.Issued]}
                </StatusTag>
                <StatusTag color={ReportStatusColors[ReportStatus.NotIssued]}>
                  {notPrintedCount} {ReportStatusLabels[ReportStatus.NotIssued]}
                </StatusTag>
                {waitingApprovalCount > 0 && (
                  <StatusTag
                    color={ReportStatusColors[ReportStatus.WaitingApproval]}
                  >
                    {waitingApprovalCount}{" "}
                    {ReportStatusLabels[ReportStatus.WaitingApproval]}
                  </StatusTag>
                )}
                {rejectedCount > 0 && (
                  <Tooltip title="Dữ liệu cũ: chỉ tiêu đã bị trả lại, chờ QLKT duyệt và gửi lại kết quả">
                    <StatusTag color="error">
                      {rejectedCount} Đã trả lại
                    </StatusTag>
                  </Tooltip>
                )}
              </Space>
            }
          >
            <IndicatorTable indicators={displayIndicators} />
          </Card>
                ),
              },
              {
                key: "versions",
                label: (
                  <Space size={6}>
                    <span>Quản lý phiên bản báo cáo</span>
                    {pendingDestructionCount > 0 && (
                      <Tooltip title={`${pendingDestructionCount} phiên bản chờ tiêu hủy`}>
                        <Badge count={pendingDestructionCount} size="small" />
                      </Tooltip>
                    )}
                  </Space>
                ),
                children: <ReportVersionView state={reportVersions} canManage={canPrintResult} />,
              },
            ]}
          />
        )}
      </Card>

      {/* In KQ đơn */}
      <PrintModal
        visible={printModalVisible}
        taskId={id!}
        testRequestId={task?.testRequestId}
        indicators={printableIndicators}
        notPrintableSampleCodes={notPrintableSampleCodes}
        onCancel={() => setPrintModalVisible(false)}
        onSuccess={handlePrintSuccess}
      />

      {/* In KQ hỗn hợp */}
      <PrintMixedModal
        visible={printMixedModalVisible}
        taskId={id!}
        testRequestId={task?.testRequestId}
        indicators={printableIndicators}
        notPrintableSampleCodes={notPrintableSampleCodes}
        onCancel={() => setPrintMixedModalVisible(false)}
        onSuccess={handlePrintSuccess}
      />
    </div>
  );
};

export default QualityManagementDetail;
