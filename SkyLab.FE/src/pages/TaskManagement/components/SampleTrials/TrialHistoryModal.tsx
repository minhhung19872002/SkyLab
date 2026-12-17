import React, { useEffect, useMemo, useState } from "react";
import { Button, Empty, Modal, Spin, Typography } from "antd";
import { laboratoryTaskService } from "../../../../services/laboratoryTaskService";
import { IndicatorName } from "../../../../components/common";
import {
  LaboratoryTaskIndicatorDto,
  SampleTrialEventDto,
  SampleTrialEventType,
  SampleTrialHistoryDto,
  SampleTrialHistoryItemDto,
  SampleTrialStatus,
} from "../../../../types/laboratoryTask";
import { getApiErrorMessage } from "../../../../utils/errorHandler";
import { formatDateTime } from "./utils";

const { Text } = Typography;

type EventKind = "reject" | "approve" | "submit" | "assign";

const kindOf = (t: SampleTrialEventType): EventKind => {
  switch (t) {
    case SampleTrialEventType.Rejected:
    case SampleTrialEventType.QualityRejected:
      return "reject";
    case SampleTrialEventType.Approved:
      return "approve";
    case SampleTrialEventType.Submitted:
      return "submit";
    default:
      return "assign";
  }
};

const KIND_META: Record<EventKind, { label: string; color: string; textStyle: React.CSSProperties }> = {
  reject: { label: "Từ chối", color: "#cf1322", textStyle: { background: "#fff1f0", border: "1px solid #ffccc7" } },
  approve: { label: "Đã duyệt", color: "#389e0d", textStyle: { background: "#f6ffed", border: "1px solid #b7eb8f" } },
  submit: { label: "Gửi kết quả", color: "#096dd9", textStyle: { background: "#fafafa" } },
  assign: { label: "Phân công", color: "#8c8c8c", textStyle: { background: "#fafafa" } },
};

const eventTitle = (e: SampleTrialEventDto) => {
  switch (e.eventType) {
    case SampleTrialEventType.Assigned:
      return "Phân công";
    case SampleTrialEventType.Unassigned:
      return "Gỡ người thực hiện";
    case SampleTrialEventType.Submitted:
      return "Gửi kết quả";
    case SampleTrialEventType.Approved:
      return "Đã duyệt";
    case SampleTrialEventType.Rejected:
      return "Từ chối";
    case SampleTrialEventType.QualityRejected:
      return "QLCL từ chối";
    default:
      return "";
  }
};

const roleLabel = (e: SampleTrialEventDto) => {
  switch (kindOf(e.eventType)) {
    case "reject":
      return "Người từ chối";
    case "approve":
      return "Người duyệt";
    case "submit":
      return "Người thực hiện";
    default:
      return "Người thao tác";
  }
};

const statusChip = (item: SampleTrialHistoryItemDto): { label: string; style: React.CSSProperties } => {
  switch (item.status) {
    case SampleTrialStatus.Approved:
      return { label: "Đã duyệt", style: { background: "#f6ffed", border: "1px solid #b7eb8f", color: "#237804" } };
    case SampleTrialStatus.Rejected:
      return {
        label: item.isRejectedByQuality ? "QLCL trả về" : "Chờ xử lý",
        style: { background: "#fff7e6", border: "1px solid #ffd591", color: "#ad4e00" },
      };
    case SampleTrialStatus.Entered:
      return { label: "Chờ duyệt", style: { background: "#e6f4ff", border: "1px solid #91caff", color: "#0958d9" } };
    default:
      return { label: "Chưa gửi KQ", style: { background: "#fff", border: "1px solid #d9d9d9", color: "#595959" } };
  }
};

const pill = (on: boolean): React.CSSProperties => ({
  borderRadius: 16,
  ...(on ? { background: "#096dd9", borderColor: "#096dd9", color: "#fff" } : {}),
});

export interface TrialHistoryModalProps {
  /** Chỉ tiêu đang xem lịch sử; undefined = đóng. Dùng chung QLCV + màn TNV nên chỉ cần id + tên */
  indicator?: Pick<LaboratoryTaskIndicatorDto, "id" | "indicatorName" | "indicatorFormattedName">;
  sampleTitle?: string;
  onClose: () => void;
}

