import React from "react";
import { Button, Collapse, Alert, Spin, Card, Tooltip, Row, Col, Empty } from "antd";
import type { FormInstance } from "antd";
import {
  ArrowLeftOutlined,
  WarningOutlined,
} from "../../../components/common/Icon";
import {
  TestingDetailDto,
  TestingIndicatorDto,
  TestingSampleDto,
  TestingFilesDto,
} from "../../../types/testing";
import { TestRequestStatus } from "../../../types/testRequest";
import { MethodLookupDto } from "../../../types/laboratoryTask";
import RejectionHistoryModal from "./RejectionHistoryModal";
import CannotTestModal from "./CannotTestModal";
import { TestingDetailHeader, TestingOverviewSection } from "./sections";
import TrialHistoryModal from "../../TaskManagement/components/SampleTrials/TrialHistoryModal";
import { TestingFilesDrawer } from "../../../components/TestingFiles";
import TrialFilterBar, { TrialStatusFilter } from "./SampleTrials/TrialFilterBar";
import TrialBulkBar from "./SampleTrials/TrialBulkBar";
import { TrialSamplePanelContent, TrialSamplePanelHeader } from "./SampleTrials/TrialSamplePanel";
import type { ResultOption } from "./SampleTrials/TrialInputs";
import type { TrialValues } from "./SampleTrials/utils";

export interface TrialHistoryTarget {
  indicator: TestingIndicatorDto;
  sampleTitle: string;
}

export interface TestingFilesDrawerTarget {
  open: boolean;
  focusSampleId: string | null;
  canEdit: boolean;
  editableSampleIds: ReadonlySet<string>;
  canViewHistory: boolean;
}

export interface TestingFilesState {
  files: TestingFilesDto | null;
  loading: boolean;
  reload: () => Promise<void>;
}

export interface TestingDetailContainerProps {
  detail: TestingDetailDto | null;
  taskId: string;
  loading: boolean;
  isUrgent: boolean;
  sortedSamples: TestingSampleDto[];
  activeKeys: string[];
  /** Có quyền thực hiện thao tác (nhập/sửa/gửi kết quả) theo Permission Matrix */
  canPerformActions: boolean;
  isTestRequestCancelled: boolean;
  /** Danh sách phương pháp từ master data cho dropdown chọn PP */
  methods: MethodLookupDto[];
  /** Các chỉ tiêu đang lưu PP */
  savingIndicatorIds: string[];
  indicatorVisibleColumns: string[];
  getResultOptionsForIndicator: (indicatorId: string, specimenTypeId?: string) => ResultOption[];
  onIndicatorVisibleColumnsChange: (keys: string[]) => void;
  onBack: () => void;
  onCollapseChange: (keys: string[]) => void;
  onMethodChange: (indicatorId: string, methodId: string | null) => void;
  onUnitChange: (indicatorId: string, unit: string | null) => void;

  // Lọc
  /** Mẫu sau khi lọc — dùng cho Collapse (tổng quan vẫn dùng sortedSamples) */
  filteredSamples: TestingSampleDto[];
  indicatorFilter: string[];
  indicatorFilterOptions: { value: string; label: string }[];
  statusFilter: TrialStatusFilter;
  shownIndicatorCount: number;
  totalIndicatorCount: number;
  onIndicatorFilterChange: (values: string[]) => void;
  onStatusFilterChange: (value: TrialStatusFilter) => void;
  onClearFilters: () => void;
  /** Tất cả mẫu đang hiển thị đều đang mở */
  allSamplesExpanded: boolean;
  onToggleExpandAll: () => void;

