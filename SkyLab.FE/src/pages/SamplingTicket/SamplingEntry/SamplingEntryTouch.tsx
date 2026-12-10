import React from "react";
import { Button, Card, Col, Drawer, Modal, Row, Space, Typography } from "antd";
import {
  AppstoreOutlined,
  ArrowLeftOutlined,
  CheckCircleOutlined,
  DownOutlined,
  EnvironmentOutlined,
  LeftOutlined,
  PhoneOutlined,
  RightOutlined,
  UndoOutlined,
  UserOutlined,
} from "../../../components/common/Icon";
import { SamplingTicketDto, SamplingTicketStatus } from "../../../types/samplingTicket";
import AsyncButton from "../shared/AsyncButton";
import SamplingStatusTag from "../shared/SamplingStatusTag";
import BulkTouchPanel from "./BulkTouchPanel";
import EntryBanners from "./EntryBanners";
import FinishPanel from "./FinishPanel";
import SampleEntryFields from "./SampleEntryFields";
import SamplePickerList from "./SamplePickerList";
import TakenSampleSummary from "./TakenSampleSummary";
import { PickerFilter, SampleDraft, SpecimenTypeOption, TouchScreen } from "./utils";

const { Text, Title } = Typography;

export interface SamplingEntryTouchProps {
  ticket: SamplingTicketDto;
  /** iPad: danh sách mẫu cột trái, nhập nhiều trong hộp thoại */
  isTablet: boolean;
  canEdit: boolean;
  specimenTypes: SpecimenTypeOption[];
  drafts: Record<string, SampleDraft>;
  screen: TouchScreen;
  currentId?: string;
  pickerOpen: boolean;
  pickerFilter: PickerFilter;
  pickerSearch: string;
  bulkSelected: string[];
  bulkDraft: SampleDraft;
  bulkSelectionError: boolean;
  onBack: () => void;
  onScreenChange: (s: TouchScreen) => void;
  onPick: (id: string) => void;
  onPrev: () => void;
  onNext: () => void;
  onPickerOpenChange: (open: boolean) => void;
  onPickerFilterChange: (f: PickerFilter) => void;
  onPickerSearchChange: (v: string) => void;
  onDraftChange: (itemId: string, patch: Partial<SampleDraft>) => void;
  onConfirm: (itemId: string) => Promise<void>;
  onRevert: (itemId: string) => Promise<void>;
  onBulkToggle: (id: string) => void;
  onBulkSelectAllPending: () => void;
  onBulkDraftChange: (patch: Partial<SampleDraft>) => void;
  onBulkApply: () => Promise<void>;
  onComplete: () => Promise<void>;
}

