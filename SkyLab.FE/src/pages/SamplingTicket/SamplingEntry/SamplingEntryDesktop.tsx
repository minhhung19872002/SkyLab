import React from "react";
import { Button, Card, DatePicker, Progress, Segmented, Space, Typography } from "antd";
import { Dayjs } from "dayjs";
import { AppstoreOutlined, ArrowLeftOutlined, UnorderedListOutlined } from "../../../components/common/Icon";
import { SamplingTicketDto, SamplingTicketItemDto } from "../../../types/samplingTicket";
import "../../../styles/ListCard.css";
import "../SamplingTicket.css";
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

const MODE_OPTIONS = [
  { value: "one" as EntryMode, label: "Nhập từng mẫu", icon: <UnorderedListOutlined /> },
  { value: "bulk" as EntryMode, label: "Nhập nhiều mẫu cùng lúc", icon: <AppstoreOutlined /> },
];

/** Màn "Nhập lấy mẫu" trên desktop */
const SamplingEntryDesktop: React.FC<SamplingEntryDesktopProps> = (p) => {
  const { ticket } = p;
  const total = ticket.items.length;
  const taken = ticket.items.filter((i) => i.isTaken).length;

  return (
    <div className="sampling-detail">
      <div className="sampling-detail-topbar">
        <Button icon={<ArrowLeftOutlined />} onClick={p.onBack}>
          Quay lại
        </Button>
      </div>

      <Card
        className="list-card"
        title={
          <div className="card-header-flex">
            <Space wrap>
              <span>Nhập lấy mẫu · Phiếu {ticket.ticketNumber}</span>
              <SamplingStatusTag status={ticket.displayStatus} />
            </Space>
          </div>
        }
      >
        <div className="detail-sections-row">
          <div className="detail-section">
            <Title level={5}>Thông tin phiếu lấy mẫu</Title>
            <div className="detail-column-list">
              <div className="detail-item">
                <Text type="secondary">Số phiếu lấy mẫu:</Text>
                <Text strong>{ticket.ticketNumber}</Text>
              </div>
              <div className="detail-item">
                <Text type="secondary">Phiếu thử nghiệm:</Text>
                <Text strong>{ticket.testRequestCode || "—"}</Text>
              </div>
              <div className="detail-item">
                <Text type="secondary">Ngày hẹn lấy mẫu:</Text>
                <Text strong>{fmtDate(ticket.appointmentDate)}</Text>
              </div>
              <div className="detail-item">
                <Text type="secondary">Ngày phê duyệt:</Text>
                <Text strong>{fmtDateTime(ticket.approvedAt)}</Text>
              </div>
            </div>
          </div>
          <CustomerInfoCard
            customerName={ticket.customerName}
            contactPerson={ticket.contactPerson}
            phone={ticket.phone}
            address={ticket.address}
          />
        </div>

        <div className="sampling-banners">
          <EntryBanners ticket={ticket} canEdit={p.canEdit} />
        </div>

        <Card className="list-card" title={`Nhập lấy mẫu (đã lấy ${taken}/${total} mẫu)`}>
          <div className="sampling-entry-bar">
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
            <div className="sampling-entry-progress">
              <div style={{ marginBottom: 4 }}>
                <Text>Tiến độ</Text>
              </div>
              <Progress
                percent={total ? Math.round((taken / total) * 100) : 0}
                strokeColor="#52c41a"
                style={{ margin: 0 }}
              />
            </div>
            <div style={{ flex: 1 }} />
            <Segmented<EntryMode>
              value={p.mode}
              onChange={p.onModeChange}
              disabled={!p.canEdit}
              options={MODE_OPTIONS}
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
      </Card>
    </div>
  );
};

export default SamplingEntryDesktop;
