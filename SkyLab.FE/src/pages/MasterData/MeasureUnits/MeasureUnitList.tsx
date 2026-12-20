import { useMemo, useEffect, useRef, forwardRef, useImperativeHandle } from "react";
import { useForm } from "react-hook-form";
import { yupResolver } from "@hookform/resolvers/yup";
import { useMeasureUnitData, useMeasureUnitActions } from "./hooks";
import { MeasureUnitTable, MeasureUnitModal } from "./components";
import { getMeasureUnitColumns } from "./constants";
import { MeasureUnitTabProps, MeasureUnitActions } from "./types";
import { measureUnitSchema, MeasureUnitFormData } from "./schemas";

/** Danh mục Đơn vị tính (ĐVT) — theo chi nhánh đang làm việc */
const MeasureUnitList = forwardRef<MeasureUnitActions, MeasureUnitTabProps>(({ onDataChange, refreshKey }, ref) => {
  const { loading, searchText, filteredUnits, setSearchText, fetchData } = useMeasureUnitData();

  // Tải lại khi chuyển sang tab (refreshKey tăng)
  const isFirstMount = useRef(true);
  useEffect(() => {
    if (isFirstMount.current) {
      isFirstMount.current = false;
      return;
    }
    if (refreshKey !== undefined) {
      fetchData();
    }
  }, [refreshKey, fetchData]);

  const {
    modalOpen,
    editingUnit,
    modalLoading,
    handleCreate,
    handleEdit,
    handleDelete,
    handleToggleActive,
    handleModalOk,
    handleModalCancel,
  } = useMeasureUnitActions({ fetchData, onDataChange });

  const form = useForm<MeasureUnitFormData>({
    resolver: yupResolver(measureUnitSchema) as any,
    defaultValues: { name: "", isActive: true },
  });

  const columns = useMemo(
    () => getMeasureUnitColumns((record) => handleEdit(record, form), handleDelete, handleToggleActive),
    [handleEdit, handleDelete, handleToggleActive, form]
  );

  useImperativeHandle(ref, () => ({
    handleCreate: () => handleCreate(form),
  }));

  return (
    <>
      <MeasureUnitTable
        loading={loading}
        data={filteredUnits}
        columns={columns}
        searchText={searchText}
        onSearchChange={setSearchText}
      />

      <MeasureUnitModal
        open={modalOpen}
        loading={modalLoading}
        editingUnit={editingUnit}
        form={form}
        onOk={(data) => handleModalOk(data, form)}
        onCancel={() => handleModalCancel(form)}
      />
    </>
  );
});

MeasureUnitList.displayName = "MeasureUnitList";

export default MeasureUnitList;
