import React from "react";
import { Button, DatePicker, Space, Table, Tooltip, Typography } from "antd";
import type { ColumnsType } from "antd/es/table";
import dayjs from "dayjs";
import { HistoryOutlined, LockOutlined, RedoOutlined, SendOutlined } from "../../../../components/common/Icon";
import AsyncSubmitButton from "../../../../components/common/AsyncSubmitButton";
import { MAX_RESULT_TAG_STYLE, shouldTagMaxResult } from "../../../../utils/sampleTrialMax";
import { IndicatorName } from "../../../../components/common";
import { SampleTrialDto, SampleTrialStatus } from "../../../../types/laboratoryTask";
import { TestingIndicatorDto } from "../../../../types/testing";
import { ResultOption, TrialNoteInput, TrialResultInput } from "./TrialInputs";
import {
  formatDateOnly,
  formatDateTime,
  toDateOnly,
  getTrialTnvState,
  isTrialInputEditable,
  isTrialLockedByQuality,
  isTrialReopenable,
  isTrialSelectable,
  isTrialSendable,
  TNV_STATE_META,
  TrialValues,
} from "./utils";

const { Text } = Typography;

export const TrialStateTag: React.FC<{ trial: SampleTrialDto; indicator: TestingIndicatorDto }> = ({
  trial,
  indicator,
}) => {
  const meta = TNV_STATE_META[getTrialTnvState(trial, indicator)];
  return (
    <span
      style={{
        color: meta.color,
        background: meta.bg,
        border: `1px solid ${meta.border}`,
        padding: "0 8px",
        borderRadius: 10,
        fontSize: 13,
        whiteSpace: "nowrap",
      }}
    >
      {trial.isRejectedByQuality && trial.status === SampleTrialStatus.Rejected ? "QLCL trả lại" : meta.label}
    </span>
  );
};

export interface TrialGridProps {
  indicator: TestingIndicatorDto;
  canPerformActions: boolean;
  /** Mẫu thử đang chọn (của cả mẫu) */
  selectedTrialIds: string[];
  /** Mẫu thử đã gửi KQ được TNV mở sửa để gửi lại */
  reopenedTrialIds: Set<string>;
  resultOptions: ResultOption[];
  onSelectTrials: (trialIds: string[], checked: boolean) => void;
  onSaveTrial: (trialId: string, patch: Partial<TrialValues>) => void;
  /** Handler tự try/catch, không ném lỗi */
  onSubmitTrials: (trialIds: string[]) => Promise<void>;
  onReopenTrials: (trialIds: string[]) => void;
  onOpenHistory: (indicator: TestingIndicatorDto) => void;
}

