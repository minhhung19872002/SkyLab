import React, { useCallback, useEffect, useMemo, useState } from "react";
import { App, Form } from "antd";
import { useNavigate, useParams } from "react-router-dom";
import { PATH_ROUTES } from "../../constants/routes";
import { usePageTitleOverride } from "../../hooks/usePageTitle";
import { MOBILE_QUERY, useMediaQuery } from "../../hooks/useNavLayout";
import { samplingTicketService } from "../../services/samplingTicketService";
import { SamplingTicketDto, SamplingTicketStatus } from "../../types/samplingTicket";
import SamplingTicketDetailView from "./SamplingTicketDetail/SamplingTicketDetailView";
import { RejectFormValues } from "./SamplingTicketDetail/RejectTicketModal";
import { apiErrorMessage, getSamplingPermissions } from "./shared/utils";

const SamplingTicketDetailPage: React.FC = () => {
  const { id = "" } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { message } = App.useApp();
  const isMobile = useMediaQuery(MOBILE_QUERY);
  const [rejectForm] = Form.useForm<RejectFormValues>();

  const [ticket, setTicket] = useState<SamplingTicketDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [openKeys, setOpenKeys] = useState<string[]>([]);
  const [rejectOpen, setRejectOpen] = useState(false);

  usePageTitleOverride(ticket ? `Phiếu lấy mẫu ${ticket.ticketNumber}` : null);

  const perms = useMemo(getSamplingPermissions, []);

  /** Nhận phiếu mới từ server; mở sẵn các mẫu đã lấy (có ảnh để xem) */
  const applyTicket = useCallback((t: SamplingTicketDto) => {
    setTicket(t);
    setOpenKeys(t.items.filter((i) => i.isTaken).map((i) => i.id));
  }, []);

  useEffect(() => {
    if (!id) return;
    let cancelled = false;
    setLoading(true);
    samplingTicketService
      .get(id)
      .then((t) => {
        if (!cancelled) applyTicket(t);
      })
      .catch((err) => {
        if (!cancelled) {
          setTicket(null);
          message.error(apiErrorMessage(err, "Không tải được phiếu lấy mẫu"));
        }
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });
    return () => {
      cancelled = true;
    };
  }, [id, applyTicket, message]);

  /** Thao tác lỗi (vd: người khác vừa duyệt/từ chối) → tải lại để hiện đúng trạng thái */
  const refreshSilently = useCallback(async () => {
    try {
      const t = await samplingTicketService.get(id);
      applyTicket(t);
      return t;
    } catch {
      return null;
    }
  }, [id, applyTicket]);

  const handleApprove = useCallback(async () => {
    try {
      applyTicket(await samplingTicketService.approve(id));
      message.success("Đã phê duyệt phiếu lấy mẫu");
    } catch (err) {
      message.error(apiErrorMessage(err, "Phê duyệt thất bại"));
      await refreshSilently();
    }
  }, [id, applyTicket, message, refreshSilently]);

  const handleOpenReject = useCallback(() => {
    rejectForm.resetFields();
    setRejectOpen(true);
  }, [rejectForm]);

  const handleConfirmReject = useCallback(async () => {
    let values: RejectFormValues;
    try {
      values = await rejectForm.validateFields();
    } catch {
      return;
    }
    try {
      applyTicket(await samplingTicketService.reject(id, values.reason!.trim()));
      setRejectOpen(false);
      message.success("Đã từ chối phiếu lấy mẫu");
    } catch (err) {
      message.error(apiErrorMessage(err, "Từ chối thất bại"));
      const t = await refreshSilently();
      if (t && t.status !== SamplingTicketStatus.PendingApproval) setRejectOpen(false);
    }
  }, [id, rejectForm, applyTicket, message, refreshSilently]);

  return (
    <SamplingTicketDetailView
      loading={loading}
      ticket={ticket}
      isMobile={isMobile}
      perms={perms}
      openKeys={openKeys}
      rejectOpen={rejectOpen}
      rejectForm={rejectForm}
      onOpenKeysChange={setOpenKeys}
      onBack={() => navigate(PATH_ROUTES.samplingTickets.index)}
      onEdit={() => navigate(PATH_ROUTES.samplingTickets.edit(id))}
      onSample={() => navigate(PATH_ROUTES.samplingTickets.sampling(id))}
      onApprove={handleApprove}
      onOpenReject={handleOpenReject}
      onCancelReject={() => setRejectOpen(false)}
      onConfirmReject={handleConfirmReject}
    />
  );
};

export default SamplingTicketDetailPage;
