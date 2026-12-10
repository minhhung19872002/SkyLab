import { useState } from "react";
import { message } from "antd";
import type { UseFormReturn } from "react-hook-form";
import {
  specimenTypeService,
  CreateUpdateSpecimenTypeDto,
} from "../../../../services/masterDataService";
import { GroupedSpecimenTypeData } from "../types";
import { SpecimenTypeFormData } from "../schemas/specimenTypeSchema";
import { getApiErrorMessage, getApiFieldError } from "../../../../utils/errorHandler";

interface UseSpecimenTypesActionsParams {
  fetchData: () => Promise<void>;
  onDataChange?: () => void;
}

export const useSpecimenTypesActions = ({
  fetchData,
  onDataChange,
}: UseSpecimenTypesActionsParams) => {
  // SpecimenType modal states
  const [modalOpen, setModalOpen] = useState(false);
  const [editingItem, setEditingItem] = useState<GroupedSpecimenTypeData | null>(null);
  const [modalLoading, setModalLoading] = useState(false);

  // ============= SpecimenType Actions =============
  const handleCreate = (form: UseFormReturn<SpecimenTypeFormData>) => {
    setEditingItem(null);
    form.reset({ code: "", name: "", description: "", isActive: true, sampleTypeCategoryId: "" });
    setModalOpen(true);
  };

  const handleEdit = (
    record: GroupedSpecimenTypeData,
    form: UseFormReturn<SpecimenTypeFormData>
  ) => {
    setEditingItem(record);
    form.reset({
      code: record.code,
      name: record.name,
      description: record.description || "",
      isActive: record.isActive,
      sampleTypeCategoryId: record.sampleTypeCategoryId || "",
    });
    setModalOpen(true);
  };

  const handleDelete = async (id: string) => {
    try {
      await specimenTypeService.delete(id);
      message.success("Xóa nền mẫu thành công!");
      fetchData();
      onDataChange?.();
    } catch (error: unknown) {
      console.error("Failed to delete:", error);
      message.error(getApiErrorMessage(error, "Không thể xóa nền mẫu"));
    }
  };

  const handleModalOk = async (
    data: SpecimenTypeFormData,
    form: UseFormReturn<SpecimenTypeFormData>
  ) => {
    try {
      setModalLoading(true);

      const submitData: CreateUpdateSpecimenTypeDto = {
        code: data.code,
        name: data.name,
        description: data.description,
        isActive: data.isActive,
        sampleTypeCategoryId: data.sampleTypeCategoryId || undefined,
      };

      if (editingItem) {
        await specimenTypeService.update(editingItem.id, submitData);
        message.success("Cập nhật nền mẫu thành công!");
      } else {
        await specimenTypeService.create(submitData);
        message.success("Thêm nền mẫu thành công!");
      }

      setModalOpen(false);
      form.reset();
      fetchData();
      onDataChange?.();
    } catch (error: unknown) {
      console.error("Failed to save:", error);
      const nameError = getApiFieldError(error, "name");
      if (nameError) {
        form.setError("name", { type: "server", message: nameError }, { shouldFocus: true });
      }
      message.error(nameError ?? getApiErrorMessage(error, "Không thể lưu nền mẫu"));
    } finally {
      setModalLoading(false);
    }
  };

  const handleModalCancel = (form: UseFormReturn<SpecimenTypeFormData>) => {
    setModalOpen(false);
    form.reset();
  };

  return {
    // SpecimenType modal
    modalOpen,
    editingItem,
    modalLoading,
    setModalOpen,
    handleCreate,
    handleEdit,
    handleDelete,
    handleModalOk,
    handleModalCancel,
  };
};
