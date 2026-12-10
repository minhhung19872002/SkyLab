import React from "react";
import { Button, Drawer, Modal } from "antd";
import {
  AppstoreOutlined,
  ArrowLeftOutlined,
  CheckCircleOutlined,
  CheckSquareOutlined,
  CloseOutlined,
  DownOutlined,
  LeftOutlined,
  RightOutlined,
  UndoOutlined,
} from "../../../components/common/Icon";
import { SamplingTicketDto, SamplingTicketStatus } from "../../../types/samplingTicket";
import AsyncButton from "../shared/AsyncButton";
import SamplingStatusTag from "../shared/SamplingStatusTag";
import BulkTouchPanel, { BulkTouchFooter } from "./BulkTouchPanel";
import EntryBanners from "./EntryBanners";
import FinishPanel, { FinishFooter } from "./FinishPanel";
import SampleEntryFields from "./SampleEntryFields";
import SampleHeroCard from "./SampleHeroCard";
import SamplePickerList from "./SamplePickerList";
import TakenSampleSummary from "./TakenSampleSummary";
import { PickerFilter, SampleDraft, SpecimenTypeOption, TouchScreen } from "./utils";

export interface SamplingEntryTouchProps {
  ticket: SamplingTicketDto;
  /** iPad: danh sách mẫu cột trái, nhập nhiều / hoàn tất trong hộp thoại */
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

/** Tiêu đề hộp thoại iPad: tên + số phiếu */
const DialogTitle: React.FC<{ title: string; code: string }> = ({ title, code }) => (
  <span className="sampling-dialog-title">
    {title} <span className="sampling-dialog-code">{code}</span>
  </span>
);

/**
 * Luồng lấy mẫu tại hiện trường trên mobile / iPad (theo mock BA, màu theo hệ thống):
 * từng mẫu một, chụp ảnh, chọn nhiều mẫu → nhập chung, hoàn tất phiếu.
 */
const SamplingEntryTouch: React.FC<SamplingEntryTouchProps> = (p) => {
  const { ticket, isTablet } = p;
  const items = ticket.items;
  const total = items.length;
  const taken = items.filter((i) => i.isTaken).length;
  const pendingCount = total - taken;
  const idx = Math.max(
    0,
    items.findIndex((i) => i.id === p.currentId)
  );
  const current = items[idx];
  const draft = current ? p.drafts[current.id] : undefined;
  const approved =
    ticket.status === SamplingTicketStatus.NotSampled || ticket.status === SamplingTicketStatus.Sampled;
  const canBulk = p.canEdit && pendingCount > 0;
  const selectedCount = p.bulkSelected.length;
  const allPendingSelected = pendingCount > 0 && selectedCount === pendingCount;
  const toSample = () => p.onScreenChange("sample");

  const topBar = (label: string, onBackClick: () => void, right?: React.ReactNode) => (
    <div className="sampling-touch-topbar">
      <Button type="text" size="large" icon={<ArrowLeftOutlined />} aria-label="Quay lại" onClick={onBackClick} />
      <div className="sampling-touch-topbar-title">
        <div className="sampling-touch-topbar-label">{label}</div>
        <div className="sampling-touch-topbar-code">{ticket.ticketNumber}</div>
      </div>
      <SamplingStatusTag status={ticket.displayStatus} size="small" />
      {right}
    </div>
  );

  if (!approved) {
    return (
      <div className="sampling-touch">
        {topBar("Lấy mẫu", p.onBack)}
        <EntryBanners ticket={ticket} canEdit={p.canEdit} />
      </div>
    );
  }

  const selectAllButton = pendingCount > 0 && (
    <Button type="link" onClick={p.onBulkSelectAllPending} style={{ padding: 0 }}>
      {allPendingSelected ? "Bỏ chọn tất cả" : `Chọn tất cả chưa lấy (${pendingCount})`}
    </Button>
  );

  const pickerList = (multi: boolean) => (
    <SamplePickerList
      items={items}
      currentId={current?.id}
      filter={p.pickerFilter}
      search={p.pickerSearch}
      multi={multi}
      selectedIds={p.bulkSelected}
      onFilterChange={p.onPickerFilterChange}
      onSearchChange={p.onPickerSearchChange}
      onPick={p.onPick}
      onToggleSelect={p.onBulkToggle}
    />
  );

  const bulkPanel = (inDialog: boolean) => (
    <BulkTouchPanel
      items={items}
      selectedIds={p.bulkSelected}
      draft={p.bulkDraft}
      specimenTypes={p.specimenTypes}
      canEdit={p.canEdit}
      inDialog={inDialog}
      onEditSelection={() => p.onScreenChange("select")}
      onDraftChange={p.onBulkDraftChange}
    />
  );

  // ── Mobile: các màn phụ chiếm toàn trang ──
  if (!isTablet && p.screen === "finish") {
    return (
      <div className="sampling-touch">
        {topBar("Hoàn tất phiếu", toSample)}
        <FinishPanel ticket={ticket} onReview={toSample} />
        <div className="sampling-mobile-footer">
          <FinishFooter ticket={ticket} canEdit={p.canEdit} onComplete={p.onComplete} />
        </div>
      </div>
    );
  }

  if (!isTablet && p.screen === "select") {
    return (
      <div className="sampling-touch">
        {topBar("Chọn mẫu", toSample)}
        <section className="sampling-touch-card">{pickerList(true)}</section>
        <div className="sampling-mobile-footer">
          <div className="sampling-touch-actions">
            <div className="sampling-touch-actions-row is-between">
              <span className="sampling-touch-note">Đã chọn {selectedCount} mẫu</span>
              {selectAllButton}
            </div>
            <Button
              type="primary"
              size="large"
              block
              className="sampling-btn-touch"
              disabled={selectedCount === 0}
              onClick={() => p.onScreenChange("bulk")}
            >
              {`Nhập thông tin cho ${selectedCount} mẫu`}
            </Button>
          </div>
        </div>
      </div>
    );
  }

  if (!isTablet && p.screen === "bulk") {
    return (
      <div className="sampling-touch">
        {topBar("Nhập nhiều mẫu", () => p.onScreenChange("select"))}
        {bulkPanel(false)}
        <div className="sampling-mobile-footer">
          <BulkTouchFooter count={selectedCount} canEdit={p.canEdit} onApply={p.onBulkApply} />
        </div>
      </div>
    );
  }

  // ── Màn nhập từng mẫu ──
  const sampleBody =
    current &&
    (current.isTaken ? (
      <section className="sampling-touch-card is-done">
        <div className="sampling-touch-card-head">
          <h3 className="sampling-touch-card-title">Thông tin mẫu</h3>
          <span className="sampling-touch-card-meta is-success">
            <CheckCircleOutlined /> Đã lấy{current.takenByName ? ` · ${current.takenByName}` : ""}
          </span>
        </div>
        <TakenSampleSummary item={current} imageSize={isTablet ? 120 : 96} />
        {p.canEdit && (
          <AsyncButton
            size="large"
            block
            className="sampling-btn-touch"
            icon={<UndoOutlined />}
            onClick={() => p.onRevert(current.id)}
            style={{ marginTop: 16 }}
          >
            Sửa lại mẫu này
          </AsyncButton>
        )}
      </section>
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
    ));

  const isLast = idx >= total - 1;
  const primaryAction =
    current &&
    (!current.isTaken ? (
      <AsyncButton
        type="primary"
        size="large"
        block
        className="sampling-btn-touch"
        disabled={!p.canEdit}
        onClick={() => p.onConfirm(current.id)}
      >
        {`Xác nhận hoàn tất mẫu ${idx + 1}`}
      </AsyncButton>
    ) : isLast || pendingCount === 0 ? (
      <Button
        type="primary"
        size="large"
        block
        className="sampling-btn-touch"
        onClick={() => p.onScreenChange("finish")}
      >
        Hoàn tất phiếu
      </Button>
    ) : (
      <Button size="large" block className="sampling-btn-touch" onClick={p.onNext}>
        Mẫu tiếp theo <RightOutlined />
      </Button>
    ));

  const prevBtn = (
    <Button
      size="large"
      className="sampling-nav-btn"
      icon={<LeftOutlined />}
      disabled={idx === 0}
      onClick={p.onPrev}
      aria-label="Mẫu trước"
    />
  );
  const nextBtn = (
    <Button
      size="large"
      className="sampling-nav-btn"
      icon={<RightOutlined />}
      disabled={isLast}
      onClick={p.onNext}
      aria-label="Mẫu sau"
    />
  );

  const mobileFooter = current && (
    <div className="sampling-mobile-footer">
      <div className="sampling-touch-actions">
        <div className="sampling-touch-nav">
          {prevBtn}
          <Button size="large" className="sampling-nav-picker" onClick={() => p.onPickerOpenChange(true)}>
            Mẫu {idx + 1} / {total} <DownOutlined />
          </Button>
          {nextBtn}
        </div>
        {primaryAction}
        <div className="sampling-touch-actions-row is-between">
          <span className="sampling-touch-note">
            Đã lấy {taken}/{total}
          </span>
          <Button type="link" onClick={() => p.onScreenChange("finish")} style={{ padding: 0 }}>
            Hoàn tất phiếu <RightOutlined />
          </Button>
        </div>
      </div>
    </div>
  );

  const tabletFooter = current && (
    <div className="sampling-mobile-footer is-tablet">
      <div className="sampling-touch-nav">
        {prevBtn}
        <span className="sampling-nav-label">
          Mẫu {idx + 1} / {total}
        </span>
        {nextBtn}
      </div>
      <div className="sampling-touch-primary">{primaryAction}</div>
    </div>
  );

  if (!isTablet) {
    return (
      <div className="sampling-touch">
        {topBar(
          "Lấy mẫu",
          p.onBack,
          canBulk && (
            <Button
              size="large"
              icon={<AppstoreOutlined />}
              aria-label="Nhập nhiều mẫu"
              title="Nhập nhiều mẫu"
              onClick={() => p.onScreenChange("select")}
            />
          )
        )}
        <EntryBanners ticket={ticket} canEdit={p.canEdit} />
        {current && <SampleHeroCard ticket={ticket} item={current} index={idx + 1} total={total} />}
        {sampleBody}
        {mobileFooter}

        <Drawer
          placement="bottom"
          height="85%"
          rootClassName="sampling-sheet"
          open={p.pickerOpen}
          closable={false}
          onClose={() => p.onPickerOpenChange(false)}
          title={
            <div className="sampling-sheet-title">
              <span>Chọn mẫu</span>
              <span className="sampling-progress-text">
                Đã lấy {taken} / {total}
              </span>
            </div>
          }
          extra={
            <Button
              type="text"
              size="large"
              icon={<CloseOutlined />}
              aria-label="Đóng"
              onClick={() => p.onPickerOpenChange(false)}
            />
          }
        >
          {pickerList(false)}
        </Drawer>
      </div>
    );
  }

  // ── iPad: cột trái danh sách mẫu, cột phải nhập mẫu ──
  const multi = p.screen === "select" || p.screen === "bulk";
  return (
    <div className="sampling-touch">
      {topBar(
        "Lấy mẫu",
        p.onBack,
        <Button
          size="large"
          type={pendingCount === 0 ? "primary" : "default"}
          icon={<CheckSquareOutlined />}
          onClick={() => p.onScreenChange("finish")}
        >
          Hoàn tất phiếu ({taken}/{total})
        </Button>
      )}
      <EntryBanners ticket={ticket} canEdit={p.canEdit} />
      <div className="sampling-touch-split">
        <aside className="sampling-touch-side">
          <div className="sampling-touch-side-head">
            <div style={{ minWidth: 0 }}>
              <h3 className="sampling-touch-card-title">Danh sách mẫu</h3>
              <span className="sampling-progress-text">
                Đã lấy {taken} / {total}
              </span>
            </div>
            {canBulk && (
              <Button
                type={multi ? "primary" : "default"}
                ghost={multi}
                icon={<CheckSquareOutlined />}
                aria-pressed={multi}
                onClick={() => p.onScreenChange(multi ? "sample" : "select")}
              >
                {multi ? "Thoát chọn nhiều" : "Chọn nhiều"}
              </Button>
            )}
          </div>
          {pickerList(multi)}
          {multi && (
            <div className="sampling-touch-side-foot">
              <div className="sampling-touch-actions-row is-between">
                <span className="sampling-touch-note">Đã chọn {selectedCount}</span>
                {selectAllButton}
              </div>
              <Button
                type="primary"
                size="large"
                block
                className="sampling-btn-touch"
                disabled={selectedCount === 0}
                onClick={() => p.onScreenChange("bulk")}
              >
                {`Nhập ${selectedCount} mẫu`}
              </Button>
            </div>
          )}
        </aside>
        <div className="sampling-touch-main">
          {current && <SampleHeroCard ticket={ticket} item={current} index={idx + 1} total={total} />}
          {sampleBody}
          {tabletFooter}
        </div>
      </div>

      <Modal
        open={p.screen === "bulk"}
        width={720}
        title={<DialogTitle title="Nhập nhiều mẫu" code={ticket.ticketNumber} />}
        onCancel={() => p.onScreenChange("select")}
        className="sampling-touch-dialog"
        footer={
          <BulkTouchFooter
            count={selectedCount}
            canEdit={p.canEdit}
            onCancel={() => p.onScreenChange("select")}
            onApply={p.onBulkApply}
          />
        }
      >
        <div className="sampling-touch-stack">{bulkPanel(true)}</div>
      </Modal>

      <Modal
        open={p.screen === "finish"}
        width={640}
        title={<DialogTitle title="Hoàn tất phiếu" code={ticket.ticketNumber} />}
        onCancel={toSample}
        className="sampling-touch-dialog"
        footer={<FinishFooter ticket={ticket} canEdit={p.canEdit} onReview={toSample} onComplete={p.onComplete} />}
      >
        <div className="sampling-touch-stack">
          <FinishPanel ticket={ticket} inDialog onReview={toSample} />
        </div>
      </Modal>
    </div>
  );
};

export default SamplingEntryTouch;
