import { useCallback, useEffect, useRef, useState } from "react";
import { message, Modal } from "antd";
import { reportVersionService } from "../../../services/reportVersionService";
import {
  ReportVersionDto,
  ReportVersionHistoryDto,
  ReportVersionListDto,
  ReportVersionPrintResultItem,
} from "../../../types/reportVersion";
import { ReportVersionFilter } from "./utils";

const getErrorMessage = (error: any, fallback: string): string =>
  error?.response?.data?.error?.message || fallback;

export interface ReportVersionHistoryState {
  version: ReportVersionDto;
  loading: boolean;
  data?: ReportVersionHistoryDto;
}

export interface ReportVersionReprintState {
  version: ReportVersionDto;
  selectedSampleIds: string[];
  /** null = đang chọn mẫu; có giá trị = đã In lại, hiện danh sách file */
  results: ReportVersionPrintResultItem[] | null;
  viewedFiles: Set<string>;
}

/**
 * Container logic cho tab "Quản lý phiên bản báo cáo" (state + API).
 * Trang chi tiết gọi hook rồi truyền toàn bộ xuống ReportVersionView.
 */
export const useReportVersions = (taskId: string | undefined, enabled: boolean) => {
  const [data, setData] = useState<ReportVersionListDto | null>(null);
  const [loading, setLoading] = useState(false);
  const [filter, setFilter] = useState<ReportVersionFilter>("all");
  const [history, setHistory] = useState<ReportVersionHistoryState | null>(null);
  const [reprint, setReprint] = useState<ReportVersionReprintState | null>(null);
  // Bỏ response cũ khi tải lại liên tiếp (vd vừa in xong vừa tiêu hủy)
  const requestSeq = useRef(0);
  const historySeq = useRef(0);

  const reload = useCallback(async () => {
    if (!taskId || !enabled) return;
    const seq = ++requestSeq.current;
    setLoading(true);
    try {
      const result = await reportVersionService.getListByTask(taskId);
      if (seq === requestSeq.current) setData(result);
    } catch (error) {
      if (seq === requestSeq.current) {
        message.error(getErrorMessage(error, "Không tải được danh sách phiên bản báo cáo"));
      }
    } finally {
      if (seq === requestSeq.current) setLoading(false);
    }
  }, [taskId, enabled]);

  useEffect(() => {
    void reload();
  }, [reload]);

  // ===== Lịch sử =====
  const openHistory = useCallback(async (version: ReportVersionDto) => {
    const seq = ++historySeq.current;
    setHistory({ version, loading: true });
    try {
      const result = await reportVersionService.getHistory(version.id);
      if (seq === historySeq.current) setHistory({ version: result.version, loading: false, data: result });
    } catch (error) {
      if (seq !== historySeq.current) return;
      message.error(getErrorMessage(error, "Không tải được lịch sử phiên bản"));
      setHistory(null);
    }
  }, []);

  const closeHistory = useCallback(() => {
    historySeq.current++;
    setHistory(null);
  }, []);

  // ===== Tiêu hủy =====
  const confirmDestroy = useCallback(
    (version: ReportVersionDto) => {
      Modal.confirm({
        title: `Xác nhận tiêu hủy phiên bản ${version.code}?`,
        content:
          "Xác nhận bản giấy của phiên bản này đã được tiêu hủy. Trạng thái sẽ chuyển sang \"Đã tiêu hủy\" và không hoàn tác được.",
        okText: "Tiêu hủy",
        okButtonProps: { danger: true },
        cancelText: "Hủy",
        onOk: async () => {
          try {
            await reportVersionService.destroy(version.id);
            message.success(`Đã tiêu hủy phiên bản ${version.code}`);
          } catch (error) {
            message.error(getErrorMessage(error, "Không tiêu hủy được phiên bản"));
          } finally {
            void reload();
          }
        },
      });
    },
    [reload],
  );

  // ===== In lại =====
  const openReprint = useCallback((version: ReportVersionDto) => {
    setReprint({
      version,
      selectedSampleIds: version.samples.map((s) => s.sampleId),
      results: null,
      viewedFiles: new Set(),
    });
  }, []);

  const changeReprintSamples = useCallback((sampleIds: string[]) => {
    setReprint((prev) => (prev ? { ...prev, selectedSampleIds: sampleIds } : prev));
  }, []);

  const closeReprint = useCallback(() => setReprint(null), []);

  const submitReprint = useCallback(
    async (version: ReportVersionDto, sampleIds: string[]): Promise<void> => {
      if (sampleIds.length === 0) {
        message.warning("Vui lòng chọn ít nhất một mẫu để In lại");
        return;
      }
      // Chọn hết = gửi rỗng → BE trả toàn bộ file của phiên bản
      const allSelected = sampleIds.length === version.samples.length;
      try {
        const result = await reportVersionService.reprint(version.id, allSelected ? [] : sampleIds);
        message.success(`Đã In lại ${result.results.length} file của phiên bản ${version.code}`);
        setReprint((prev) =>
          prev && prev.version.id === version.id ? { ...prev, results: result.results } : prev,
        );
      } catch (error) {
        message.error(getErrorMessage(error, "Không In lại được phiên bản"));
        setReprint(null);
      } finally {
        // Nhật ký "In lại" / phiên bản vừa bị thay thế ở nơi khác
        void reload();
      }
    },
    [reload],
  );

  const openReprintFile = useCallback((fileName: string) => {
    const docxFileName = fileName.replace(/\.pdf$/i, ".docx");
    window.open(`/document-editor?file=${encodeURIComponent(docxFileName)}`, "_blank");
    setReprint((prev) =>
      prev ? { ...prev, viewedFiles: new Set(prev.viewedFiles).add(fileName) } : prev,
    );
  }, []);

  return {
    data,
    loading,
    filter,
    setFilter,
    reload,
    history,
    openHistory,
    closeHistory,
    confirmDestroy,
    reprint,
    openReprint,
    changeReprintSamples,
    closeReprint,
    submitReprint,
    openReprintFile,
  };
};

export type UseReportVersionsResult = ReturnType<typeof useReportVersions>;
