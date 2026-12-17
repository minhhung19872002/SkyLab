import React, { useEffect, useMemo, useState } from "react";
import { Button, Checkbox, Empty, Input, Modal, Radio, Typography } from "antd";
import { IndicatorName } from "../../../../components/common";
import {
  LaboratoryTaskIndicatorDto,
  SampleTrialAssignMode,
  SampleTrialDto,
  UserLookupDto,
} from "../../../../types/laboratoryTask";
import { assigneeName, stripDiacritics, userLabel } from "./utils";

const { Text } = Typography;

export interface BulkAssignScopeRow {
  indicator: LaboratoryTaskIndicatorDto;
  trials: SampleTrialDto[];
}

export interface BulkAssignScopeSample {
  sampleId: string;
  title: string;
  rows: BulkAssignScopeRow[];
}

export interface BulkAssignModalProps {
  open: boolean;
  scope: BulkAssignScopeSample[];
  technicians: UserLookupDto[];
  onCancel: () => void;
  /** Handler tự try/catch, tự đóng modal khi thành công */
  onSave: (
    trialIds: string[],
    userIds: string[],
    mode: SampleTrialAssignMode.Add | SampleTrialAssignMode.Replace,
    reason?: string,
  ) => Promise<void>;
}

const sectionTitle: React.CSSProperties = { fontWeight: 600, marginBottom: 8, display: "block" };
const box: React.CSSProperties = { border: "1px solid #f0f0f0", borderRadius: 8, padding: 12, marginBottom: 12 };
const trialChip: React.CSSProperties = {
  display: "inline-flex",
  alignItems: "center",
  gap: 4,
  padding: "0 4px 0 8px",
  lineHeight: "22px",
  borderRadius: 11,
  background: "#f5f5f5",
  border: "1px solid #e8e8e8",
  fontSize: 12,
};

