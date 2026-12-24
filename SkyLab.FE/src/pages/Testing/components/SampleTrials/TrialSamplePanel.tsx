import React from "react";
import { Space, Tag, Typography } from "antd";
import { SendOutlined } from "../../../../components/common/Icon";
import AsyncSubmitButton from "../../../../components/common/AsyncSubmitButton";
import { TestingFilesDto, TestingSampleDto } from "../../../../types/testing";
import { TestingFilesButton, getSampleFileCounts } from "../../../../components/TestingFiles";
import SampleImagesDisplay from "../SampleImagesDisplay";
import TrialIndicatorTable, { TrialIndicatorTableProps } from "./TrialIndicatorTable";
import { getTrialTnvState, isTrialSendable, sampleTrials } from "./utils";

const { Text } = Typography;

/** Trạng thái tổng của mẫu theo các mẫu thử */
const sampleStateTag = (sample: TestingSampleDto) => {
  const states = sample.indicators.flatMap((ind) => (ind.trials ?? []).map((t) => getTrialTnvState(t, ind)));
  if (states.length === 0) return null;
  if (states.every((s) => s === "ok")) return <Tag color="success">Đã duyệt KQ</Tag>;
  if (states.includes("rej")) return <Tag color="error">Có KQ bị từ chối</Tag>;
  if (states.every((s) => s === "sent" || s === "ok")) return <Tag color="orange">Đã gửi KQ</Tag>;
  if (states.some((s) => s !== "todo" && s !== "wait")) return <Tag color="processing">Đang thử nghiệm</Tag>;
  return <Tag>Chưa thử nghiệm</Tag>;
};

export interface TrialSamplePanelHeaderProps {
  sample: TestingSampleDto;
  selectedTrialIds: string[];
  reopenedTrialIds: Set<string>;
  canPerformActions: boolean;
  /** Dữ liệu "Tài liệu thử nghiệm" của công việc (đếm trên nút) */
  testingFiles: TestingFilesDto | null;
  onOpenFiles: (sampleId: string) => void;
  /** Handler tự try/catch, không ném lỗi */
  onSubmitTrials: (trialIds: string[]) => Promise<void>;
}

export const TrialSamplePanelHeader = React.memo<TrialSamplePanelHeaderProps>(function TrialSamplePanelHeader({
  sample,
  selectedTrialIds,
  reopenedTrialIds,
  canPerformActions,
  testingFiles,
  onOpenFiles,
  onSubmitTrials,
}) {
  const trials = sampleTrials(sample);
  const selectedSet = new Set(selectedTrialIds);
  const sendableSelected = trials
    .filter((t) => selectedSet.has(t.id) && isTrialSendable(t, canPerformActions, reopenedTrialIds.has(t.id)))
    .map((t) => t.id);

  return (
    <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: 8, width: "100%" }}>
      <Space wrap size={8}>
        <Tag
          style={{
            margin: 0,
            borderRadius: 100,
            padding: "0 10px",
            background: "#fff",
            borderColor: "#d9d9d9",
            color: "#1677ff",
          }}
        >
          {sample.sampleCode || "-"}
        </Tag>
        {sample.sampleName && <Text>{sample.sampleName}</Text>}
        <Text type="secondary" style={{ fontWeight: 400 }}>
          ({sample.indicators.length} chỉ tiêu - {trials.length} mẫu thử)
        </Text>
        {sampleStateTag(sample)}
      </Space>
      <Space size={8} onClick={(e) => e.stopPropagation()}>
        <TestingFilesButton
          counts={getSampleFileCounts(testingFiles, sample.sampleId)}
          sampleCode={sample.sampleCode}
          onClick={() => onOpenFiles(sample.sampleId)}
        />
        {canPerformActions && sendableSelected.length > 0 && (
          <AsyncSubmitButton
            size="small"
            icon={<SendOutlined />}
            label={`Gửi KQ (${sendableSelected.length})`}
            onSubmit={() => onSubmitTrials(sendableSelected)}
          />
        )}
      </Space>
    </div>
  );
});

/** Thân panel của 1 mẫu: thông tin mẫu + hình mẫu từ phiếu + bảng chỉ tiêu / mẫu thử */
export const TrialSamplePanelContent = React.memo<TrialIndicatorTableProps>(function TrialSamplePanelContent(props) {
  const { sample } = props;
  const hasInfo = sample.sampleQuantity || sample.statusText || sample.sampleImages?.length > 0;
  return (
    <>
      {hasInfo && (
        <div style={{ padding: "4px 12px 12px", display: "flex", gap: 32, alignItems: "flex-start", flexWrap: "wrap" }}>
          {sample.sampleImages?.length > 0 && <SampleImagesDisplay images={sample.sampleImages} title="Hình mẫu" />}
          <div style={{ display: "flex", flexDirection: "column", gap: 4 }}>
            {sample.sampleQuantity && (
              <Text>
                <Text type="secondary">Lượng mẫu gửi: </Text>
                {sample.sampleQuantity}
              </Text>
            )}
            {sample.statusText && (
              <Text>
                <Text type="secondary">Tình trạng mẫu: </Text>
                {sample.statusText}
              </Text>
            )}
          </div>
        </div>
      )}
      <TrialIndicatorTable {...props} />
    </>
  );
});
