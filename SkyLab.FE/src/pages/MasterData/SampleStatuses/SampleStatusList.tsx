import { useMemo, useEffect, useRef, forwardRef, useImperativeHandle } from "react";
import { useForm } from "react-hook-form";
import { yupResolver } from "@hookform/resolvers/yup";
import { useSampleConditionData, useSampleConditionActions, useSampleConditionImport } from "./hooks";
import { StatusTable, StatusModal, ImportSampleConditionModal } from "./components";
import { getConditionColumns } from "./constants";
import { SampleConditionTabProps, SampleConditionActions } from "./types";
import { sampleConditionSchema, SampleConditionFormData } from "./schemas";

const SampleConditionList = forwardRef<SampleConditionActions, SampleConditionTabProps>(({
  onDataChange,
  refreshKey,
}, ref) => {
  const {
    loading,
    searchText,
    filteredConditions,
    setSearchText,
    fetchData,
  } = useSampleConditionData();

  // Refresh data when refreshKey changes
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
    modalOpen,
    editingCondition,
    modalLoading,
    handleCreate,
    handleEdit,
    handleDelete,
    handleToggleActive,
    handleModalOk,
    handleModalCancel,
  } = useSampleConditionActions({
    fetchData,
    onDataChange,
  });

  const {
    importModalOpen,
    previewData,
    fileList,
    setFileList,
    handleDownloadTemplate,
    handleImport,
    handlePreviewImport,
    handleConfirmImport,
    handleImportCancel,
    handleImportReset,
  } = useSampleConditionImport({ fetchData, onDataChange });

  const form = useForm<SampleConditionFormData>({
    resolver: yupResolver(sampleConditionSchema) as any,
    defaultValues: { name: "", description: "", isActive: true },
  });

  // Memoized columns
  const conditionColumns = useMemo(
    () =>
      getConditionColumns(
        (record) => handleEdit(record, form),
        handleDelete,
        handleToggleActive
      ),
    [handleEdit, handleDelete, handleToggleActive, form]
  );

  // Expose actions to parent
  useImperativeHandle(ref, () => ({
    handleCreate: () => handleCreate(form),
    handleDownloadTemplate,
    handleImport,
  }));

  return (
    <>

      {/* Condition Table */}
      <StatusTable
        loading={loading}
        data={filteredConditions}
        columns={conditionColumns}
        searchText={searchText}
        onSearchChange={setSearchText}
      />

      {/* Condition Modal */}
      <StatusModal
        open={modalOpen}
        loading={modalLoading}
        editingCondition={editingCondition}
        form={form}
        onOk={(data) => handleModalOk(data, form)}
        onCancel={() => handleModalCancel(form)}
      />

      {/* Import Excel */}
      <ImportSampleConditionModal
        open={importModalOpen}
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

SampleConditionList.displayName = "SampleConditionList";

export default SampleConditionList;
