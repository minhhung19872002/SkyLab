import { useCallback, useState } from "react";
import { message } from "antd";
import type { UploadFile } from "antd/es/upload/interface";
import { api } from "../../../../services/api";
import { getApiErrorMessage } from "../../../../utils/errorHandler";
import { invalidateMeasureUnitOptions } from "../../../../components/common/MeasureUnitSelect/measureUnitOptions";
import type { MeasureUnitImportPreviewDto } from "../types";

const IMPORT_URL = "/api/v1/import/measure-units";

interface UseMeasureUnitImportProps {
  fetchData: () => Promise<void>;
  onDataChange?: () => void;
}

const getSelectedFile = (fileList: UploadFile[]) =>
  fileList[0]?.originFileObj as Blob | undefined;

/** Import Excel Đơn vị tính: tải template → chọn file → xem trước → xác nhận (chỉ thêm mới, mã tự sinh). */
export const useMeasureUnitImport = ({ fetchData, onDataChange }: UseMeasureUnitImportProps) => {
  const [importModalOpen, setImportModalOpen] = useState(false);
  const [previewData, setPreviewData] = useState<MeasureUnitImportPreviewDto | null>(null);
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
      a.download = "Template_don_vi_tinh.xlsx";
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
      const response = await api.upload<MeasureUnitImportPreviewDto>(`${IMPORT_URL}/preview`, formData);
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
      // Danh mục vừa thêm ĐVT → các ô chọn ĐVT nạp lại ở lần mở sau
      invalidateMeasureUnitOptions();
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
