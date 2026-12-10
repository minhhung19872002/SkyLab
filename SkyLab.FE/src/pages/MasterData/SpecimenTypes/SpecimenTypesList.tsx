import { useMemo, useEffect, useRef, useState, forwardRef, useImperativeHandle } from "react";
import { message } from "antd";
import { useForm } from "react-hook-form";
import { yupResolver } from "@hookform/resolvers/yup";
import type { UploadFile } from "antd/es/upload/interface";
import { useSpecimenTypesData, useSpecimenTypesActions } from "./hooks";
import { SpecimenTypesTable, SpecimenTypeModal, ImportSpecimenTypeModal } from "./components";
import { getSpecimenTypeColumns } from "./constants";
import { SpecimenTypesTabProps, SpecimenTypesActions, SpecimenTypeImportPreviewDto } from "./types";
import {
  specimenTypeSchema,
  SpecimenTypeFormData,
} from "./schemas/specimenTypeSchema";
import { api } from "../../../services/api";
import { getApiErrorMessage } from "../../../utils/errorHandler";

const SpecimenTypesList = forwardRef<SpecimenTypesActions, SpecimenTypesTabProps>(({ onDataChange, refreshKey }, ref) => {
  const {
    loading,
    searchText,
    groupedData,
    categoryOptions,
    setSearchText,
    fetchData,
  } = useSpecimenTypesData();

  // Refresh data when refreshKey changes (when switching to this tab)
  const isFirstMount = useRef(true);
  useEffect(() => {
    if (isFirstMount.current) {
      isFirstMount.current = false;
      return;
    }
    if (refreshKey !== undefined) {
      fetchData();
    }
  }, [refreshKey]);

  const {
    // SpecimenType modal
    modalOpen,
    editingItem,
    modalLoading,
    handleCreate,
    handleEdit,
    handleDelete,
    handleModalOk,
    handleModalCancel,
  } = useSpecimenTypesActions({
    fetchData,
    onDataChange,
  });

  const specimenTypeForm = useForm<SpecimenTypeFormData>({
    resolver: yupResolver(specimenTypeSchema) as any,
    defaultValues: { code: "", name: "", description: "", isActive: true, sampleTypeCategoryId: "" },
  });

  // Import state
  const [importModalOpen, setImportModalOpen] = useState(false);
  const [importLoading, setImportLoading] = useState(false);
  const [previewData, setPreviewData] =
    useState<SpecimenTypeImportPreviewDto | null>(null);
  const [fileList, setFileList] = useState<UploadFile[]>([]);

  // Import handlers
  const handleDownloadTemplate = async () => {
    try {
      const response = await api.download("/api/v1/import/specimen-types/template");
      const url = window.URL.createObjectURL(response.data);
      const a = document.createElement("a");
      a.href = url;
      a.download = "Template_nen_mau.xlsx";
      document.body.appendChild(a);
      a.click();
      document.body.removeChild(a);
      window.URL.revokeObjectURL(url);
    } catch (error: unknown) {
      message.error(getApiErrorMessage(error, "Không thể tải template"));
    }
  };

  const handlePreviewImport = async () => {
    if (!fileList.length || !fileList[0].originFileObj) return;

    setImportLoading(true);
    const formData = new FormData();
    formData.append("file", fileList[0].originFileObj as Blob);

    try {
      const response = await api.upload<SpecimenTypeImportPreviewDto>(
        "/api/v1/import/specimen-types/preview",
        formData,
      );
      setPreviewData(response.data);
    } catch (error: unknown) {
      message.error(getApiErrorMessage(error, "Lỗi khi đọc file"));
    } finally {
      setImportLoading(false);
    }
  };

  const handleConfirmImport = async () => {
    if (!fileList.length || !fileList[0].originFileObj) return;

    setImportLoading(true);
    const formData = new FormData();
    formData.append("file", fileList[0].originFileObj as Blob);

    try {
      const response = await api.upload<{
        success: boolean;
        message?: string;
      }>("/api/v1/import/specimen-types", formData);

      const result = response.data;

      if (result.success) {
        message.success(result.message);
        setImportModalOpen(false);
        setPreviewData(null);
        setFileList([]);
        fetchData();
        onDataChange?.();
      } else {
        message.error(result.message || "Lỗi khi import");
      }
    } catch (error: unknown) {
      message.error(getApiErrorMessage(error, "Lỗi khi import"));
    } finally {
      setImportLoading(false);
    }
  };

  const handleImportCancel = () => {
    setImportModalOpen(false);
    setPreviewData(null);
    setFileList([]);
  };

  const handleImportReset = () => {
    setPreviewData(null);
    setFileList([]);
  };

  // Memoized columns for specimen types (with category column)
  const specimenTypeColumns = useMemo(
    () =>
      getSpecimenTypeColumns(
        (record) => handleEdit(record, specimenTypeForm),
        handleDelete
      ),
    [handleEdit, handleDelete, specimenTypeForm]
  );

  // Expose actions to parent
  useImperativeHandle(ref, () => ({
    handleCreate: () => handleCreate(specimenTypeForm),
    handleDownloadTemplate,
    handleImport: () => setImportModalOpen(true),
  }));

  return (
    <>

      {/* Danh sách phẳng nền mẫu */}
      <SpecimenTypesTable
        loading={loading}
        groupedData={groupedData}
        specimenTypeColumns={specimenTypeColumns}
        searchText={searchText}
        onSearchChange={setSearchText}
      />

      {/* Create/Edit SpecimenType Modal */}
      <SpecimenTypeModal
        open={modalOpen}
        loading={modalLoading}
        editingItem={editingItem}
        form={specimenTypeForm}
        categoryOptions={categoryOptions}
        onOk={(data) => handleModalOk(data, specimenTypeForm)}
        onCancel={() => handleModalCancel(specimenTypeForm)}
      />

      {/* Import Modal */}
      <ImportSpecimenTypeModal
        open={importModalOpen}
        loading={importLoading}
        fileList={fileList}
        previewData={previewData}
        onFileListChange={setFileList}
        onPreview={handlePreviewImport}
        onConfirm={handleConfirmImport}
        onCancel={handleImportCancel}
        onReset={handleImportReset}
      />
    </>
  );
});

SpecimenTypesList.displayName = "SpecimenTypesList";

export default SpecimenTypesList;