/** Popup "Lịch sử thử nghiệm" của 1 chỉ tiêu × mẫu: các lần gửi / duyệt / từ chối theo từng mẫu thử */
const TrialHistoryModal: React.FC<TrialHistoryModalProps> = ({ indicator, sampleTitle, onClose }) => {
  const [data, setData] = useState<SampleTrialHistoryDto | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [who, setWho] = useState("");
  const [kind, setKind] = useState<EventKind | "">("");
  const [openCodes, setOpenCodes] = useState<Record<string, boolean>>({});

  const indicatorId = indicator?.id;

  useEffect(() => {
    if (!indicatorId) return;
    let cancelled = false;
    setData(null);
    setError(null);
    setWho("");
    setKind("");
    setLoading(true);
    laboratoryTaskService
      .getTrialHistory(indicatorId)
      .then((res) => {
        if (cancelled) return;
        setData(res);
        // Mở sẵn mẫu thử có sự kiện mới nhất
        const latest = [...res.trials].sort((a, b) =>
          (b.events[0]?.eventDate ?? "").localeCompare(a.events[0]?.eventDate ?? ""),
        )[0];
        setOpenCodes(latest ? { [latest.trialId]: true } : {});
      })
      .catch((e) => !cancelled && setError(getApiErrorMessage(e, "Không thể tải lịch sử thử nghiệm")))
      .finally(() => !cancelled && setLoading(false));
    return () => {
      cancelled = true;
    };
  }, [indicatorId]);

  const items = useMemo(
    () =>
      [...(data?.trials ?? [])].sort((a, b) =>
        (b.events[0]?.eventDate ?? "").localeCompare(a.events[0]?.eventDate ?? ""),
      ),
    [data],
  );

  // Người thực hiện: người đang được giao + người từng gửi KQ
  const people = useMemo(() => {
    const map = new Map<string, string>();
    items.forEach((it) => {
      it.assignees.forEach((a) => map.set(a.userId, a.userName || ""));
      it.events
        .filter((e) => e.eventType === SampleTrialEventType.Submitted && e.actorId)
        .forEach((e) => map.set(e.actorId!, e.actorName || ""));
    });
    return [...map.entries()].map(([id, name]) => ({ id, name: name || "(Không xác định)" }));
  }, [items]);

  const involves = (it: SampleTrialHistoryItemDto, userId: string) =>
    it.assignees.some((a) => a.userId === userId) ||
    it.events.some((e) => e.eventType === SampleTrialEventType.Submitted && e.actorId === userId);

  const allEvents = items.flatMap((it) => it.events);
  const nKind = (k: EventKind) => allEvents.filter((e) => kindOf(e.eventType) === k).length;
  const nRejectedTrials = items.filter((it) => it.events.some((e) => kindOf(e.eventType) === "reject")).length;
  const nApprovedTrials = items.filter((it) => it.status === SampleTrialStatus.Approved).length;

  const shown = items.filter(
    (it) =>
      (!who || involves(it, who)) && (!kind || it.events.some((e) => kindOf(e.eventType) === kind)),
  );
  const allOpen = shown.length > 0 && shown.every((it) => openCodes[it.trialId]);

  return (
    <Modal
      title="Lịch sử thử nghiệm"
      open={!!indicator}
      onCancel={onClose}
      width={856}
      destroyOnHidden
      footer={
        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
          <Text type="secondary" style={{ fontSize: 12 }}>
            Người thực hiện cần xử lý lại các mẫu thử bị từ chối rồi gửi lại kết quả.
          </Text>
          <Button onClick={onClose}>Đóng</Button>
        </div>
      }
      styles={{ body: { maxHeight: "70vh", overflowY: "auto" } }}
    >
      <div style={{ display: "flex", justifyContent: "space-between", gap: 12, marginBottom: 12 }}>
        <div>
          <div style={{ fontWeight: 600, fontSize: 15 }}>
            {indicator && <IndicatorName name={indicator.indicatorName ?? ""} formattedName={indicator.indicatorFormattedName} />}
          </div>
          <Text type="secondary">{sampleTitle || data?.sampleCode}</Text>
        </div>
        {data && (
          <div style={{ display: "flex", gap: 6, alignItems: "flex-start" }}>
            <span style={{ borderRadius: 12, padding: "0 10px", fontSize: 12, border: "1px solid #ffa39e", background: "#fff1f0", color: "#cf1322" }}>
              {nRejectedTrials} mẫu thử bị từ chối
            </span>
            <span style={{ borderRadius: 12, padding: "0 10px", fontSize: 12, border: "1px solid #b7eb8f", background: "#f6ffed", color: "#237804" }}>
              {nApprovedTrials}/{items.length} đã duyệt
            </span>
          </div>
        )}
      </div>

      {loading && (
        <div style={{ textAlign: "center", padding: 32 }}>
          <Spin />
        </div>
      )}
      {error && <Text type="danger">{error}</Text>}

      {data && !loading && (
        <>
          {people.length > 0 && (
            <div style={{ marginBottom: 8 }}>
              <Text type="secondary" style={{ display: "block", marginBottom: 4, fontSize: 12 }}>
                Lọc theo người thực hiện
              </Text>
              <div style={{ display: "flex", flexWrap: "wrap", gap: 6 }}>
                <Button size="small" style={pill(who === "")} onClick={() => setWho("")}>
                  Tất cả ({items.length})
                </Button>
                {people.map((p) => (
                  <Button key={p.id} size="small" style={pill(who === p.id)} onClick={() => setWho(p.id)}>
                    {p.name} ({items.filter((it) => involves(it, p.id)).length})
                  </Button>
                ))}
              </div>
            </div>
          )}
          <div style={{ marginBottom: 12 }}>
            <Text type="secondary" style={{ display: "block", marginBottom: 4, fontSize: 12 }}>
              Loại sự kiện
            </Text>
            <div style={{ display: "flex", flexWrap: "wrap", gap: 6 }}>
              <Button size="small" style={pill(kind === "")} onClick={() => setKind("")}>
                Tất cả ({allEvents.length})
              </Button>
              {(["reject", "approve", "submit", "assign"] as EventKind[]).map((k) => (
                <Button key={k} size="small" style={pill(kind === k)} onClick={() => setKind(k)}>
                  {KIND_META[k].label} ({nKind(k)})
                </Button>
              ))}
            </div>
          </div>

          <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: 8 }}>
            <Text type="secondary">
              {shown.length}/{items.length} mẫu thử
            </Text>
            {shown.length > 0 && (
              <Button
                size="small"
                type="link"
                onClick={() => {
                  const next = { ...openCodes };
                  shown.forEach((it) => (next[it.trialId] = !allOpen));
                  setOpenCodes(next);
                }}
              >
                {allOpen ? "Thu gọn tất cả" : "Mở tất cả"}
              </Button>
            )}
          </div>

          {shown.length === 0 && <Empty description="Không có lịch sử phù hợp" />}

          <div style={{ display: "flex", flexDirection: "column", gap: 10 }}>
            {shown.map((it) => {
              const last = it.events[0];
              const bar = last ? KIND_META[kindOf(last.eventType)].color : "#d9d9d9";
              const nRej = it.events.filter((e) => kindOf(e.eventType) === "reject").length;
              const lastResult = it.events.find((e) => e.result)?.result;
              const chip = statusChip(it);
              const open = !!openCodes[it.trialId];
              const list = it.events.filter((e) => !kind || kindOf(e.eventType) === kind);
              return (
                <div
                  key={it.trialId}
                  style={{ border: "1px solid #f0f0f0", borderLeft: `4px solid ${bar}`, borderRadius: 12, overflow: "hidden" }}
                >
                  <div
                    role="button"
                    tabIndex={0}
                    aria-expanded={open}
                    onClick={() => setOpenCodes({ ...openCodes, [it.trialId]: !open })}
                    style={{ padding: "10px 14px", cursor: "pointer", background: "#fff" }}
                  >
                    <div style={{ display: "flex", justifyContent: "space-between", gap: 8 }}>
                      <span>
                        <Text strong>{it.code}</Text>{" "}
                        <Text type="secondary" style={{ fontSize: 13 }}>
                          Kết quả mới nhất: {lastResult || "—"}
                        </Text>
                      </span>
                      <span style={{ display: "flex", gap: 6 }}>
                        <span
                          style={{
                            borderRadius: 12,
                            padding: "0 10px",
                            fontSize: 12,
                            ...(nRej
                              ? { border: "1px solid #ffa39e", background: "#fff1f0", color: "#cf1322" }
                              : { border: "1px solid #d9d9d9", background: "#fff", color: "#595959" }),
                          }}
                        >
                          {nRej ? `Từ chối ${nRej} lần` : "Chưa bị từ chối"}
                        </span>
                        <span style={{ borderRadius: 12, padding: "0 10px", fontSize: 12, ...chip.style }}>{chip.label}</span>
                      </span>
                    </div>
                    <div style={{ marginTop: 4, fontSize: 13 }}>
                      <Text type="secondary">Người thực hiện: </Text>
                      {it.assignees.length ? it.assignees.map((a) => a.userName).filter(Boolean).join(", ") : "Chưa phân công"}
                    </div>
                  </div>
                  {open && (
                    <div style={{ padding: "4px 14px 12px", borderTop: "1px solid #f5f5f5" }}>
                      {list.length === 0 && <Text type="secondary">Chưa có sự kiện.</Text>}
                      {list.map((e, idx) => {
                        const meta = KIND_META[kindOf(e.eventType)];
                        const isSubmit = e.eventType === SampleTrialEventType.Submitted;
                        const isAssign = kindOf(e.eventType) === "assign";
                        return (
                          <div key={e.id} style={{ display: "flex", gap: 10, paddingTop: 10 }}>
                            <span style={{ display: "flex", flexDirection: "column", alignItems: "center", paddingTop: 5 }}>
                              <span style={{ width: 10, height: 10, borderRadius: 5, background: meta.color, flex: "none" }} />
                              {idx < list.length - 1 && (
                                <span style={{ width: 2, flex: 1, background: "#f0f0f0", marginTop: 4 }} />
                              )}
                            </span>
                            <div style={{ flex: 1, minWidth: 0 }}>
                              <div style={{ display: "flex", gap: 10, flexWrap: "wrap", fontSize: 13 }}>
                                <span style={{ color: meta.color, fontWeight: 500 }}>
                                  {eventTitle(e)}
                                  {e === it.events[0] ? " (mới nhất)" : ""}
                                </span>
                                <Text type="secondary">{formatDateTime(e.eventDate)}</Text>
                                {!isAssign && e.result && <span>Kết quả: {e.result}</span>}
                              </div>
                              <div style={{ fontSize: 13 }}>
                                <Text type="secondary">{roleLabel(e)}: </Text>
                                {e.eventType === SampleTrialEventType.QualityRejected ? e.actorName || "QLCL" : e.actorName || "—"}
                              </div>
                              {isAssign && e.userNames.length > 0 && (
                                <div style={{ fontSize: 13 }}>
                                  <Text type="secondary">
                                    {e.eventType === SampleTrialEventType.Assigned ? "Giao cho: " : "Gỡ: "}
                                  </Text>
                                  {e.userNames.filter(Boolean).join(", ")}
                                </div>
                              )}
                              {isSubmit ? (
                                <div style={{ fontSize: 13 }}>
                                  <Text type="secondary">Ghi chú: </Text>
                                  {e.comment || "Không có ghi chú"}
                                </div>
                              ) : (
                                e.comment && (
                                  <div style={{ ...meta.textStyle, borderRadius: 8, padding: "6px 10px", marginTop: 4, whiteSpace: "pre-wrap" }}>
                                    {e.comment}
                                  </div>
                                )
                              )}
                            </div>
                          </div>
                        );
                      })}
                    </div>
                  )}
                </div>
              );
            })}
          </div>
        </>
      )}
    </Modal>
  );
};

export default TrialHistoryModal;
