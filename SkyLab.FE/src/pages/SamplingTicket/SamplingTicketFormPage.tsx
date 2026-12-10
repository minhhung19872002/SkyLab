import React, { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { App, Form } from "antd";
import dayjs from "dayjs";
import { useNavigate, useParams } from "react-router-dom";
import { PATH_ROUTES } from "../../constants/routes";
import { usePageTitleOverride } from "../../hooks/usePageTitle";
import { samplingTicketService } from "../../services/samplingTicketService";
import {
  SamplingTestRequestLookupDto,
  SamplingTestRequestPreviewDto,
  SamplingTicketDto,
  SamplingTicketStatus,
} from "../../types/samplingTicket";
import SamplingTicketFormView from "./SamplingTicketForm/SamplingTicketFormView";
import { TicketFormValues } from "./SamplingTicketForm/TicketInfoForm";
import { apiErrorMessage, getSamplingPermissions, toApiDate } from "./shared/utils";

const EDITABLE = [SamplingTicketStatus.PendingApproval, SamplingTicketStatus.Rejected];

const SamplingTicketFormPage: React.FC = () => {
  const { id } = useParams<{ id: string }>();
  const isEdit = !!id;
  const navigate = useNavigate();
  const { message } = App.useApp();
  const [form] = Form.useForm<TicketFormValues>();
  const perms = useMemo(getSamplingPermissions, []);
  const allowed = isEdit ? perms.canEdit : perms.canCreate;

  const [ticket, setTicket] = useState<SamplingTicketDto | null>(null);
  const [loading, setLoading] = useState(isEdit);
  const [options, setOptions] = useState<SamplingTestRequestLookupDto[]>([]);
  const [optionsLoading, setOptionsLoading] = useState(false);
  const [preview, setPreview] = useState<SamplingTestRequestPreviewDto | null>(null);
  const [previewLoading, setPreviewLoading] = useState(false);
  const searchTimer = useRef<ReturnType<typeof setTimeout>>();
  const lookupSeq = useRef(0);
  const previewSeq = useRef(0);

  usePageTitleOverride(isEdit && ticket ? `Sửa phiếu lấy mẫu ${ticket.ticketNumber}` : null);

  const loadOptions = useCallback(
    async (search?: string, includeTestRequestId?: string) => {
      const seq = ++lookupSeq.current;
      setOptionsLoading(true);
      try {
        const items = await samplingTicketService.lookupTestRequests({
          search: search || undefined,
          includeTestRequestId,
          maxResultCount: 30,
        });
        if (seq === lookupSeq.current) setOptions(items);
      } catch (err) {
        if (seq === lookupSeq.current) message.error(apiErrorMessage(err, "Không tải được danh sách phiếu thử nghiệm"));
      } finally {
        if (seq === lookupSeq.current) setOptionsLoading(false);
      }
    },
    [message]
  );

  const loadPreview = useCallback(
    async (testRequestId?: string) => {
      const seq = ++previewSeq.current;
      if (!testRequestId) {
        setPreview(null);
        setPreviewLoading(false);
        return;
      }
      setPreviewLoading(true);
      try {
        const p = await samplingTicketService.previewTestRequest(testRequestId);
        if (seq === previewSeq.current) setPreview(p);
      } catch (err) {
        if (seq === previewSeq.current) {
          setPreview(null);
          message.error(apiErrorMessage(err, "Không tải được thông tin phiếu thử nghiệm"));
        }
      } finally {
        if (seq === previewSeq.current) setPreviewLoading(false);
      }
    },
    [message]
  );

  // Khởi tạo: tạo mới → tải danh sách PTN; sửa → tải phiếu + PTN hiện tại
  useEffect(() => {
    if (!allowed) {
      message.warning(isEdit ? "Bạn không có quyền sửa phiếu lấy mẫu" : "Bạn không có quyền tạo phiếu lấy mẫu");
      navigate(id ? PATH_ROUTES.samplingTickets.detail(id) : PATH_ROUTES.samplingTickets.index, { replace: true });
      return;
    }
    if (!id) {
      loadOptions();
      return;
    }
    let cancelled = false;
    setLoading(true);
    samplingTicketService
      .get(id)
      .then((t) => {
        if (cancelled) return;
        if (!EDITABLE.includes(t.status)) {
          message.info("Phiếu đã được duyệt, không thể sửa");
          navigate(PATH_ROUTES.samplingTickets.detail(id), { replace: true });
          return;
        }
        setTicket(t);
        // có ngay option của PTN hiện tại để Select không hiện id thô trong lúc chờ lookup
        setOptions([
          {
            id: t.testRequestId,
            testRequestCode: t.testRequestCode,
            requestNumber: t.requestNumber,
            customerName: t.customerName,
            sampleCount: t.items.length,
          },
        ]);
        form.setFieldsValue({
          testRequestId: t.testRequestId,
          ticketNumber: t.ticketNumber,
          appointmentDate: dayjs(t.appointmentDate),
        });
        loadOptions(undefined, t.testRequestId);
        loadPreview(t.testRequestId);
      })
      .catch((err) => {
        if (!cancelled) message.error(apiErrorMessage(err, "Không tải được phiếu lấy mẫu"));
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });
    return () => {
      cancelled = true;
    };
  }, [id, allowed, isEdit, form, loadOptions, loadPreview, message, navigate]);

  useEffect(() => () => clearTimeout(searchTimer.current), []);

  const handleSearchTestRequest = useCallback(
    (text: string) => {
      clearTimeout(searchTimer.current);
      searchTimer.current = setTimeout(() => loadOptions(text.trim(), ticket?.testRequestId), 300);
    },
    [loadOptions, ticket?.testRequestId]
  );

  const handleCancel = useCallback(() => {
    if (id) navigate(PATH_ROUTES.samplingTickets.detail(id));
    else navigate(PATH_ROUTES.samplingTickets.index);
  }, [id, navigate]);

  const handleSubmit = useCallback(async () => {
    let values: TicketFormValues;
    try {
      values = await form.validateFields();
    } catch {
      return; // lỗi hiển thị ngay dưới từng trường
    }
    const payload = {
      testRequestId: values.testRequestId!,
      ticketNumber: values.ticketNumber!.trim(),
      appointmentDate: toApiDate(values.appointmentDate!),
    };
    try {
      const saved = id
        ? await samplingTicketService.update(id, payload)
        : await samplingTicketService.create(payload);
      message.success(id ? "Đã lưu và gửi duyệt lại phiếu lấy mẫu" : "Đã tạo phiếu lấy mẫu và gửi duyệt");
      navigate(PATH_ROUTES.samplingTickets.detail(saved.id), { replace: true });
    } catch (err) {
      message.error(apiErrorMessage(err, "Lưu phiếu lấy mẫu thất bại"));
    }
  }, [form, id, message, navigate]);

  return (
    <SamplingTicketFormView
      isEdit={isEdit}
      loading={loading}
      ticket={ticket}
      form={form}
      options={options}
      optionsLoading={optionsLoading}
      preview={preview}
      previewLoading={previewLoading}
      onSearchTestRequest={handleSearchTestRequest}
      onTestRequestChange={loadPreview}
      onCancel={handleCancel}
      onSubmit={handleSubmit}
    />
  );
};

export default SamplingTicketFormPage;
