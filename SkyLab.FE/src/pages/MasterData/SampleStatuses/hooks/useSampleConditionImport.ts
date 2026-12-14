import { useCallback, useState } from "react";
import { message } from "antd";
import type { UploadFile } from "antd/es/upload/interface";
import { api } from "../../../../services/api";
import { getApiErrorMessage } from "../../../../utils/errorHandler";
import type { SampleConditionImportPreviewDto } from "../types";

const IMPORT_URL = "/api/v1/import/sample-conditions";

interface UseSampleConditionImportProps {
  fetchData: () => Promise<void>;
  onDataChange?: () => void;
}

const getSelectedFile = (fileList: UploadFile[]) =>
  fileList[0]?.originFileObj as Blob | undefined;

/** Import Excel Tình trạng mẫu: tải template → chọn file → xem trước → xác nhận (chỉ thêm mới). */
export const useSampleConditionImport = ({
  fetchData,
  onDataChange,
}: UseSampleConditionImportProps) => {
  const [importModalOpen, setImportModalOpen] = useState(false);
  const [previewData, setPreviewData] = useState<SampleConditionImportPreviewDto | null>(null);
  const [fileList, setFileList] = useState<UploadFile[]>([]);

  const resetImport = useCallback(() => {
    setPreviewData(null);
    setFileList([]);
  }, []);

  const handleDownloadTemplate = useCallback(async () => {
    try {
      const response = await api.download(`${IMPORT_URL}/template`);
      const url = window.URL.createObjectURL(response.data);
      const a = document.createElement("a");
      a.href = url;
      a.download = "Template_tinh_trang_mau.xlsx";
      document.body.appendChild(a);
      a.click();
      document.body.removeChild(a);
      window.URL.revokeObjectURL(url);
    } catch (error: unknown) {
      message.error(getApiErrorMessage(error, "Không thể tải template"));
    }
  }, []);

  // Handler trả Promise luôn resolve (có try/catch) để nút tự quản loading
  const handlePreviewImport = useCallback(async () => {
    const file = getSelectedFile(fileList);
    if (!file) return;

    const formData = new FormData();
    formData.append("file", file);
    try {
      const response = await api.upload<SampleConditionImportPreviewDto>(`${IMPORT_URL}/preview`, formData);
      setPreviewData(response.data);
    } catch (error: unknown) {
      message.error(getApiErrorMessage(error, "Lỗi khi đọc file"));
    }
  }, [fileList]);

  const handleConfirmImport = useCallback(async () => {
    const file = getSelectedFile(fileList);
    if (!file) return;

    const formData = new FormData();
    formData.append("file", file);
    try {
      const response = await api.upload<{ success: boolean; message?: string }>(IMPORT_URL, formData);
      const result = response.data;
      if (!result.success) {
        message.error(result.message || "Lỗi khi import");
        return;
      }
      message.success(result.message);
      setImportModalOpen(false);
      resetImport();
      await fetchData();
      onDataChange?.();
    } catch (error: unknown) {
      message.error(getApiErrorMessage(error, "Lỗi khi import"));
    }
  }, [fileList, fetchData, onDataChange, resetImport]);

  const handleImport = useCallback(() => setImportModalOpen(true), []);

  const handleImportCancel = useCallback(() => {
    setImportModalOpen(false);
    resetImport();
  }, [resetImport]);

  return {
    importModalOpen,
    previewData,
    fileList,
    setFileList,
    handleDownloadTemplate,
    handleImport,
    handlePreviewImport,
    handleConfirmImport,
    handleImportCancel,
    handleImportReset: resetImport,
  };
};
