import { useState, useEffect, useCallback } from "react";
import { message, Modal } from "antd";
import { useForm } from "react-hook-form";
import { yupResolver } from "@hookform/resolvers/yup";
import { organizationService } from "../../../services/organizationService";
import {
  OrganizationDto,
  CreateUpdateOrganizationDto,
} from "../../../types/organization";
import { getWardsByProvince, Ward } from "../../../utils/vietnamLocations";
import { getApiErrorMessage, getApiFieldError } from "../../../utils/errorHandler";
import { organizationSchema, OrganizationFormData } from "../schemas";

const MAX_LISTED_NAMES = 3;

/** Trùng SĐT chỉ cảnh báo (chi nhánh / chung người liên hệ vẫn hợp lệ) → hỏi user có lưu tiếp không. */
const confirmDuplicatePhone = (names: string[]) =>
  new Promise<boolean>((resolve) => {
    const listed = names.slice(0, MAX_LISTED_NAMES).join(", ");
    const more = names.length > MAX_LISTED_NAMES ? ` và ${names.length - MAX_LISTED_NAMES} CS/DN khác` : "";
    Modal.confirm({
      title: "Số điện thoại đã được dùng",
      content: `SĐT này đang được dùng cho: ${listed}${more}. Bạn vẫn muốn lưu?`,
      okText: "Vẫn lưu",
      cancelText: "Quay lại",
      onOk: () => resolve(true),
      onCancel: () => resolve(false),
    });
  });

/** Lỗi khi kiểm tra SĐT không được chặn việc lưu → coi như không trùng. */
const findDuplicatePhoneNames = async (payload: CreateUpdateOrganizationDto, excludeId?: string) => {
  try {
    return await organizationService.getDuplicatePhoneNames({
      phone: payload.phone,
      secondaryPhone: payload.secondaryPhone,
      excludeId,
    });
  } catch (error) {
    console.error("Error checking duplicate phone:", error);
    return [];
  }
};