/** Luồng lấy mẫu tại hiện trường trên mobile / iPad: từng mẫu một, chụp ảnh, nhập nhiều, hoàn tất */
const SamplingEntryTouch: React.FC<SamplingEntryTouchProps> = (p) => {
  const { ticket } = p;
  const items = ticket.items;
  const total = items.length;
  const taken = items.filter((i) => i.isTaken).length;
  const idx = Math.max(
    0,
    items.findIndex((i) => i.id === p.currentId)
  );
  const current = items[idx];
  const draft = current ? p.drafts[current.id] : undefined;
  const approved =
    ticket.status === SamplingTicketStatus.NotSampled || ticket.status === SamplingTicketStatus.Sampled;

  const header = (
    <Card size="small" style={{ borderRadius: 12 }} styles={{ body: { padding: 12 } }}>
      <div style={{ display: "flex", alignItems: "center", gap: 8 }}>
        <Button
          type="text"
          icon={<ArrowLeftOutlined />}
          aria-label="Quay lại"
          onClick={p.screen === "sample" ? p.onBack : () => p.onScreenChange("sample")}
        />
        <div style={{ flex: 1, minWidth: 0 }}>
          <Text type="secondary" style={{ fontSize: 12 }}>
            {p.screen === "bulk" ? "Nhập nhiều mẫu" : p.screen === "finish" ? "Hoàn tất phiếu" : "Lấy mẫu"}
          </Text>
          <Title level={5} style={{ margin: 0 }}>
            {ticket.ticketNumber}
          </Title>
        </div>
        <SamplingStatusTag status={ticket.displayStatus} size="small" />
      </div>
      {p.screen === "sample" && (
        <div style={{ marginTop: 8, display: "flex", flexDirection: "column", gap: 2 }}>
          <Text strong>{ticket.customerName}</Text>
          {(ticket.contactPerson || ticket.phone) && (
            <Text type="secondary" style={{ fontSize: 13 }}>
              <UserOutlined /> {ticket.contactPerson || "—"}
              {ticket.phone && (
                <>
                  {" · "}
                  <a href={`tel:${ticket.phone}`}>
                    <PhoneOutlined /> {ticket.phone}
                  </a>
                </>
              )}
            </Text>
          )}
          {ticket.address && (
            <Text type="secondary" style={{ fontSize: 13 }}>
              <EnvironmentOutlined /> {ticket.address}
            </Text>
          )}
        </div>
      )}
    </Card>
  );

  const bulkPanel = (inDialog: boolean) => (
    <BulkTouchPanel
      items={items}
      selectedIds={p.bulkSelected}
      draft={p.bulkDraft}
      specimenTypes={p.specimenTypes}
      canEdit={p.canEdit}
      selectionError={p.bulkSelectionError}
      filter={p.pickerFilter}
      search={p.pickerSearch}
      inDialog={inDialog}
      onFilterChange={p.onPickerFilterChange}
      onSearchChange={p.onPickerSearchChange}
      onToggleSelect={p.onBulkToggle}
      onSelectAllPending={p.onBulkSelectAllPending}
      onDraftChange={p.onBulkDraftChange}
      onApply={p.onBulkApply}
    />
  );

  if (!approved) {
    return (
      <Space direction="vertical" size={12} style={{ width: "100%" }}>
        {header}
        <EntryBanners ticket={ticket} canEdit={p.canEdit} />
      </Space>
    );
  }

  if (p.screen === "finish") {
    return (
      <Space direction="vertical" size={12} style={{ width: "100%" }}>
        {header}
        <FinishPanel
          ticket={ticket}
          canEdit={p.canEdit}
          onReview={() => p.onScreenChange("sample")}
          onComplete={p.onComplete}
        />
      </Space>
    );
  }

  if (p.screen === "bulk" && !p.isTablet) {
    return (
      <Space direction="vertical" size={12} style={{ width: "100%" }}>
        {header}
        {bulkPanel(false)}
      </Space>
    );
  }

  const sampleCard = current && (
    <Card size="small" style={{ borderRadius: 12 }} className={`sampling-sample-card${current.isTaken ? " is-done" : ""}`}>
      <div style={{ display: "flex", alignItems: "flex-start", gap: 8, marginBottom: 12 }}>
        <div style={{ flex: 1, minWidth: 0 }}>
          <Text type="secondary" style={{ fontSize: 12 }}>
            Mã mẫu
          </Text>
          <Title level={4} style={{ margin: 0 }}>
            {current.sampleCode}
          </Title>
          <Text type="secondary">{current.sampleName}</Text>
        </div>
        {p.isTablet ? (
          <Text type="secondary" style={{ whiteSpace: "nowrap" }}>
            Mẫu {idx + 1}/{total}
          </Text>
        ) : (
          <Button onClick={() => p.onPickerOpenChange(true)}>
            Mẫu {idx + 1}/{total} <DownOutlined />
          </Button>
        )}
      </div>
      {current.isTaken ? (
        <Space direction="vertical" size={12} style={{ width: "100%" }}>
          <Text type="success">
            <CheckCircleOutlined /> Đã lấy mẫu{current.takenByName ? ` · ${current.takenByName}` : ""}
          </Text>
          <TakenSampleSummary item={current} imageSize={96} />
          {p.canEdit && (
            <AsyncButton icon={<UndoOutlined />} onClick={() => p.onRevert(current.id)}>
              Sửa lại
            </AsyncButton>
          )}
        </Space>
      ) : (
        draft && (
          <SampleEntryFields
            draft={draft}
            specimenTypes={p.specimenTypes}
            disabled={!p.canEdit}
            touch
            onChange={(patch) => p.onDraftChange(current.id, patch)}
          />
        )
      )}
    </Card>
  );

  const footer = current && (
    <div className="sampling-mobile-footer">
      <div style={{ display: "flex", gap: 8, alignItems: "center" }}>
        <Button size="large" icon={<LeftOutlined />} disabled={idx === 0} onClick={p.onPrev} aria-label="Mẫu trước" />
        <div style={{ flex: 1 }}>
          {current.isTaken ? (
            <Button size="large" block onClick={p.onNext} disabled={idx >= total - 1}>
              Mẫu tiếp theo
            </Button>
          ) : (
            <AsyncButton
              type="primary"
              size="large"
              block
              disabled={!p.canEdit}
              onClick={() => p.onConfirm(current.id)}
            >
              {`Xác nhận hoàn tất mẫu ${idx + 1}`}
            </AsyncButton>
          )}
        </div>
        <Button
          size="large"
          icon={<RightOutlined />}
          disabled={idx >= total - 1}
          onClick={p.onNext}
          aria-label="Mẫu sau"
        />
      </div>
      <div style={{ display: "flex", justifyContent: "space-between", marginTop: 8 }}>
        {p.canEdit && taken < total ? (
          <Button type="link" icon={<AppstoreOutlined />} onClick={() => p.onScreenChange("bulk")} style={{ padding: 0 }}>
            Nhập nhiều mẫu
          </Button>
        ) : (
          <span />
        )}
        <Button
          type="link"
          onClick={() => p.onScreenChange("finish")}
          style={{ padding: 0, fontWeight: taken === total ? 600 : undefined }}
        >
          Hoàn tất phiếu ({taken}/{total}) <RightOutlined />
        </Button>
      </div>
    </div>
  );

  const picker = (maxHeight: number | string) => (
    <SamplePickerList
      items={items}
      currentId={current?.id}
      filter={p.pickerFilter}
      search={p.pickerSearch}
      maxHeight={maxHeight}
      onFilterChange={p.onPickerFilterChange}
      onSearchChange={p.onPickerSearchChange}
      onPick={p.onPick}
    />
  );

  return (
    <Space direction="vertical" size={12} style={{ width: "100%" }}>
      {header}
      <EntryBanners ticket={ticket} canEdit={p.canEdit} />
      {p.isTablet ? (
        <Row gutter={12}>
          <Col span={9}>
            <Card
              size="small"
              style={{ borderRadius: 12, position: "sticky", top: 12 }}
              title={
                <span>
                  Danh sách mẫu{" "}
                  <Text type="secondary" style={{ fontWeight: 400 }}>
                    · Đã lấy {taken}/{total}
                  </Text>
                </span>
              }
              extra={
                p.canEdit &&
                taken < total && (
                  <Button size="small" onClick={() => p.onScreenChange("bulk")}>
                    Chọn nhiều
                  </Button>
                )
              }
            >
              {picker("calc(100vh - 320px)")}
            </Card>
          </Col>
          <Col span={15}>
            {sampleCard}
            {footer}
          </Col>
        </Row>
      ) : (
        <>
          {sampleCard}
          {footer}
        </>
      )}

      {!p.isTablet && (
        <Drawer
          placement="bottom"
          height="80%"
          open={p.pickerOpen}
          onClose={() => p.onPickerOpenChange(false)}
          title={`Chọn mẫu · Đã lấy ${taken}/${total}`}
          styles={{ body: { padding: 12 } }}
        >
          {picker("calc(80vh - 170px)")}
        </Drawer>
      )}

      {p.isTablet && (
        <Modal
          open={p.screen === "bulk"}
          title="Nhập nhiều mẫu cùng lúc"
          onCancel={() => p.onScreenChange("sample")}
          footer={null}
          width={640}
        >
          {bulkPanel(true)}
        </Modal>
      )}
    </Space>
  );
};

export default SamplingEntryTouch;