  // Chọn + thao tác mẫu thử
  getSelectedTrialIds: (sampleId: string) => string[];
  reopenedTrialIds: Set<string>;
  selectableTrialCount: number;
  isAllSelected: boolean;
  selectedTrialCount: number;
  selectedSampleCount: number;
  selectedIndicatorCount: number;
  dateEditableCount: number;
  sendableCount: number;
  reopenableCount: number;
  notice?: string;
  onCloseNotice: () => void;
  onSelectTrials: (sampleId: string, trialIds: string[], checked: boolean) => void;
  onToggleSelectAll: () => void;
  onSaveTrial: (trialId: string, patch: Partial<TrialValues>) => void;
  onSubmitTrials: (trialIds: string[]) => Promise<void>;
  onReopenTrials: (trialIds: string[]) => void;
  onSubmitSelected: () => Promise<void>;
  onReopenSelected: () => void;
  onBulkTestDate: (date: string) => void;

  // Đổi PP hàng loạt
  methodEditableCount: number;
  methodSelectModalOpen: boolean;
  bulkMethodLoading: boolean;
  methodSelectForm: FormInstance;
  onOpenMethodModal: () => void;
  onCloseMethodModal: () => void;
  onBulkMethodConfirm: () => void;

  // Modal
  historyModal: { visible: boolean; indicatorId: string; indicatorName: string };
  cannotTestModal: { visible: boolean; indicatorId: string; indicatorName: string };
  trialHistory?: TrialHistoryTarget;
  testingFiles: TestingFilesState;
  filesDrawer: TestingFilesDrawerTarget;
  onShowRejectionHistory: (indicatorId: string, indicatorName: string) => void;
  onCloseHistoryModal: () => void;
  onShowCannotTestModal: (indicatorId: string, indicatorName: string) => void;
  onCloseCannotTestModal: () => void;
  onCannotTestSuccess: () => void;
  onOpenTrialHistory: (indicator: TestingIndicatorDto) => void;
  onCloseTrialHistory: () => void;
  onOpenFiles: (sampleId: string) => void;
  onCloseFiles: () => void;
}