export const useOrganizationList = () => {
  // Data state
  const [loading, setLoading] = useState(false);
  const [data, setData] = useState<OrganizationDto[]>([]);
  const [totalCount, setTotalCount] = useState(0);

  // Pagination state
  const [currentPage, setCurrentPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);

  // Search state
  const [searchText, setSearchText] = useState("");
  const [searchInput, setSearchInput] = useState("");

  // Modal state
  const [modalVisible, setModalVisible] = useState(false);
  const [modalMode, setModalMode] = useState<"create" | "edit">("create");
  const [editingRecord, setEditingRecord] = useState<OrganizationDto | null>(null);
  const [submitting, setSubmitting] = useState(false);

  // Location state
  const [wards, setWards] = useState<Ward[]>([]);

  // React Hook Form
  const form = useForm<OrganizationFormData>({
    resolver: yupResolver(organizationSchema),
    defaultValues: {
      isActive: true,
    },
  });

  // Load data
  const loadData = useCallback(async () => {
    setLoading(true);
    try {
      const result = await organizationService.getList({
        skipCount: (currentPage - 1) * pageSize,
        maxResultCount: pageSize,
        sorting: "sortOrder asc, name asc",
        search: searchText || undefined,
      });
      setData(result.items || []);
      setTotalCount(result.totalCount || 0);
    } catch (error) {
      console.error("Error loading organizations:", error);
      message.error("Không thể tải danh sách. Vui lòng thử lại.");
      setData([]);
      setTotalCount(0);
    } finally {
      setLoading(false);
    }
  }, [currentPage, pageSize, searchText]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  // Search handlers
  const handleSearch = useCallback(() => {
    setSearchText(searchInput);
    setCurrentPage(1);
  }, [searchInput]);

  const handleSearchInputChange = useCallback((value: string) => {
    setSearchInput(value);
  }, []);

  const handleClearSearch = useCallback(() => {
    setSearchInput("");
    setSearchText("");
    setCurrentPage(1);
  }, []);

  // Pagination handlers
  const handlePageChange = useCallback((page: number, size: number) => {
    setCurrentPage(page);
    setPageSize(size);
  }, []);

  // Modal handlers
  const handleCreate = useCallback(() => {
    setModalMode("create");
    setEditingRecord(null);
    setWards([]);
    form.reset({
      name: "",
      provinceCode: "",
      wardCode: "",
      address: "",
      taxCode: null,
      contactPerson: "",
      phone: "",
      secondaryPhone: null,
      isActive: true,
    });
    setModalVisible(true);
  }, [form]);

  const handleEdit = useCallback(
    async (record: OrganizationDto) => {
      setModalMode("edit");
      setEditingRecord(record);

      // Load wards based on provinceCode
      if (record.provinceCode) {
        const loadedWards = await getWardsByProvince(record.provinceCode);
        setWards(loadedWards);
      } else {
        setWards([]);
      }

      form.reset({
        name: record.name,
        provinceCode: record.provinceCode,
        wardCode: record.wardCode,
        address: record.address,
        taxCode: record.taxCode || null,
        contactPerson: record.contactPerson,
        phone: record.phone,
        secondaryPhone: record.secondaryPhone || null,
        isActive: record.isActive,
      });
      setModalVisible(true);
    },
    [form]
  );

  const handleModalClose = useCallback(() => {
    setModalVisible(false);
    setEditingRecord(null);
    form.reset();
  }, [form]);

  const handleProvinceChange = useCallback(
    async (value: string) => {
      if (value) {
        const loadedWards = await getWardsByProvince(value);
        setWards(loadedWards);
      } else {
        setWards([]);
      }
      // Clear wardCode when province changes
      form.setValue("wardCode", "");
    },
    [form]
  );

  // CRUD handlers
  const handleSave = useCallback(
    async (formData: OrganizationFormData) => {
      setSubmitting(true);
      try {
        const payload: CreateUpdateOrganizationDto = {
          name: formData.name,
          provinceCode: formData.provinceCode,
          wardCode: formData.wardCode,
          address: formData.address,
          taxCode: formData.taxCode || undefined,
          contactPerson: formData.contactPerson,
          phone: formData.phone,
          secondaryPhone: formData.secondaryPhone || undefined,
          isActive: formData.isActive,
        };

        // Kiểm tra trùng SĐT chỉ khi phone/secondaryPhone thực sự thay đổi (edit) hoặc lần đầu tạo
        const phoneChanged =
          modalMode === "create" ||
          formData.phone !== editingRecord?.phone ||
          (formData.secondaryPhone || null) !== (editingRecord?.secondaryPhone || null);

        if (phoneChanged) {
          const duplicateNames = await findDuplicatePhoneNames(payload, editingRecord?.id);
          if (duplicateNames.length > 0) {
            const confirmed = await confirmDuplicatePhone(duplicateNames);
            if (!confirmed) {
              setSubmitting(false);
              return;
            }
          }
        }

        if (modalMode === "create") {
          await organizationService.create(payload);
          message.success("Tạo mới thành công!");
        } else if (editingRecord) {
          await organizationService.update(editingRecord.id, payload);
          message.success("Cập nhật thành công!");
        }

        setModalVisible(false);
        form.reset();
        loadData();
      } catch (error) {
        console.error("Error saving:", error);
        const nameError = getApiFieldError(error, "name");
        if (nameError) {
          form.setError("name", { message: nameError });
        } else {
          message.error(getApiErrorMessage(error, "Không thể lưu. Vui lòng thử lại."));
        }
      } finally {
        setSubmitting(false);
      }
    },
    [modalMode, editingRecord, form, loadData]
  );

  const handleDelete = useCallback(
    async (id: string) => {
      try {
        await organizationService.delete(id);
        message.success("Xóa thành công!");
        loadData();
      } catch (error) {
        console.error("Error deleting:", error);
        message.error("Không thể xóa. Vui lòng thử lại.");
      }
    },
    [loadData]
  );

  return {
    // Data
    data,
    loading,
    totalCount,

    // Pagination
    currentPage,
    pageSize,
    handlePageChange,

    // Search
    searchInput,
    handleSearchInputChange,
    handleSearch,
    handleClearSearch,

    // Modal
    modalVisible,
    modalMode,
    editingRecord,
    submitting,
    form,
    handleCreate,
    handleEdit,
    handleModalClose,

    // Location
    wards,
    handleProvinceChange,

    // Actions
    handleSave,
    handleDelete,
    loadData,
  };
};