/** Popup "Phân công hàng loạt" người thực hiện cho nhiều mẫu thử */
const BulkAssignModal: React.FC<BulkAssignModalProps> = ({ open, scope, technicians, onCancel, onSave }) => {
  const [query, setQuery] = useState("");
  const [selected, setSelected] = useState<string[]>([]);
  const [mode, setMode] = useState<"add" | "replace">("add");
  const [reason, setReason] = useState("");
  const [showErrors, setShowErrors] = useState(false);
  const [removed, setRemoved] = useState<Set<string>>(new Set());
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    if (!open) return;
    setQuery("");
    setSelected([]);
    setMode("add");
    setReason("");
    setShowErrors(false);
    setRemoved(new Set());
  }, [open]);

  const activeScope = useMemo(
    () =>
      scope
        .map((s) => ({
          ...s,
          rows: s.rows
            .map((r) => ({ ...r, trials: r.trials.filter((t) => !removed.has(t.id)) }))
            .filter((r) => r.trials.length > 0),
        }))
        .filter((s) => s.rows.length > 0),
    [scope, removed],
  );

  const activeTrials = activeScope.flatMap((s) => s.rows.flatMap((r) => r.trials));
  const nRows = activeScope.reduce((a, s) => a + s.rows.length, 0);

  const nameOf = (id: string) => {
    const t = technicians.find((x) => x.id === id);
    return t ? userLabel(t) : id;
  };

  const q = stripDiacritics(query.trim());
  const shownPeople = technicians.filter((t) => !q || stripDiacritics(userLabel(t)).includes(q));

  const isReplace = mode === "replace";
  const reasonError = showErrors && isReplace && !reason.trim();
  const peopleError = showErrors && selected.length === 0;

  let changed = 0;
  const preview = activeScope.map((s) => ({
    title: s.title,
    items: s.rows.flatMap((r) =>
      r.trials.map((t) => {
        const nowIds = t.assignees.map((a) => a.userId);
        const afterIds = isReplace ? [...selected] : [...nowIds, ...selected.filter((id) => !nowIds.includes(id))];
        const same =
          afterIds.length === nowIds.length && afterIds.every((id) => nowIds.includes(id));
        if (!same) changed++;
        return {
          trial: t,
          indicator: r.indicator,
          now: t.assignees.map((a) => assigneeName(a.userId, a.userName, technicians)).join(", "),
          after: afterIds
            .map((id) => {
              const a = t.assignees.find((x) => x.userId === id);
              return assigneeName(id, a?.userName, technicians);
            })
            .join(", "),
          same,
        };
      }),
    ),
  }));

  const handleSave = async () => {
    if (activeTrials.length === 0) return;
    if (selected.length === 0 || (isReplace && !reason.trim())) {
      setShowErrors(true);
      return;
    }
    setSaving(true);
    try {
      await onSave(
        activeTrials.map((t) => t.id),
        selected,
        isReplace ? SampleTrialAssignMode.Replace : SampleTrialAssignMode.Add,
        isReplace ? reason.trim() : undefined,
      );
    } finally {
      setSaving(false);
    }
  };

  const toggle = (id: string, on: boolean) =>
    setSelected((prev) => (on ? [...prev, id] : prev.filter((x) => x !== id)));

  return (
    <Modal
      title="Phân công hàng loạt"
      open={open}
      onCancel={() => !saving && onCancel()}
      width={736}
      destroyOnHidden
      footer={[
        <Button key="cancel" onClick={onCancel} disabled={saving}>
          Hủy
        </Button>,
        <Button
          key="save"
          type="primary"
          loading={saving}
          disabled={activeTrials.length === 0}
          onClick={handleSave}
        >
          Lưu phân công ({activeTrials.length} mẫu thử)
        </Button>,
      ]}
      styles={{ body: { maxHeight: "70vh", overflowY: "auto", paddingRight: 4 } }}
    >
      {/* 1. Phạm vi */}
      <div style={box}>
        <Text style={sectionTitle}>1. Phạm vi phân công</Text>
        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: 8 }}>
          <Text type="secondary">
            Sẽ phân công cùng lúc <b>{activeScope.length} mẫu</b> · <b>{nRows} chỉ tiêu</b> ·{" "}
            <b>{activeTrials.length} mẫu thử</b>
          </Text>
          {removed.size > 0 && (
            <Button size="small" type="link" onClick={() => setRemoved(new Set())}>
              Khôi phục đã bỏ
            </Button>
          )}
        </div>
        {activeTrials.length === 0 && <Empty description="Chưa có mẫu thử nào trong phạm vi phân công." />}
        {activeScope.map((s) => (
          <div key={s.sampleId} style={{ marginBottom: 8 }}>
            <div style={{ display: "flex", justifyContent: "space-between", background: "#fafafa", padding: "4px 8px", borderRadius: 4 }}>
              <Text strong>{s.title}</Text>
              <Text type="secondary" style={{ fontSize: 12 }}>
                {s.rows.length} chỉ tiêu - {s.rows.reduce((a, r) => a + r.trials.length, 0)} mẫu thử
              </Text>
            </div>
            {s.rows.map((r) => (
              <div key={r.indicator.id} style={{ display: "flex", gap: 12, padding: "6px 8px", borderBottom: "1px dashed #f0f0f0" }}>
                <div style={{ width: 220, flexShrink: 0 }}>
                  <div>
                    <IndicatorName name={r.indicator.indicatorName ?? ""} formattedName={r.indicator.indicatorFormattedName} />
                  </div>
                  <Text type="secondary" style={{ fontSize: 12 }}>
                    {r.indicator.methodName || "—"}
                  </Text>
                </div>
                <div style={{ display: "flex", flexWrap: "wrap", gap: 6, alignItems: "flex-start" }}>
                  {r.trials.map((t) => (
                    <span key={t.id} style={trialChip}>
                      {t.code}
                      <Button
                        type="text"
                        size="small"
                        aria-label={`Bỏ ${t.code}`}
                        style={{ width: 18, height: 18, minWidth: 18, padding: 0, lineHeight: 1 }}
                        onClick={() => setRemoved((prev) => new Set(prev).add(t.id))}
                      >
                        ×
                      </Button>
                    </span>
                  ))}
                </div>
              </div>
            ))}
          </div>
        ))}
      </div>

      {/* 2. Người thực hiện */}
      <div style={{ ...box, borderColor: peopleError ? "#ff4d4f" : "#f0f0f0" }}>
        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
          <Text style={{ ...sectionTitle, marginBottom: 0 }}>
            2. Chọn người thực hiện{" "}
            <Text type="secondary" style={{ fontWeight: 400 }}>
              ({selected.length ? `đã chọn ${selected.length}/${technicians.length} người` : "chưa chọn"})
            </Text>
          </Text>
          {selected.length > 0 && (
            <Button size="small" type="link" onClick={() => setSelected([])}>
              Bỏ chọn tất cả
            </Button>
          )}
        </div>
        <Input
          allowClear
          placeholder="Tìm nhân viên theo tên"
          value={query}
          onChange={(e) => setQuery(e.target.value)}
          style={{ margin: "8px 0" }}
        />
        {selected.length > 0 && (
          <div style={{ display: "flex", flexWrap: "wrap", gap: 6, marginBottom: 8 }}>
            {selected.map((id) => (
              <span key={id} style={{ ...trialChip, background: "#e6f4ff", borderColor: "#91caff", color: "#0958d9" }}>
                {nameOf(id)}
                <Button
                  type="text"
                  size="small"
                  aria-label={`Bỏ chọn ${nameOf(id)}`}
                  style={{ width: 18, height: 18, minWidth: 18, padding: 0, lineHeight: 1 }}
                  onClick={() => toggle(id, false)}
                >
                  ×
                </Button>
              </span>
            ))}
          </div>
        )}
        <div
          style={{
            display: "grid",
            gridTemplateColumns: "1fr 1fr",
            gap: 6,
            maxHeight: 200,
            overflowY: "auto",
          }}
        >
          {shownPeople.map((t) => {
            const on = selected.includes(t.id);
            return (
              <label
                key={t.id}
                style={{
                  display: "flex",
                  alignItems: "center",
                  gap: 8,
                  padding: "4px 8px",
                  border: `1px solid ${on ? "#096dd9" : "#d9d9d9"}`,
                  background: on ? "#e6f7ff" : "#fff",
                  borderRadius: 6,
                  cursor: "pointer",
                }}
              >
                <Checkbox checked={on} onChange={(e) => toggle(t.id, e.target.checked)} />
                <span>{userLabel(t)}</span>
              </label>
            );
          })}
          {shownPeople.length === 0 && <Text type="secondary">Không tìm thấy nhân viên phù hợp.</Text>}
        </div>
        <Text type="secondary" style={{ fontSize: 12, display: "block", marginTop: 6 }}>
          Hiển thị {shownPeople.length}/{technicians.length} nhân viên.
        </Text>
        {peopleError && <Text type="danger">Vui lòng chọn ít nhất một người thực hiện.</Text>}
      </div>

      {/* 3. Cách áp dụng */}
      <div style={box}>
        <Text style={sectionTitle}>3. Cách áp dụng</Text>
        <Radio.Group value={mode} onChange={(e) => setMode(e.target.value)} style={{ display: "flex", flexDirection: "column", gap: 4 }}>
          <Radio value="add">Thêm vào người đã có (giữ nguyên người cũ)</Radio>
          <Radio value="replace">Thay bằng người đã chọn (bắt buộc nhập lý do)</Radio>
        </Radio.Group>
        {isReplace && (
          <>
            <Input
              style={{ marginTop: 8 }}
              placeholder="Ví dụ: TNV nghỉ đột xuất"
              value={reason}
              status={reasonError ? "error" : undefined}
              onChange={(e) => setReason(e.target.value)}
              maxLength={1000}
            />
            {reasonError && <Text type="danger">Vui lòng nhập lý do trước khi lưu.</Text>}
          </>
        )}
      </div>

      {/* 4. Xem trước */}
      <div style={{ ...box, marginBottom: 0 }}>
        <div style={{ display: "flex", justifyContent: "space-between" }}>
          <Text style={sectionTitle}>4. Xem trước</Text>
          {activeTrials.length > 0 && (
            <Text type="secondary">
              Thay đổi {changed}/{activeTrials.length} mẫu thử
            </Text>
          )}
        </div>
        <div style={{ display: "grid", gridTemplateColumns: "2fr 1.5fr 1.5fr", gap: 8, padding: "4px 8px", background: "#fafafa", fontWeight: 500 }}>
          <span>Mẫu thử / Chỉ tiêu</span>
          <span>Hiện tại</span>
          <span>Sau khi lưu</span>
        </div>
        {preview.map((g) => (
          <div key={g.title}>
            <div style={{ padding: "6px 8px 2px", color: "#8c8c8c", fontSize: 12 }}>{g.title}</div>
            {g.items.map((p) => (
              <div
                key={p.trial.id}
                style={{ display: "grid", gridTemplateColumns: "2fr 1.5fr 1.5fr", gap: 8, padding: "4px 8px", borderBottom: "1px solid #f5f5f5" }}
              >
                <span>
                  <Text strong style={{ fontSize: 13 }}>
                    {p.trial.code}
                  </Text>{" "}
                  <Text type="secondary" style={{ fontSize: 12 }}>
                    {p.indicator.indicatorName}
                  </Text>
                </span>
                <span style={{ color: "#595959" }}>{p.now || "Chưa có người"}</span>
                <span style={p.same ? { color: "#595959" } : { color: "#0958d9", fontWeight: 500 }}>
                  {p.after || "Chưa có người"}
                </span>
              </div>
            ))}
          </div>
        ))}
      </div>
    </Modal>
  );
};

export default BulkAssignModal;
