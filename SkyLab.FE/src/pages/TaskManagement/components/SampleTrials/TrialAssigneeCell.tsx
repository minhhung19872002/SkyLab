import React, { useMemo, useState } from "react";
import { Button, Checkbox, Input, Popover, Spin, Tooltip, Typography } from "antd";
import { SampleTrialDto, UserLookupDto } from "../../../../types/laboratoryTask";
import { assigneeName, trialHasTestingData, userLabel } from "./utils";

const { Text } = Typography;

const MAX_CHIPS = 2;

export interface TrialAssigneeCellProps {
  trial: SampleTrialDto;
  technicians: UserLookupDto[];
  /** Được thêm / gỡ người ở mẫu thử này */
  canAssign: boolean;
  /**
   * add = true: giao thêm userId; false: gỡ userId (reason bắt buộc khi mẫu thử đã có dữ liệu).
   * Handler tự try/catch, trả true khi thành công.
   */
  onAssignUser: (trialId: string, userId: string, add: boolean, reason?: string) => Promise<boolean>;
}

const chipStyle: React.CSSProperties = {
  display: "inline-block",
  maxWidth: 120,
  overflow: "hidden",
  textOverflow: "ellipsis",
  whiteSpace: "nowrap",
  padding: "0 8px",
  lineHeight: "22px",
  borderRadius: 11,
  background: "#e6f4ff",
  color: "#0958d9",
  fontSize: 13,
};

/**
 * Ô "Người thực hiện" của 1 mẫu thử: chip tên (tối đa 2 + "+n"), nút "+" mở danh sách KTV.
 * Tích = giao thêm, bỏ tích = gỡ (mẫu thử đã có KQ phải ghi lý do, không gỡ được người cuối cùng).
 * Widget tự quản state popover.
 */
