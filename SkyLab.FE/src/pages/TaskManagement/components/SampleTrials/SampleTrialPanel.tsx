import React from "react";
import { Button, Popover, Space, Table, Tag, Typography } from "antd";
import type { ColumnsType } from "antd/es/table";
import { CheckOutlined, CloseOutlined, HistoryOutlined, TeamOutlined } from "../../../../components/common/Icon";
import AsyncSubmitButton from "../../../../components/common/AsyncSubmitButton";
import { MAX_RESULT_TAG_STYLE, shouldTagMaxResult } from "../../../../utils/sampleTrialMax";
import { IndicatorName } from "../../../../components/common";
import {
  LaboratoryTaskIndicatorDto,
  SampleTrialDto,
  SampleTrialStatus,
  UserLookupDto,
} from "../../../../types/laboratoryTask";
import TrialAssigneeCell, { TrialAssigneeCellProps } from "./TrialAssigneeCell";
import {
  formatDateOnly,
  formatDateTime,
  isTrialApprovable,
  isTrialAssignable,
  isTrialRejectable,
  isTrialResendable,
  isTrialSelectable,
  TRIAL_PROGRESS_META,
} from "./utils";

const { Text } = Typography;

export interface SampleTrialPanelProps {
  indicator: LaboratoryTaskIndicatorDto;
  technicians: UserLookupDto[];
  /** QLKT được phân công (task chưa chốt) */
  canAssign: boolean;
  /** QLKT được duyệt / từ chối KQ */
  canApprove: boolean;
  /** Phiếu yêu cầu bị huỷ → khoá hết */
  disabled?: boolean;
  selectedTrialIds: string[];
  onSelectTrials: (trialIds: string[], checked: boolean) => void;
  onAssignUser: TrialAssigneeCellProps["onAssignUser"];
  /** Duyệt (hoặc Gửi QLCL lại) các mẫu thử. Handler tự try/catch */
  onApproveTrials: (trialIds: string[]) => Promise<void>;
  /** Mở popup nhập lý do từ chối */
  onRejectTrials: (trialIds: string[]) => void;
  onOpenBulkAssign: (trialIds: string[]) => void;
  onOpenHistory: (indicator: LaboratoryTaskIndicatorDto) => void;
}

const RejectionComment: React.FC<{ trial: SampleTrialDto }> = ({ trial }) => (
  <div style={{ maxWidth: 320 }}>
    <div style={{ fontSize: 12, color: "#8c8c8c", marginBottom: 4 }}>
      {[trial.isRejectedByQuality ? "QLCL" : trial.rejectedByName, formatDateTime(trial.rejectedDate)]
        .filter(Boolean)
        .join(" - ")}
    </div>
    <div style={{ whiteSpace: "pre-wrap" }}>{trial.rejectionReason || "(Không có lý do)"}</div>
  </div>
);

