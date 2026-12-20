import React, { useCallback, useEffect, useMemo, useState } from "react";
import { App } from "antd";
import { useNavigate, useParams } from "react-router-dom";
import { PATH_ROUTES } from "../../constants/routes";
import { usePageTitleOverride } from "../../hooks/usePageTitle";
import { MOBILE_QUERY, useMediaQuery } from "../../hooks/useNavLayout";
import { samplingTicketService } from "../../services/samplingTicketService";
import { SamplingTicketDto } from "../../types/samplingTicket";
import SamplingTicketDetailView from "./SamplingTicketDetail/SamplingTicketDetailView";
import { apiErrorMessage, getSamplingPermissions } from "./shared/utils";

const SamplingTicketDetailPage: React.FC = () => {
  const { id = "" } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { message } = App.useApp();
  const isMobile = useMediaQuery(MOBILE_QUERY);

  const [ticket, setTicket] = useState<SamplingTicketDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [openKeys, setOpenKeys] = useState<string[]>([]);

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

  return (
    <SamplingTicketDetailView
      loading={loading}
      ticket={ticket}
      isMobile={isMobile}
      perms={perms}
      openKeys={openKeys}
      onOpenKeysChange={setOpenKeys}
      onBack={() => navigate(PATH_ROUTES.samplingTickets.index)}
      onEdit={() => navigate(PATH_ROUTES.samplingTickets.edit(id))}
      onSample={() => navigate(PATH_ROUTES.samplingTickets.sampling(id))}
    />
  );
};

export default SamplingTicketDetailPage;