const TestingDetailContainer: React.FC<TestingDetailContainerProps> = ({
  detail,
  taskId,
  loading,
  isUrgent,
  sortedSamples,
  activeKeys,
  canPerformActions,
  isTestRequestCancelled,
  methods,
  savingIndicatorIds,
  indicatorVisibleColumns,
  getResultOptionsForIndicator,
  onIndicatorVisibleColumnsChange,
  onBack,
  onCollapseChange,
  onMethodChange,
  onUnitChange,
  filteredSamples,
  indicatorFilter,
  indicatorFilterOptions,
  statusFilter,
  shownIndicatorCount,
  totalIndicatorCount,
  onIndicatorFilterChange,
  onStatusFilterChange,
  onClearFilters,
  allSamplesExpanded,
  onToggleExpandAll,
  getSelectedTrialIds,
  reopenedTrialIds,
  selectableTrialCount,
  isAllSelected,
  selectedTrialCount,
  selectedSampleCount,
  selectedIndicatorCount,
  dateEditableCount,
  sendableCount,
  reopenableCount,
  notice,
  onCloseNotice,
  onSelectTrials,
  onToggleSelectAll,
  onSaveTrial,
  onSubmitTrials,
  onReopenTrials,
  onSubmitSelected,
  onReopenSelected,
  onBulkTestDate,
  methodEditableCount,
  methodSelectModalOpen,
  bulkMethodLoading,
  methodSelectForm,
  onOpenMethodModal,
  onCloseMethodModal,
  onBulkMethodConfirm,
  historyModal,
  cannotTestModal,
  trialHistory,
  testingFiles,
  filesDrawer,
  onShowRejectionHistory,
  onCloseHistoryModal,
  onShowCannotTestModal,
  onCloseCannotTestModal,
  onCannotTestSuccess,
  onOpenTrialHistory,
  onCloseTrialHistory,
  onOpenFiles,
  onCloseFiles,
}) => {
  if (loading) {
    return (
      <div style={{ textAlign: "center", padding: 50 }}>
        <Spin size="large" />
      </div>
    );
  }

  if (!detail) {
    return (
      <Card>
        <Alert
          message="Không tìm thấy thông tin"
          description="Không thể tải thông tin xét nghiệm"
          type="error"
        />
      </Card>
    );
  }

  return (
    <div>
      {/* Back Button */}
      <div style={{ marginBottom: 16 }}>
        <Tooltip title="Quay lại">
          <Button shape="circle" icon={<ArrowLeftOutlined />} onClick={onBack} />
        </Tooltip>
      </div>

      {/* Alert khi phiếu yêu cầu đã bị hủy */}
      {detail.testRequestStatus === TestRequestStatus.Cancelled && (
        <Alert
          message="Phiếu yêu cầu đã bị hủy"
          description="Phiếu yêu cầu đã bị hủy. Không thể thực hiện bất kỳ thao tác nào."
          type="error"
          showIcon
          style={{ marginBottom: 16 }}
        />
      )}

      {/* TNV chưa được ủy quyền năng lực cho chỉ tiêu nào của mình → chỉ xem */}
      {detail.lacksCompetency && (
        <Alert
          message="Bạn chỉ có quyền xem"
          description="Bạn chưa được ủy quyền năng lực thử nghiệm (nền mẫu – chỉ tiêu – phương pháp) cho các chỉ tiêu được giao, hoặc ủy quyền đã hết hạn / bị thu hồi. Liên hệ quản lý để được khai báo năng lực thử nghiệm."
          type="warning"
          showIcon
          style={{ marginBottom: 16 }}
        />
      )}

      {/* Urgent Alert */}
      {isUrgent && (
        <Alert
          message="Cảnh báo"
          description="Ngày yêu cầu hoàn thành còn ≤3 ngày!"
          type="warning"
          showIcon
          icon={<WarningOutlined />}
          style={{ marginBottom: 16 }}
        />
      )}

      <Card>
        {/* Header + Overview Info — nằm ngang 2 cột */}
        <Row gutter={16} align="stretch">
          <Col xs={24} md={8} style={{ display: "flex", flexDirection: "column" }}>
            <TestingDetailHeader detail={detail} />
          </Col>
          <Col xs={24} md={16} style={{ display: "flex", flexDirection: "column" }}>
            <TestingOverviewSection
              detail={detail}
              sortedSamples={sortedSamples}
              isUrgent={isUrgent}
              indicatorVisibleColumns={indicatorVisibleColumns}
              onIndicatorVisibleColumnsChange={onIndicatorVisibleColumnsChange}
            />
          </Col>
        </Row>

        {/* Lọc + thao tác hàng loạt theo mẫu thử */}
        <div
          style={{
            marginTop: 16,
            marginBottom: 16,
            padding: "10px 16px",
            boxShadow: "0px 2px 8px 0px rgba(0, 0, 0, 0.08)",
            borderRadius: 12,
          }}
        >
          <TrialFilterBar
            indicatorFilter={indicatorFilter}
            indicatorFilterOptions={indicatorFilterOptions}
            onIndicatorFilterChange={onIndicatorFilterChange}
            statusFilter={statusFilter}
            onStatusFilterChange={onStatusFilterChange}
            shownIndicatorCount={shownIndicatorCount}
            totalIndicatorCount={totalIndicatorCount}
            onClearFilters={onClearFilters}
            allExpanded={allSamplesExpanded}
            canToggleExpand={filteredSamples.length > 0}
            onToggleExpandAll={onToggleExpandAll}
          />
          {canPerformActions && (
            <TrialBulkBar
              selectableTrialCount={selectableTrialCount}
              allSelected={isAllSelected}
              selectedTrialCount={selectedTrialCount}
              selectedSampleCount={selectedSampleCount}
              selectedIndicatorCount={selectedIndicatorCount}
              onToggleSelectAll={onToggleSelectAll}
              onBulkTestDate={onBulkTestDate}
              dateEditableCount={dateEditableCount}
              methods={methods}
              methodEditableCount={methodEditableCount}
              methodModalOpen={methodSelectModalOpen}
              bulkMethodLoading={bulkMethodLoading}
              methodForm={methodSelectForm}
              onOpenMethodModal={onOpenMethodModal}
              onCloseMethodModal={onCloseMethodModal}
              onConfirmMethod={onBulkMethodConfirm}
              sendableCount={sendableCount}
              reopenableCount={reopenableCount}
              onSubmitSelected={onSubmitSelected}
              onReopenSelected={onReopenSelected}
              notice={notice}
              onCloseNotice={onCloseNotice}
            />
          )}
        </div>

        {/* Sample Panels */}
        {filteredSamples.length === 0 ? (
          <Empty description="Không có chỉ tiêu phù hợp bộ lọc" />
        ) : (
          <Collapse
            className="testing-detail-collapse"
            activeKey={activeKeys}
            onChange={(keys) => onCollapseChange(keys as string[])}
            expandIconPosition="start"
            items={filteredSamples.map((sample) => {
              const selectedTrialIds = getSelectedTrialIds(sample.sampleId);
              return {
                key: sample.sampleId,
                label: (
                  <TrialSamplePanelHeader
                    sample={sample}
                    selectedTrialIds={selectedTrialIds}
                    reopenedTrialIds={reopenedTrialIds}
                    canPerformActions={canPerformActions}
                    testingFiles={testingFiles.files}
                    onOpenFiles={onOpenFiles}
                    onSubmitTrials={onSubmitTrials}
                  />
                ),
                children: (
                  <TrialSamplePanelContent
                    sample={sample}
                    selectedTrialIds={selectedTrialIds}
                    reopenedTrialIds={reopenedTrialIds}
                    isUrgent={isUrgent}
                    canPerformActions={canPerformActions}
                    isTestRequestCancelled={isTestRequestCancelled}
                    methods={methods}
                    savingIndicatorIds={savingIndicatorIds}
                    visibleColumns={indicatorVisibleColumns}
                    getResultOptionsForIndicator={getResultOptionsForIndicator}
                    onSelectTrials={onSelectTrials}
                    onMethodChange={onMethodChange}
                    onUnitChange={onUnitChange}
                    onSaveTrial={onSaveTrial}
                    onSubmitTrials={onSubmitTrials}
                    onReopenTrials={onReopenTrials}
                    onOpenHistory={onOpenTrialHistory}
                    onShowRejectionHistory={onShowRejectionHistory}
                    onShowCannotTestModal={onShowCannotTestModal}
                  />
                ),
              };
            })}
          />
        )}
      </Card>

      {/* Lịch sử từ chối theo chỉ tiêu */}
      <RejectionHistoryModal
        visible={historyModal.visible}
        indicatorId={historyModal.indicatorId}
        indicatorName={historyModal.indicatorName}
        onClose={onCloseHistoryModal}
      />

      {/* Không thể thử nghiệm */}
      <CannotTestModal
        visible={cannotTestModal.visible}
        taskId={taskId}
        indicatorId={cannotTestModal.indicatorId}
        indicatorName={cannotTestModal.indicatorName}
        onCancel={onCloseCannotTestModal}
        onSuccess={onCannotTestSuccess}
      />

      {/* Lịch sử thử nghiệm theo mẫu thử */}
      <TrialHistoryModal
        indicator={trialHistory?.indicator}
        sampleTitle={trialHistory?.sampleTitle}
        onClose={onCloseTrialHistory}
      />

      {/* Tài liệu thử nghiệm: tài liệu + hình trước / sau TN (chung + theo mẫu) */}
      <TestingFilesDrawer
        open={filesDrawer.open}
        taskId={taskId}
        focusSampleId={filesDrawer.focusSampleId}
        files={testingFiles.files}
        loading={testingFiles.loading}
        onReload={testingFiles.reload}
        canEdit={filesDrawer.canEdit}
        editableSampleIds={filesDrawer.editableSampleIds}
        canViewHistory={filesDrawer.canViewHistory}
        historyScope="Testing"
        onClose={onCloseFiles}
      />
    </div>
  );
};

export default TestingDetailContainer;