/** Danh sách mẫu thử của 1 chỉ tiêu (dòng mở rộng trong bảng chỉ tiêu ở QLCV) */
const SampleTrialPanel: React.FC<SampleTrialPanelProps> = ({
  indicator,
  technicians,
  canAssign,
  canApprove,
  disabled = false,
  selectedTrialIds,
  onSelectTrials,
  onAssignUser,
  onApproveTrials,
  onRejectTrials,
  onOpenBulkAssign,
  onOpenHistory,
}) => {
  const trials = indicator.trials ?? [];
  const perms = { canAssign: canAssign && !disabled, canApprove: canApprove && !disabled };
  const selectableIds = trials.filter((t) => isTrialSelectable(indicator, t, perms)).map((t) => t.id);
  const assignableIds = trials.filter((t) => perms.canAssign && isTrialAssignable(indicator, t)).map((t) => t.id);
  const selectedSet = new Set(selectedTrialIds);

  // Lý do từ chối mới nhất (QLKT hoặc QLCL) hiện ngay trên lưới
  const latestRejected = trials
    .filter((t) => t.status === SampleTrialStatus.Rejected && t.rejectionReason)
    .sort((a, b) => (b.rejectedDate ?? "").localeCompare(a.rejectedDate ?? ""))[0];

  const tagMax = shouldTagMaxResult(trials);
  const columns: ColumnsType<SampleTrialDto> = [
    {
      title: "Mẫu thử",
      dataIndex: "code",
      width: 150,
      render: (code: string) => <Text strong>{code}</Text>,
    },
    {
      title: "Người thực hiện",
      key: "assignees",
      width: 280,
      render: (_, t) => (
        <TrialAssigneeCell
          trial={t}
          technicians={technicians}
          canAssign={perms.canAssign && isTrialAssignable(indicator, t)}
          onAssignUser={onAssignUser}
        />
      ),
    },
    {
      title: "Ngày thử nghiệm",
      dataIndex: "testDate",
      width: 120,
      render: (d?: string) => formatDateOnly(d) || <Text type="secondary">—</Text>,
    },
    {
      title: "Kết quả",
      dataIndex: "result",
      width: 140,
      render: (r: string | undefined, t) =>
        r?.trim() ? (
          // Tag KQ cao nhất cố định theo isMaxResult: đổi KQ hiển thị ở dropdown không dời tag
          <span style={tagMax && t.isMaxResult ? MAX_RESULT_TAG_STYLE : undefined}>{r}</span>
        ) : (
          <Text type="secondary">—</Text>
        ),
    },
    {
      title: "Thực hiện",
      dataIndex: "progress",
      width: 130,
      render: (_, t) => {
        const meta = TRIAL_PROGRESS_META[t.progress];
        return (
          <span style={{ color: meta.color, background: meta.bg, padding: "0 8px", borderRadius: 4, fontSize: 12, whiteSpace: "nowrap" }}>
            {meta.label}
          </span>
        );
      },
    },
    {
      title: "Duyệt KQ",
      key: "approve",
      width: 230,
      render: (_, t) => {
        const rejectBtn =
          perms.canApprove && isTrialRejectable(t) ? (
            <Button size="small" danger icon={<CloseOutlined />} onClick={() => onRejectTrials([t.id])}>
              Từ chối KQ
            </Button>
          ) : null;

        if (t.status === SampleTrialStatus.Approved) {
          return (
            <Space size={4} wrap>
              <Tag color="success" style={{ margin: 0 }}>
                Đã duyệt
              </Tag>
              {perms.canApprove && t.canReject && (
                <Button size="small" type="link" danger style={{ padding: 0 }} onClick={() => onRejectTrials([t.id])}>
                  Từ chối
                </Button>
              )}
            </Space>
          );
        }

        if (t.status === SampleTrialStatus.Rejected) {
          return (
            <Space size={4} wrap>
              <Tag color="error" style={{ margin: 0 }}>
                {t.isRejectedByQuality ? "QLCL từ chối" : "Từ chối"}
              </Tag>
              <Popover content={<RejectionComment trial={t} />} title="Lý do từ chối" trigger="click">
                <Button size="small" type="link" style={{ padding: 0 }}>
                  Xem comment
                </Button>
              </Popover>
              {perms.canApprove && isTrialResendable(t) && (
                <AsyncSubmitButton size="small" label="Gửi QLCL" onSubmit={() => onApproveTrials([t.id])} />
              )}
            </Space>
          );
        }

        if (t.status === SampleTrialStatus.Entered && perms.canApprove) {
          return (
            <Space size={4}>
              {rejectBtn}
              {isTrialApprovable(t) && (
                <AsyncSubmitButton
                  size="small"
                  icon={<CheckOutlined />}
                  label="Duyệt KQ"
                  onSubmit={() => onApproveTrials([t.id])}
                />
              )}
            </Space>
          );
        }

        return <Text type="secondary">—</Text>;
      },
    },
  ];

  const approvableIds = trials.filter((t) => perms.canApprove && isTrialApprovable(t)).map((t) => t.id);

  return (
    <div style={{ padding: "8px 8px 8px 0" }}>
      <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: 8, gap: 8 }}>
        <Space size={6}>
          <Text strong>
            <IndicatorName name={indicator.indicatorName ?? ""} formattedName={indicator.indicatorFormattedName} />
          </Text>
          <Text type="secondary">· {trials.length} mẫu thử</Text>
        </Space>
        <Space size={6}>
          {assignableIds.length > 0 && (
            <Button size="small" icon={<TeamOutlined />} onClick={() => onOpenBulkAssign(assignableIds)}>
              Phân công
            </Button>
          )}
          {approvableIds.length > 1 && (
            <AsyncSubmitButton
              size="small"
              icon={<CheckOutlined />}
              label={`Duyệt tất cả (${approvableIds.length})`}
              onSubmit={() => onApproveTrials(approvableIds)}
            />
          )}
          <Button size="small" icon={<HistoryOutlined />} onClick={() => onOpenHistory(indicator)}>
            Xem lịch sử
          </Button>
        </Space>
      </div>

      {latestRejected && (
        <div
          style={{
            marginBottom: 8,
            padding: "6px 10px",
            background: "#fff1f0",
            border: "1px solid #ffccc7",
            borderRadius: 6,
            fontSize: 13,
          }}
        >
          <Text type="danger" strong>
            {latestRejected.isRejectedByQuality ? "QLCL từ chối" : "Từ chối KQ"} · {latestRejected.code}
          </Text>{" "}
          <Text type="secondary" style={{ fontSize: 12 }}>
            {[latestRejected.isRejectedByQuality ? null : latestRejected.rejectedByName, formatDateTime(latestRejected.rejectedDate)]
              .filter(Boolean)
              .join(" - ")}
          </Text>
          <div style={{ whiteSpace: "pre-wrap" }}>{latestRejected.rejectionReason}</div>
        </div>
      )}

      <Table<SampleTrialDto>
        size="small"
        rowKey="id"
        columns={columns}
        dataSource={trials}
        pagination={false}
        scroll={{ x: 1050 }}
        rowSelection={
          selectableIds.length > 0
            ? {
                selectedRowKeys: trials.filter((t) => selectedSet.has(t.id)).map((t) => t.id),
                getCheckboxProps: (t) => ({ disabled: !selectableIds.includes(t.id) }),
                onSelect: (t, checked) => onSelectTrials([t.id], checked),
                onSelectAll: (checked) => onSelectTrials(selectableIds, checked),
              }
            : undefined
        }
      />
    </div>
  );
};

export default SampleTrialPanel;
