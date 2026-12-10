import React from "react";
import { Button, Collapse, Space, Typography } from "antd";
import { CheckOutlined, DownOutlined, UndoOutlined, UpOutlined } from "../../../components/common/Icon";
import { SamplingTicketDisplayStatus, SamplingTicketItemDto } from "../../../types/samplingTicket";
import AsyncButton from "../shared/AsyncButton";
import SamplingStatusTag from "../shared/SamplingStatusTag";
import { fmtDateTime } from "../shared/utils";
import SampleEntryFields from "./SampleEntryFields";
import TakenSampleSummary from "./TakenSampleSummary";
import { SampleDraft, SpecimenTypeOption } from "./utils";

const { Text } = Typography;

export interface SingleEntryListProps {
  items: SamplingTicketItemDto[];
  drafts: Record<string, SampleDraft>;
  specimenTypes: SpecimenTypeOption[];
  ticketStatus: SamplingTicketDisplayStatus;
  canEdit: boolean;
  openKeys: string[];
  onOpenKeysChange: (keys: string[]) => void;
  onDraftChange: (itemId: string, patch: Partial<SampleDraft>) => void;
  onConfirm: (itemId: string) => Promise<void>;
  onRevert: (itemId: string) => Promise<void>;
}

/** Chế độ "Nhập từng mẫu": mỗi mẫu 1 thẻ thu gọn được, xác nhận riêng, "Sửa lại" để mở lại */
const SingleEntryList: React.FC<SingleEntryListProps> = ({
  items,
  drafts,
  specimenTypes,
  ticketStatus,
  canEdit,
  openKeys,
  onOpenKeysChange,
  onDraftChange,
  onConfirm,
  onRevert,
}) => {
  const allOpen = items.length > 0 && openKeys.length === items.length;
  return (
    <div>
      <div style={{ display: "flex", justifyContent: "flex-end", marginBottom: 8 }}>
        <Button
          size="small"
          type="link"
          icon={allOpen ? <UpOutlined /> : <DownOutlined />}
          onClick={() => onOpenKeysChange(allOpen ? [] : items.map((i) => i.id))}
        >
          {allOpen ? "Thu gọn tất cả" : "Mở rộng tất cả"}
        </Button>
      </div>
      <Collapse
        activeKey={openKeys}
        onChange={(k) => onOpenKeysChange(Array.isArray(k) ? k : [k])}
        items={items.map((it, idx) => {
          const draft = drafts[it.id];
          return {
            key: it.id,
            style: it.isTaken ? { background: "#f6ffed" } : undefined,
            label: (
              <Space wrap size={[8, 4]}>
                <Text type="secondary">{idx + 1}.</Text>
                <b>{it.sampleCode}</b>
                <Text ellipsis style={{ maxWidth: 380 }}>
                  {it.sampleName}
                </Text>
              </Space>
            ),
            extra: it.isTaken ? (
              <Space size={8}>
                <SamplingStatusTag status={SamplingTicketDisplayStatus.Sampled} label="Đã lấy" size="small" />
                <Text type="secondary" style={{ fontSize: 12 }}>
                  {fmtDateTime(it.takenAt)}
                </Text>
              </Space>
            ) : (
              <SamplingStatusTag status={ticketStatus} size="small" />
            ),
            children: it.isTaken ? (
              <Space direction="vertical" size={12} style={{ width: "100%" }}>
                <TakenSampleSummary item={it} />
                {canEdit && (
                  <div style={{ textAlign: "right" }}>
                    <AsyncButton icon={<UndoOutlined />} onClick={() => onRevert(it.id)}>
                      Sửa lại
                    </AsyncButton>
                  </div>
                )}
              </Space>
            ) : draft ? (
              <Space direction="vertical" size={12} style={{ width: "100%" }}>
                <SampleEntryFields
                  draft={draft}
                  specimenTypes={specimenTypes}
                  disabled={!canEdit}
                  onChange={(p) => onDraftChange(it.id, p)}
                />
                {canEdit && (
                  <div style={{ textAlign: "right" }}>
                    <AsyncButton type="primary" icon={<CheckOutlined />} onClick={() => onConfirm(it.id)}>
                      Xác nhận đã lấy mẫu này
                    </AsyncButton>
                  </div>
                )}
              </Space>
            ) : null,
          };
        })}
      />
    </div>
  );
};

export default SingleEntryList;