const TrialAssigneeCell = React.memo<TrialAssigneeCellProps>(function TrialAssigneeCell({
  trial,
  technicians,
  canAssign,
  onAssignUser,
}) {
  const [open, setOpen] = useState(false);
  const [busyUserId, setBusyUserId] = useState<string | null>(null);
  const [pendingRemoveId, setPendingRemoveId] = useState<string | null>(null);
  const [reason, setReason] = useState("");
  const [reasonError, setReasonError] = useState(false);

  const assignedIds = useMemo(() => new Set(trial.assignees.map((a) => a.userId)), [trial.assignees]);
  const names = trial.assignees.map((a) => assigneeName(a.userId, a.userName, technicians));
  const needReason = trialHasTestingData(trial);

  // Người đã giao nhưng không còn trong danh sách KTV vẫn hiện để gỡ được
  const people = useMemo(() => {
    const list = technicians.map((t) => ({ id: t.id, name: userLabel(t) }));
    trial.assignees.forEach((a) => {
      if (!list.some((p) => p.id === a.userId)) list.push({ id: a.userId, name: a.userName || "(Không xác định)" });
    });
    return list;
  }, [technicians, trial.assignees]);

  const run = async (userId: string, add: boolean, r?: string) => {
    setBusyUserId(userId);
    try {
      const ok = await onAssignUser(trial.id, userId, add, r);
      if (ok) {
        setPendingRemoveId(null);
        setReason("");
        setReasonError(false);
      }
    } finally {
      setBusyUserId(null);
    }
  };

  const handleToggle = (userId: string, checked: boolean) => {
    if (checked) {
      void run(userId, true);
      return;
    }
    if (needReason) {
      setPendingRemoveId(userId);
      setReason("");
      setReasonError(false);
      return;
    }
    void run(userId, false);
  };

  const pendingName = people.find((p) => p.id === pendingRemoveId)?.name;

  const content = (
    <div style={{ width: 280 }} onClick={(e) => e.stopPropagation()}>
      <div style={{ maxHeight: 260, overflowY: "auto", display: "flex", flexDirection: "column", gap: 4 }}>
        {people.length === 0 && <Text type="secondary">Không có thử nghiệm viên</Text>}
        {people.map((p) => {
          // Mẫu thử đã có KQ phải luôn còn ít nhất 1 người thực hiện (BE cũng chặn)
          const isLastLocked = needReason && assignedIds.size === 1 && assignedIds.has(p.id);
          const checkbox = (
            <Checkbox
              key={p.id}
              checked={assignedIds.has(p.id) && pendingRemoveId !== p.id}
              disabled={!!busyUserId || isLastLocked || (!!pendingRemoveId && pendingRemoveId !== p.id)}
              onChange={(e) => handleToggle(p.id, e.target.checked)}
            >
              {p.name} {busyUserId === p.id && <Spin size="small" style={{ marginLeft: 4 }} />}
            </Checkbox>
          );
          return isLastLocked ? (
            <Tooltip key={p.id} title="Mẫu thử đã có kết quả, không thể gỡ người thực hiện cuối cùng. Thêm người khác trước khi gỡ.">
              <span style={{ width: "fit-content" }}>{checkbox}</span>
            </Tooltip>
          ) : (
            checkbox
          );
        })}
      </div>
      {pendingRemoveId && (
        <div style={{ marginTop: 8, padding: 8, background: "#fff7e6", borderRadius: 6 }}>
          <div style={{ fontSize: 13, marginBottom: 4 }}>
            Gỡ <b>{pendingName}</b> khỏi mẫu thử đã có kết quả — lý do (bắt buộc)
          </div>
          <Input.TextArea
            rows={2}
            value={reason}
            status={reasonError ? "error" : undefined}
            placeholder="Nhập lý do thay đổi"
            onChange={(e) => {
              setReason(e.target.value);
              if (e.target.value.trim()) setReasonError(false);
            }}
          />
          {reasonError && <div style={{ color: "#ff4d4f", fontSize: 13 }}>Vui lòng nhập lý do</div>}
          <div style={{ display: "flex", justifyContent: "flex-end", gap: 8, marginTop: 6 }}>
            <Button size="small" disabled={!!busyUserId} onClick={() => setPendingRemoveId(null)}>
              Hủy
            </Button>
            <Button
              size="small"
              danger
              type="primary"
              loading={!!busyUserId}
              onClick={() => {
                if (!reason.trim()) {
                  setReasonError(true);
                  return;
                }
                void run(pendingRemoveId, false, reason.trim());
              }}
            >
              Gỡ người
            </Button>
          </div>
        </div>
      )}
      <div style={{ marginTop: 8, fontSize: 13, color: "#8c8c8c" }}>
        Tích để giao thêm, bỏ tích để gỡ. Gỡ người ở mẫu thử đã có kết quả cần ghi lý do và phải còn ít nhất 1 người thực hiện.
      </div>
    </div>
  );

  const shown = names.slice(0, MAX_CHIPS);
  const more = names.slice(MAX_CHIPS);

  return (
    <div style={{ display: "flex", alignItems: "center", gap: 4, flexWrap: "wrap" }}>
      {names.length === 0 ? (
        <span style={{ ...chipStyle, background: "#fff7e6", color: "#ad4e00" }}>Chưa phân công</span>
      ) : (
        shown.map((n, i) => (
          <Tooltip key={i} title={n}>
            <span style={chipStyle}>{n}</span>
          </Tooltip>
        ))
      )}
      {more.length > 0 && (
        <Tooltip title={more.join(", ")}>
          <span style={{ ...chipStyle, background: "#f0f0f0", color: "#595959" }}>+{more.length}</span>
        </Tooltip>
      )}
      {canAssign && (
        <Popover
          open={open}
          onOpenChange={(v) => {
            if (busyUserId) return;
            setOpen(v);
            if (!v) setPendingRemoveId(null);
          }}
          trigger="click"
          placement="bottomLeft"
          title={`Người thực hiện · ${trial.code}`}
          content={content}
        >
          <Button
            size="small"
            type="dashed"
            style={{ width: 24, height: 22, padding: 0, lineHeight: 1 }}
            aria-label="Xem và thêm người thực hiện"
            onClick={(e) => e.stopPropagation()}
          >
            +
          </Button>
        </Popover>
      )}
    </div>
  );
});

export default TrialAssigneeCell;
