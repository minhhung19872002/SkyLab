import React from "react";
import { Button, Card, Col, DatePicker, Descriptions, Progress, Row, Segmented, Space, Typography } from "antd";
import { Dayjs } from "dayjs";
import { AppstoreOutlined, ArrowLeftOutlined, UnorderedListOutlined } from "../../../components/common/Icon";
import { SamplingTicketDto, SamplingTicketItemDto } from "../../../types/samplingTicket";
import CustomerInfoCard from "../shared/CustomerInfoCard";
import SamplingStatusTag from "../shared/SamplingStatusTag";
import { fmtDate, fmtDateTime } from "../shared/utils";
import BulkEntryPanel from "./BulkEntryPanel";
import EntryBanners from "./EntryBanners";
import SingleEntryList from "./SingleEntryList";
import { disableFutureDate, disableFutureTime, EntryMode, SampleDraft, SpecimenTypeOption } from "./utils";

const { Title, Text } = Typography;

export interface SamplingEntryDesktopProps {
  ticket: SamplingTicketDto;
  canEdit: boolean;
  specimenTypes: SpecimenTypeOption[];
  drafts: Record<string, SampleDraft>;
  takenAt: Dayjs | null;
  mode: EntryMode;
  openKeys: string[];
  pendingItems: SamplingTicketItemDto[];
  bulkSelected: string[];
  bulkDraft: SampleDraft;
  bulkSelectionError: boolean;
  onBack: () => void;
  onTakenAtChange: (v: Dayjs | null) => void;
  onModeChange: (m: EntryMode) => void;
  onOpenKeysChange: (keys: string[]) => void;
  onDraftChange: (itemId: string, patch: Partial<SampleDraft>) => void;
  onConfirm: (itemId: string) => Promise<void>;
  onRevert: (itemId: string) => Promise<void>;
  onBulkSelectionChange: (ids: string[]) => void;
  onBulkDraftChange: (patch: Partial<SampleDraft>) => void;
  onBulkApply: () => Promise<void>;
}

/** Màn "Nhập lấy mẫu" trên desktop */
const SamplingEntryDesktop: React.FC<SamplingEntryDesktopProps> = (p) => {
  const { ticket } = p;
  const total = ticket.items.length;
  const taken = ticket.items.filter((i) => i.isTaken).length;

  return (
    <Space direction="vertical" size={12} style={{ width: "100%" }}>
      <Card style={{ borderRadius: 12 }} styles={{ body: { padding: "14px 20px" } }}>
        <div style={{ display: "flex", alignItems: "center", gap: 12, flexWrap: "wrap" }}>
          <Button type="text" icon={<ArrowLeftOutlined />} onClick={p.onBack} aria-label="Quay lại" />
          <Title level={4} style={{ margin: 0 }}>
            Phiếu lấy mẫu {ticket.ticketNumber}
          </Title>
          <SamplingStatusTag status={ticket.displayStatus} />
        </div>
      </Card>

      <Row gutter={[12, 12]}>
        <Col xs={24} lg={12}>
          <Card size="small" title="Thông tin phiếu lấy mẫu" style={{ borderRadius: 12, height: "100%" }}>
            <Descriptions size="small" column={1} colon={false} styles={{ label: { minWidth: 140 } }}>
              <Descriptions.Item label="Số phiếu lấy mẫu">
                <b>{ticket.ticketNumber}</b>
              </Descriptions.Item>
              <Descriptions.Item label="Phiếu thử nghiệm">{ticket.testRequestCode}</Descriptions.Item>
              <Descriptions.Item label="Ngày hẹn lấy mẫu">{fmtDate(ticket.appointmentDate)}</Descriptions.Item>
              <Descriptions.Item label="Ngày phê duyệt">{fmtDateTime(ticket.approvedAt)}</Descriptions.Item>
            </Descriptions>
          </Card>
        </Col>
        <Col xs={24} lg={12}>
          <CustomerInfoCard
            customerName={ticket.customerName}
            contactPerson={ticket.contactPerson}
            phone={ticket.phone}
            address={ticket.address}
            compact
          />
        </Col>
      </Row>

      <EntryBanners ticket={ticket} canEdit={p.canEdit} />

      <Card
        size="small"
        style={{ borderRadius: 12 }}
        title={
          <Space size={12} wrap>
            <span>Nhập lấy mẫu</span>
            <Text type="secondary" style={{ fontWeight: 400 }}>
              Đã lấy {taken}/{total} mẫu
            </Text>
            <Progress
              percent={total ? Math.round((taken / total) * 100) : 0}
              size="small"
              style={{ width: 160, margin: 0 }}
              strokeColor="#52c41a"
            />
          </Space>
        }
      >
        <div style={{ display: "flex", gap: 16, flexWrap: "wrap", alignItems: "flex-end", marginBottom: 16 }}>
          <div>
            <div style={{ marginBottom: 4 }}>
              <Text>Thời gian lấy mẫu (áp dụng cho tất cả mẫu)</Text>
            </div>
            <DatePicker
              showTime={{ format: "HH:mm" }}
              format="DD/MM/YYYY HH:mm"
              value={p.takenAt}
              onChange={p.onTakenAtChange}
              disabledDate={disableFutureDate}
              disabledTime={disableFutureTime}
              disabled={!p.canEdit}
              placeholder="Mặc định: thời điểm xác nhận"
              style={{ width: 240 }}
            />
          </div>
          <div style={{ flex: 1 }} />
          <Segmented
            value={p.mode}
            onChange={(v) => p.onModeChange(v as EntryMode)}
            disabled={!p.canEdit}
            options={[
              { value: "one", label: "Nhập từng mẫu", icon: <UnorderedListOutlined /> },
              { value: "bulk", label: "Nhập nhiều mẫu cùng lúc", icon: <AppstoreOutlined /> },
            ]}
          />
        </div>

        {p.mode === "one" || !p.canEdit ? (
          <SingleEntryList
            items={ticket.items}
            drafts={p.drafts}
            specimenTypes={p.specimenTypes}
            ticketStatus={ticket.displayStatus}
            canEdit={p.canEdit}
            openKeys={p.openKeys}
            onOpenKeysChange={p.onOpenKeysChange}
            onDraftChange={p.onDraftChange}
            onConfirm={p.onConfirm}
            onRevert={p.onRevert}
          />
        ) : (
          <BulkEntryPanel
            items={p.pendingItems}
            ticketStatus={ticket.displayStatus}
            selectedIds={p.bulkSelected}
            draft={p.bulkDraft}
            specimenTypes={p.specimenTypes}
            canEdit={p.canEdit}
            selectionError={p.bulkSelectionError}
            onSelectionChange={p.onBulkSelectionChange}
            onDraftChange={p.onBulkDraftChange}
            onApply={p.onBulkApply}
          />
        )}
      </Card>
    </Space>
  );
};

export default SamplingEntryDesktop;
