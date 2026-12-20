import React from "react";
import { Alert, Button, Segmented, Space, Tooltip } from "antd";
import { ReloadOutlined } from "../../../components/common/Icon";
import { ReportVersionStatus } from "../../../types/reportVersion";
import type { UseReportVersionsResult } from "./useReportVersions";
import ReportVersionTable from "./ReportVersionTable";
import ReportVersionHistoryModal from "./ReportVersionHistoryModal";
import ReportVersionReprintModal from "./ReportVersionReprintModal";
import { ReportVersionFilter, filterReportVersions } from "./utils";

export interface ReportVersionViewProps {
  state: UseReportVersionsResult;
  /** Quyền "In báo cáo" — In lại + Tiêu hủy */
  canManage: boolean;
}

/** Tab "Quản lý phiên bản báo cáo" (presentational) */
const ReportVersionView: React.FC<ReportVersionViewProps> = ({ state, canManage }) => {
  const { data, loading, filter } = state;
  const items = data?.items ?? [];
  const pendingCount = data?.pendingDestructionCount ?? 0;
  const versions = filterReportVersions(items, filter);

  const filterOptions: { label: string; value: ReportVersionFilter }[] = [
    { label: `Tất cả (${items.length})`, value: "all" },
    { label: `Đang hiệu lực (${data?.activeCount ?? 0})`, value: ReportVersionStatus.Active },
    { label: `Chờ tiêu hủy (${pendingCount})`, value: ReportVersionStatus.PendingDestruction },
    { label: `Đã tiêu hủy (${data?.destroyedCount ?? 0})`, value: ReportVersionStatus.Destroyed },
  ];

  return (
    <div>
      {pendingCount > 0 && (
        <Alert
          type="warning"
          showIcon
          style={{ marginBottom: 12 }}
          message={`Có ${pendingCount} phiên bản chờ tiêu hủy. Vui lòng thu hồi và tiêu hủy bản giấy, sau đó bấm "Tiêu hủy" để xác nhận.`}
        />
      )}

      <div
        style={{
          display: "flex",
          justifyContent: "space-between",
          alignItems: "center",
          gap: 8,
          flexWrap: "wrap",
          marginBottom: 12,
        }}
      >
        <div style={{ maxWidth: "100%", overflowX: "auto" }}>
          <Segmented<ReportVersionFilter>
            options={filterOptions}
            value={filter}
            onChange={(value) => state.setFilter(value)}
          />
        </div>
        <Space>
          <Tooltip title="Tải lại">
            <Button icon={<ReloadOutlined />} loading={loading} onClick={() => void state.reload()} />
          </Tooltip>
        </Space>
      </div>

      <ReportVersionTable
        versions={versions}
        loading={loading}
        hasAnyVersion={items.length > 0}
        canManage={canManage}
        onHistory={state.openHistory}
        onReprint={state.openReprint}
        onDestroy={state.confirmDestroy}
      />

      <ReportVersionHistoryModal history={state.history} onClose={state.closeHistory} />
      <ReportVersionReprintModal
        reprint={state.reprint}
        onChangeSamples={state.changeReprintSamples}
        onSubmit={state.submitReprint}
        onOpenFile={state.openReprintFile}
        onClose={state.closeReprint}
      />
    </div>
  );
};

export default ReportVersionView;