/** Danh sách mẫu thử của 1 chỉ tiêu (dòng mở rộng trong bảng chỉ tiêu màn TNV) */
const TrialGrid: React.FC<TrialGridProps> = ({
  indicator,
  canPerformActions,
  selectedTrialIds,
  reopenedTrialIds,
  resultOptions,
  onSelectTrials,
  onSaveTrial,
  onSubmitTrials,
  onReopenTrials,
  onOpenHistory,
}) => {
  const trials = indicator.trials ?? [];
  const selectedSet = new Set(selectedTrialIds);
  const reopened = (t: SampleTrialDto) => reopenedTrialIds.has(t.id);
  const selectableIds = trials.filter((t) => isTrialSelectable(t, canPerformActions)).map((t) => t.id);
  const sendableIds = trials.filter((t) => isTrialSendable(t, canPerformActions, reopened(t))).map((t) => t.id);

  const latestRejected = trials
    .filter((t) => t.status === SampleTrialStatus.Rejected && t.rejectionReason)
    .sort((a, b) => (b.rejectedDate ?? "").localeCompare(a.rejectedDate ?? ""))[0];

  const tagMax = shouldTagMaxResult(trials);
  const columns: ColumnsType<SampleTrialDto> = [
    {
      title: "Mẫu thử",
      dataIndex: "code",
      width: 150,
      render: (code: string, t) => (
        <div>
          <Text strong>{code}</Text>
          {t.assignees.length > 0 && (
            <div style={{ fontSize: 13, color: t.isMine ? "#0958d9" : "#8c8c8c" }}>
              {t.assignees.map((a) => a.userName).join(", ")}
            </div>
          )}
        </div>
      ),
    },
    {
      title: "Kết quả",
      dataIndex: "result",
      width: 180,
      render: (r: string | undefined, t) =>
        isTrialInputEditable(t, canPerformActions, reopened(t)) ? (
          <TrialResultInput
            value={r}
            options={resultOptions}
            onCommit={(v) => onSaveTrial(t.id, { result: v || undefined })}
          />
        ) : r?.trim() ? (
          // Tag KQ cao nhất cố định theo isMaxResult: đổi KQ hiển thị ở dropdown không dời tag
          <span style={tagMax && t.isMaxResult ? MAX_RESULT_TAG_STYLE : undefined}>{r}</span>
        ) : (
          <Text type="secondary">—</Text>
        ),
    },
    {
      title: "Ngày thử nghiệm",
      dataIndex: "testDate",
      width: 150,
      render: (d: string | undefined, t) => {
        if (!isTrialInputEditable(t, canPerformActions, reopened(t))) {
          return formatDateOnly(d) || <Text type="secondary">—</Text>;
        }
        // Gửi lại sau khi bị từ chối / sau khi đã gửi: không chọn ngày quá khứ (như màn cũ)
        // (mẫu thử đang mở "Gửi lại KQ": sửa xong BE trả về Pending nhưng vẫn là lượt gửi lại)
        const noPast =
          t.status === SampleTrialStatus.Rejected || t.status === SampleTrialStatus.Entered || reopened(t);
        return (
          <DatePicker
            size="small"
            format="DD/MM/YYYY"
            placeholder="Chọn ngày"
            value={d ? dayjs(toDateOnly(d)) : null}
            disabledDate={noPast ? (cur) => !!cur && cur.isBefore(dayjs(), "day") : undefined}
            onChange={(v) => onSaveTrial(t.id, { testDate: v ? v.format("YYYY-MM-DD") : undefined })}
            style={{ width: "100%" }}
          />
        );
      },
    },
    {
      title: "Ngày gửi KQ",
      dataIndex: "submitDate",
      width: 130,
      render: (d?: string) => formatDateTime(d) || <Text type="secondary">—</Text>,
    },
    {
      title: "Ghi chú",
      dataIndex: "note",
      width: 200,
      render: (n: string | undefined, t) =>
        isTrialInputEditable(t, canPerformActions, reopened(t)) ? (
          <TrialNoteInput value={n} onCommit={(v) => onSaveTrial(t.id, { note: v || undefined })} />
        ) : n?.trim() ? (
          <span style={{ whiteSpace: "pre-wrap" }}>{n}</span>
        ) : (
          <Text type="secondary">—</Text>
        ),
    },
    {
      title: "Trạng thái",
      key: "state",
      width: 120,
      render: (_, t) => <TrialStateTag trial={t} indicator={indicator} />,
    },
    {
      title: "Thao tác",
      key: "action",
      width: 130,
      render: (_, t) => {
        if (!canPerformActions || t.status === SampleTrialStatus.Approved) return null;
        if (isTrialLockedByQuality(t)) {
          return (
            <Tooltip title="QLCL trả lại, chờ QLKT xử lý">
              <LockOutlined style={{ color: "#8c8c8c" }} />
            </Tooltip>
          );
        }
        if (isTrialReopenable(t, canPerformActions, reopened(t))) {
          return (
            <Tooltip title="Mở sửa kết quả đã gửi để gửi lại">
              <Button size="small" icon={<RedoOutlined />} onClick={() => onReopenTrials([t.id])}>
                Gửi lại KQ
              </Button>
            </Tooltip>
          );
        }
        if (isTrialSendable(t, canPerformActions, reopened(t))) {
          return (
            <AsyncSubmitButton
              size="small"
              icon={<SendOutlined />}
              label="Gửi KQ"
              onSubmit={() => onSubmitTrials([t.id])}
            />
          );
        }
        return null;
      },
    },
  ];

  return (
    <div style={{ padding: "4px 8px 8px 0" }}>
      <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: 8, gap: 8 }}>
        <Space size={6}>
          <Text strong>
            <IndicatorName name={indicator.indicatorName ?? ""} formattedName={indicator.indicatorFormattedName} />
          </Text>
          <Text type="secondary">· {trials.length} mẫu thử</Text>
        </Space>
        <Space size={6}>
          {sendableIds.length > 1 && (
            <AsyncSubmitButton
              size="small"
              icon={<SendOutlined />}
              label={`Gửi KQ (${sendableIds.length})`}
              onSubmit={() => onSubmitTrials(sendableIds)}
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
          <Text type="secondary" style={{ fontSize: 13 }}>
            {[
              latestRejected.isRejectedByQuality ? null : latestRejected.rejectedByName,
              formatDateTime(latestRejected.rejectedDate),
            ]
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
        scroll={{ x: 1060 }}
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

export default TrialGrid;
