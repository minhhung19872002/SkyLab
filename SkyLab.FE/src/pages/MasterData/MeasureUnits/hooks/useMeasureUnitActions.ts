import { useState, useCallback } from "react";
import { message, Modal } from "antd";
import { UseFormReturn } from "react-hook-form";
import { measureUnitService, MeasureUnitDto } from "../../../../services/masterDataService";
import { MeasureUnitFormData } from "../schemas";
import { getApiErrorMessage } from "../../../../utils/errorHandler";
import { invalidateMeasureUnitOptions } from "../../../../components/common/MeasureUnitSelect/measureUnitOptions";
import { catalogUnitHtml, formatUnit } from "../../../../components/common/MeasureUnitSelect/measureUnitText";

interface UseMeasureUnitActionsProps {
  fetchData: () => Promise<void>;
  onDataChange?: () => void;
}

export const useMeasureUnitActions = ({ fetchData, onDataChange }: UseMeasureUnitActionsProps) => {
  const [modalOpen, setModalOpen] = useState(false);
  const [editingUnit, setEditingUnit] = useState<MeasureUnitDto | null>(null);
  const [modalLoading, setModalLoading] = useState(false);

  // Danh mục vừa đổi → các ô chọn ĐVT nạp lại ở lần mở sau
  const reload = useCallback(async () => {
    invalidateMeasureUnitOptions();
    await fetchData();
    onDataChange?.();
  }, [fetchData, onDataChange]);

  const handleCreate = useCallback((form: UseFormReturn<MeasureUnitFormData>) => {
    setEditingUnit(null);
    form.reset({ name: "", isActive: true });
    setModalOpen(true);
  }, []);

  const handleEdit = useCallback((unit: MeasureUnitDto, form: UseFormReturn<MeasureUnitFormData>) => {
    setEditingUnit(unit);
    form.reset({ name: catalogUnitHtml(unit), isActive: unit.isActive });
    setModalOpen(true);
  }, []);

  const handleDelete = useCallback(async (id: string) => {
    try {
      await measureUnitService.delete(id);
      message.success("Đã xóa đơn vị tính");
      await reload();
    } catch (error: any) {
      message.error(getApiErrorMessage(error, "Không thể xóa đơn vị tính. Vui lòng thử lại."));
    }
  }, [reload]);

  const handleToggleActive = useCallback((unit: MeasureUnitDto) => {
    const statusText = unit.isActive ? "ngừng hoạt động" : "kích hoạt";
    Modal.confirm({
      title: `Xác nhận ${statusText} đơn vị tính`,
      content: unit.isActive
        ? `Ngừng hoạt động "${unit.name}"? ĐVT này sẽ không còn hiện trong các ô chọn ĐVT (dữ liệu đã lưu vẫn giữ nguyên).`
        : `Kích hoạt lại "${unit.name}"?`,
      okText: "Xác nhận",
      cancelText: "Hủy",
      onOk: async () => {
        try {
          await measureUnitService.toggleActive(unit.id);
          message.success(`Đã ${statusText} đơn vị tính`);
          await reload();
        } catch (error: any) {
          message.error(getApiErrorMessage(error, `Không thể ${statusText} đơn vị tính. Vui lòng thử lại.`));
        }
      },
    });
  }, [reload]);

  const handleModalOk = useCallback(async (
    data: MeasureUnitFormData,
    form: UseFormReturn<MeasureUnitFormData>
  ) => {
    // Gửi HTML chuẩn (chỉ <sup> / <sub>); BE lấy chữ thường từ đây để kiểm trùng / tìm kiếm
    const payload = { formattedName: formatUnit(data.name), isActive: data.isActive ?? true };
    setModalLoading(true);
    try {
      if (editingUnit) {
        await measureUnitService.update(editingUnit.id, payload);
        message.success("Đã cập nhật đơn vị tính");
      } else {
        await measureUnitService.create(payload);
        message.success("Đã tạo đơn vị tính mới");
      }
      setModalOpen(false);
      form.reset();
      await reload();
    } catch (error: any) {
      message.error(getApiErrorMessage(error, "Không thể lưu đơn vị tính. Vui lòng thử lại."));
    } finally {
      setModalLoading(false);
    }
  }, [editingUnit, reload]);

  const handleModalCancel = useCallback((form: UseFormReturn<MeasureUnitFormData>) => {
    setModalOpen(false);
    form.reset();
  }, []);

  return {
    modalOpen,
    editingUnit,
    modalLoading,
    handleCreate,
    handleEdit,
    handleDelete,
    handleToggleActive,
    handleModalOk,
    handleModalCancel,
  };
};
