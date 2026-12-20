// @ts-nocheck
import React, { useMemo, useState, useRef, useEffect, useCallback } from "react";
import { useSearchParams } from "react-router-dom";
import { Card, Button, Space, Alert, Tabs, Form, Empty } from "antd";
import {
  PlusOutlined,
  DatabaseOutlined,
  DownloadOutlined,
  UploadOutlined,
  FolderAddOutlined,
} from "../../../components/common/Icon";
import ImportExcelModal from "../../../components/common/ImportExcelModal";
import IndicatorsTab, { type IndicatorsActions } from "../Indicators";
import IndicatorGroupsTab, { type IndicatorGroupsActions } from "../IndicatorGroups";
import FormTemplatesTab from "../FormTemplatesTab";
import TestMethodsTab, { type TestMethodsActions } from "../TestMethods";
import StandardsTab, { type StandardsActions } from "../Standards";
import TestResultValuesTab, {
  type TestResultValuesActions,
} from "../TestResultValues";
import NotesTab, { type NotesActions } from "../Notes";
import SpecimenTypesTab, { type SpecimenTypesActions } from "../SpecimenTypes";
import SampleTypeCategoriesTab, {
  type SampleTypeCategoriesActions,
} from "../SampleTypeCategories";
import SampleConditionsTab, {
  type SampleConditionActions,
} from "../SampleStatuses";
import MeasureUnitsTab, { type MeasureUnitActions } from "../MeasureUnits";
import ServiceCatalogPage, { type ServiceCatalogActions } from "../ServiceCatalog/ServiceCatalogPage";
import ExportExcelButton from "./components/ExportExcelButton";
import { useMasterDataState, useMasterDataSidebar } from "./hooks";
import { useMasterDataActions } from "./hooks/useMasterDataActions";
import {
  MasterDataTable,
  MasterDataModal,
  StatisticsCards,
  AsyncDropdownButton,
  MasterDataSidebar,
} from "./components";
import {
  categoryLabels,
  categoryPermissionMap,
  importTypeMap,
  getColumns,
  getStatCount,
} from "./constants";
import { compareBySidebarOrder } from "./constants/categoryGroups";
import { MasterDataItem } from "./types";
import { authService } from "../../../services/authService";
import { PERMISSIONS } from "../../../constants/permissionMapping";
import "../../../styles/ListCard.css";
import "../MasterData.css";

// Tab tự quản dữ liệu + nút thao tác, không có số đếm thống kê
const SELF_MANAGED_TABS = ["services"];

const MasterDataList: React.FC = () => {
  // Xếp theo thứ tự sidebar → mục mặc định khi vào trang = mục đầu tiên trên sidebar
  const visibleCategories = useMemo(
    () =>
      Object.entries(categoryLabels)
        .filter(([key]) => {
          const requiredPermission = categoryPermissionMap[key];
          return requiredPermission
            ? authService.hasPermission(requiredPermission)
            : false;
        })
        .sort(([a], [b]) => compareBySidebarOrder(a, b)),
    [],
  );

  const firstVisibleCategory = visibleCategories[0]?.[0] ?? "";

  const {
    activeCategory,
    data,
    totalCount,
    pagination,
    loading,
    statistics,
    statisticsLoading,
    error,
    searchText,
    isModalOpen,
    editingItem,
    modalLoading,
    importModalOpen,
    downloadingTemplate,
    users,
    currentData,
    filteredData,
    setActiveCategory,
    setSearchText,
    setIsModalOpen,
    setEditingItem,
    setModalLoading,
    setImportModalOpen,
    setDownloadingTemplate,
    setError,
    fetchStatistics,
    fetchCategoryData,
    handleTableChange,
  } = useMasterDataState(firstVisibleCategory);

  const {
    canImport,
    handleCreate,
    handleEdit,
    handleDelete,
    handleModalOk,
    handleImportExcel,
    handleDownloadTemplate,
    handleExportExcel,
  } = useMasterDataActions({
    activeCategory,
    currentData,
    editingItem,
    setIsModalOpen,
    setEditingItem,
    setModalLoading,
    setImportModalOpen,
    setDownloadingTemplate,
    setError,
    fetchCategoryData,
    fetchStatistics,
  });

  const sidebar = useMasterDataSidebar(activeCategory);

  const [form] = Form.useForm();
  const [testMethodsRefreshKey, setTestMethodsRefreshKey] = useState(0);
  const [standardsRefreshKey, setStandardsRefreshKey] = useState(0);
  const [specimenTypesRefreshKey, setSpecimenTypesRefreshKey] = useState(0);
  const [sampleTypeCategoriesRefreshKey, setSampleTypeCategoriesRefreshKey] =
    useState(0);
  const [sampleConditionsRefreshKey, setSampleConditionsRefreshKey] =
    useState(0);
  const [testResultValuesRefreshKey, setTestResultValuesRefreshKey] =
    useState(0);
  const [notesRefreshKey, setNotesRefreshKey] = useState(0);
  const [measureUnitsRefreshKey, setMeasureUnitsRefreshKey] = useState(0);

  const hasVisibleCategories = visibleCategories.length > 0;
  const [searchParams, setSearchParams] = useSearchParams();

  useEffect(() => {
    if (!hasVisibleCategories) return;
    const tabParam = searchParams.get('tab');
    if (tabParam && visibleCategories.some(([key]) => key === tabParam)) {
      setActiveCategory(tabParam);
      setSearchText("");
      searchParams.delete('tab');
      setSearchParams(searchParams, { replace: true });
    }
  }, [searchParams, hasVisibleCategories, visibleCategories, setActiveCategory, setSearchText, setSearchParams]);

  useEffect(() => {
    if (!hasVisibleCategories) {
      return;
    }

    const activeCategoryVisible = visibleCategories.some(
      ([key]) => key === activeCategory,
    );

    if (!activeCategoryVisible) {
      setActiveCategory(firstVisibleCategory);
      setSearchText("");
    }
  }, [
    activeCategory,
    firstVisibleCategory,
    hasVisibleCategories,
    setActiveCategory,
    setSearchText,
    visibleCategories,
  ]);

  // Refs for tab actions
  const sampleConditionsRef = useRef<SampleConditionActions>(null);
  const sampleTypeCategoriesRef = useRef<SampleTypeCategoriesActions>(null);
  const specimenTypesRef = useRef<SpecimenTypesActions>(null);
  const testMethodsRef = useRef<TestMethodsActions>(null);
  const standardsRef = useRef<StandardsActions>(null);
  const indicatorsRef = useRef<IndicatorsActions>(null);
  const indicatorGroupsRef = useRef<IndicatorGroupsActions>(null);
  const testResultValuesRef = useRef<TestResultValuesActions>(null);
  const notesRef = useRef<NotesActions>(null);
  const measureUnitsRef = useRef<MeasureUnitActions>(null);
  const servicesRef = useRef<ServiceCatalogActions>(null);
  const exportServices = useCallback(async () => {
    await servicesRef.current?.exportExcel();
  }, []);

  // Permission check - All Master Data uses unified permissions now
  const canCreate = authService.hasPermission(PERMISSIONS.MasterData.Create);
  const canEdit = authService.hasPermission(PERMISSIONS.MasterData.Edit);
  const canDelete = authService.hasPermission(PERMISSIONS.MasterData.Delete);

  // Memoized columns
  const columns = useMemo(
    () =>
      getColumns(
        activeCategory,
        users,
        (record) => handleEdit(record, form),
        handleDelete,
      ),
    [activeCategory, users, handleEdit, handleDelete, form],
  );

  const sidebarCategories = useMemo(
    () =>
      visibleCategories.map(([key, label]) => ({
        key,
        label,
        count: SELF_MANAGED_TABS.includes(key) ? undefined : getStatCount(key, statistics),
      })),
    [visibleCategories, statistics],
  );

  const switchCategory = useCallback(
    (key: string) => {
      setActiveCategory(key);
      setSearchText("");
      setError(null);
      // Các tab tự quản dữ liệu → tăng refreshKey để tải lại khi chuyển sang
      if (key === "testMethods") setTestMethodsRefreshKey((prev) => prev + 1);
      if (key === "standards") setStandardsRefreshKey((prev) => prev + 1);
      if (key === "specimenTypes") setSpecimenTypesRefreshKey((prev) => prev + 1);
      if (key === "sampleTypeCategories") setSampleTypeCategoriesRefreshKey((prev) => prev + 1);
      if (key === "sampleConditions") setSampleConditionsRefreshKey((prev) => prev + 1);
      if (key === "testResultValues") setTestResultValuesRefreshKey((prev) => prev + 1);
      if (key === "notes") setNotesRefreshKey((prev) => prev + 1);
      if (key === "measureUnits") setMeasureUnitsRefreshKey((prev) => prev + 1);
    },
    [setActiveCategory, setSearchText, setError],
  );

  // Rời "Dịch vụ & Bảng giá" khi còn đơn giá chưa lưu → hỏi xác nhận trước
  const handleSelectCategory = useCallback(
    (key: string) => {
      if (key !== activeCategory && activeCategory === "services" && servicesRef.current) {
        servicesRef.current.confirmDiscard(() => switchCategory(key));
        return;
      }
      switchCategory(key);
    },
    [activeCategory, switchCategory],
  );

  return (
    <div className="master-data-page">
      {error && (
        <Alert
          message="Lỗi"
          description={error}
          type="error"
          closable
          onClose={() => setError(null)}
          style={{ marginBottom: 16 }}
        />
      )}

      {/* Stats Cards */}
      <StatisticsCards
        statistics={statistics}
        statisticsLoading={statisticsLoading}
        open={sidebar.statsOpen}
        onToggle={sidebar.toggleStats}
      />

      <div className="master-data-layout">
      {hasVisibleCategories && (
        <MasterDataSidebar
          categories={sidebarCategories}
          activeKey={activeCategory}
          filterText={sidebar.filterText}
          rail={sidebar.rail}
          overlayOpen={sidebar.overlayOpen}
          flyGroup={sidebar.flyGroup}
          openGroups={sidebar.openGroups}
          onFilterChange={sidebar.setFilterText}
          onSelect={handleSelectCategory}
          onToggleGroup={sidebar.toggleGroup}
          onExpandAll={sidebar.expandAllGroups}
          onCollapseAll={sidebar.collapseAllGroups}
          onCollapse={sidebar.collapse}
          onExpand={sidebar.expand}
          onToggleFlyGroup={sidebar.toggleFlyGroup}
          onCloseFloating={sidebar.closeFloating}
        />
      )}

      <Card
        className="list-card master-data-content"
        title={
          <Space>
            <DatabaseOutlined />
            {categoryLabels[activeCategory] ?? "Ngân hàng dữ liệu"}
          </Space>
        }
        extra={
          canCreate &&
          hasVisibleCategories && (
            <Space>
              {/* Measure Units Tab */}
              {activeCategory === "measureUnits" && (
                <>
                  <Button
                    icon={<DownloadOutlined />}
                    onClick={() =>
                      measureUnitsRef.current?.handleDownloadTemplate()
                    }
                  >
                    Tải template
                  </Button>
                  <Button
                    icon={<UploadOutlined />}
                    onClick={() => measureUnitsRef.current?.handleImport()}
                  >
                    Nhập danh sách
                  </Button>
                  <Button
                    type="primary"
                    icon={<PlusOutlined />}
                    onClick={() => measureUnitsRef.current?.handleCreate()}
                  >
                    Thêm đơn vị tính
                  </Button>
                </>
              )}

              {/* Sample Conditions Tab */}
              {activeCategory === "sampleConditions" && (
                <>
                  <Button
                    icon={<DownloadOutlined />}
                    onClick={() =>
                      sampleConditionsRef.current?.handleDownloadTemplate()
                    }
                  >
                    Tải template
                  </Button>
                  <Button
                    icon={<UploadOutlined />}
                    onClick={() => sampleConditionsRef.current?.handleImport()}
                  >
                    Nhập danh sách
                  </Button>
                  <Button
                    type="primary"
                    icon={<PlusOutlined />}
                    onClick={() => sampleConditionsRef.current?.handleCreate()}
                  >
                    Thêm tình trạng mẫu
                  </Button>
                </>
              )}

              {/* Sample Type Categories Tab */}
              {activeCategory === "sampleTypeCategories" && (
                <>
                  <Button
                    icon={<DownloadOutlined />}
                    onClick={() =>
                      sampleTypeCategoriesRef.current?.handleDownloadTemplate()
                    }
                  >
                    Tải template
                  </Button>
                  <Button
                    icon={<UploadOutlined />}
                    onClick={() =>
                      sampleTypeCategoriesRef.current?.handleImport()
                    }
                  >
                    Nhập danh sách
                  </Button>
                  <Button
                    type="primary"
                    icon={<PlusOutlined />}
                    onClick={() =>
                      sampleTypeCategoriesRef.current?.handleCreate()
                    }
                  >
                    Thêm danh mục
                  </Button>
                </>
              )}

              {/* Specimen Types Tab */}
              {activeCategory === "specimenTypes" && (
                <>
                  <Button
                    icon={<DownloadOutlined />}
                    onClick={() =>
                      specimenTypesRef.current?.handleDownloadTemplate()
                    }
                  >
                    Tải template
                  </Button>
                  <Button
                    icon={<UploadOutlined />}
                    onClick={() => specimenTypesRef.current?.handleImport()}
                  >
                    Nhập danh sách
                  </Button>
                  <Button
                    type="primary"
                    icon={<PlusOutlined />}
                    onClick={() => specimenTypesRef.current?.handleCreate()}
                  >
                    Thêm nền mẫu
                  </Button>
                </>
              )}

              {/* Test Methods Tab */}
              {activeCategory === "testMethods" && (
                <>
                  <Button
                    icon={<DownloadOutlined />}
                    onClick={() =>
                      testMethodsRef.current?.handleDownloadTemplate()
                    }
                  >
                    Tải template
                  </Button>
                  <Button
                    icon={<UploadOutlined />}
                    onClick={() => testMethodsRef.current?.handleImport()}
                  >
                    Nhập danh sách
                  </Button>
                  <Button
                    type="primary"
                    icon={<PlusOutlined />}
                    onClick={() => testMethodsRef.current?.handleCreate()}
                  >
                    Thêm phương pháp
                  </Button>
                  {authService.isAdmin() && (
                    <>
                      <AsyncDropdownButton
                        label="Tải template (Admin)"
                        icon={<DownloadOutlined />}
                        style={{ borderColor: "#faad14", color: "#faad14" }}
                        items={[
                          {
                            key: "testMethod",
                            label: "Tải template phương pháp",
                            icon: <DownloadOutlined />,
                            onClick: () =>
                              testMethodsRef.current?.handleDownloadAdminTemplate(),
                          },
                        ]}
                      />
                      <AsyncDropdownButton
                        label="Nhập danh sách (Admin)"
                        icon={<UploadOutlined />}
                        style={{ borderColor: "#faad14", color: "#faad14" }}
                        items={[
                          {
                            key: "testMethod",
                            label: "Nhập template phương pháp",
                            icon: <UploadOutlined />,
                            onClick: () => testMethodsRef.current?.handleAdminImport(),
                          },
                        ]}
                      />
                    </>
                  )}
                </>
              )}

              {/* Standards Tab */}
              {activeCategory === "standards" && (
                <>
                  <Button
                    icon={<DownloadOutlined />}
                    onClick={() =>
                      standardsRef.current?.handleDownloadTemplate()
                    }
                  >
                    Tải template
                  </Button>
                  <Button
                    icon={<UploadOutlined />}
                    onClick={() => standardsRef.current?.handleImport()}
                  >
                    Nhập danh sách
                  </Button>
                  <Button
                    type="primary"
                    icon={<PlusOutlined />}
                    onClick={() => standardsRef.current?.handleCreate()}
                  >
                    Thêm tiêu chuẩn
                  </Button>
                </>
              )}

              {/* Indicators Tab */}
              {activeCategory === "indicators" && (
                <>
                  <Button
                    icon={<DownloadOutlined />}
                    onClick={() =>
                      indicatorsRef.current?.handleDownloadTemplate()
                    }
                  >
                    Tải template
                  </Button>
                  <Button
                    icon={<UploadOutlined />}
                    onClick={() => indicatorsRef.current?.handleImport()}
                  >
                    Nhập danh sách
                  </Button>
                  <Button
                    type="primary"
                    icon={<PlusOutlined />}
                    onClick={() => indicatorsRef.current?.handleBulkCreate()}
                  >
                    Thêm chỉ tiêu
                  </Button>
                  {authService.isAdmin() && (
                    <>
                      <AsyncDropdownButton
                        label="Tải template (Admin)"
                        icon={<DownloadOutlined />}
                        style={{ borderColor: "#faad14", color: "#faad14" }}
                        items={[
                          {
                            key: "indicator",
                            label: "Tải template chỉ tiêu",
                            icon: <DownloadOutlined />,
                            onClick: () =>
                              indicatorsRef.current?.handleDownloadAdminTemplate(),
                          },
                        ]}
                      />
                      <AsyncDropdownButton
                        label="Nhập danh sách (Admin)"
                        icon={<UploadOutlined />}
                        style={{ borderColor: "#faad14", color: "#faad14" }}
                        items={[
                          {
                            key: "indicator",
                            label: "Nhập template chỉ tiêu",
                            icon: <UploadOutlined />,
                            onClick: () => indicatorsRef.current?.handleAdminImport(),
                          },
                        ]}
                      />
                    </>
                  )}
                </>
              )}

              {/* Indicator Groups Tab */}
              {activeCategory === "indicatorGroups" && (
                <>
                  <Button
                    icon={<DownloadOutlined />}
                    onClick={() => indicatorGroupsRef.current?.handleDownloadTemplate()}
                  >
                    Tải template
                  </Button>
                  <Button
                    icon={<UploadOutlined />}
                    onClick={() => indicatorGroupsRef.current?.handleImport()}
                  >
                    Nhập danh sách
                  </Button>
                  <Button
                    type="primary"
                    icon={<FolderAddOutlined />}
                    onClick={() => indicatorGroupsRef.current?.handleCreate()}
                  >
                    Thêm nhóm
                  </Button>
                </>
              )}

              {/* Test Result Values Tab */}
              {activeCategory === "testResultValues" && (
                <>
                  <Button
                    icon={<DownloadOutlined />}
                    onClick={() =>
                      testResultValuesRef.current?.handleDownloadTemplate()
                    }
                  >
                    Tải template
                  </Button>
                  <Button
                    icon={<UploadOutlined />}
                    onClick={() => testResultValuesRef.current?.handleImport()}
                  >
                    Nhập danh sách
                  </Button>
                  <Button
                    type="primary"
                    icon={<PlusOutlined />}
                    onClick={() => testResultValuesRef.current?.handleCreate()}
                  >
                    Thêm kết quả
                  </Button>
                </>
              )}

              {/* Services Tab (L2) */}
              {activeCategory === "services" && (
                <>
                  <ExportExcelButton onExport={exportServices} />
                  {authService.hasPermission(PERMISSIONS.MasterData.Import) && (
                    <Button icon={<UploadOutlined />} onClick={() => servicesRef.current?.openImport()}>
                      Nhập Excel
                    </Button>
                  )}
                  {authService.hasPermission(PERMISSIONS.MasterData.Create) && (
                    <Button
                      type="primary"
                      icon={<PlusOutlined />}
                      onClick={() => servicesRef.current?.openBuilder()}
                    >
                      Tạo dịch vụ
                    </Button>
                  )}
                </>
              )}

              {/* Notes Tab */}
              {activeCategory === "notes" && (
                <>
                  <Button
                    icon={<DownloadOutlined />}
                    onClick={() => notesRef.current?.handleDownloadTemplate()}
                  >
                    Tải template
                  </Button>
                  <Button
                    icon={<UploadOutlined />}
                    onClick={() => notesRef.current?.handleImport()}
                  >
                    Nhập danh sách
                  </Button>
                  <Button
                    type="primary"
                    icon={<PlusOutlined />}
                    onClick={() => notesRef.current?.handleCreate()}
                  >
                    Thêm ghi chú
                  </Button>
                </>
              )}

              {/* Other tabs (departments, laboratories, etc.) - use old handleCreate */}
              {activeCategory !== "indicators" &&
                activeCategory !== "indicatorGroups" &&
                activeCategory !== "formTemplates" &&
                activeCategory !== "testMethods" &&
                activeCategory !== "standards" &&
                activeCategory !== "testResultValues" &&
                activeCategory !== "notes" &&
                activeCategory !== "specimenTypes" &&
                activeCategory !== "sampleTypeCategories" &&
                activeCategory !== "sampleConditions" &&
                activeCategory !== "measureUnits" &&
                !SELF_MANAGED_TABS.includes(activeCategory) && (
                  <Button
                    type="primary"
                    icon={<PlusOutlined />}
                    onClick={() => handleCreate(form)}
                  >
                    Thêm mới
                  </Button>
                )}
            </Space>
          )
        }
      >
        {hasVisibleCategories ? (
          <Tabs
            activeKey={activeCategory}
            onChange={handleSelectCategory}
            // Thanh tab cũ thay bằng MasterDataSidebar; Tabs chỉ còn giữ nội dung từng danh mục
            renderTabBar={() => <></>}
            items={visibleCategories.map(([key, label]) => ({
              key,
              label,
              children:
                key === "indicators" ? (
                  <IndicatorsTab
                    ref={indicatorsRef}
                    onDataChange={() => fetchStatistics()}
                  />
                ) : key === "indicatorGroups" ? (
                  <IndicatorGroupsTab
                    ref={indicatorGroupsRef}
                    onDataChange={() => fetchStatistics()}
                  />
                ) : key === "formTemplates" ? (
                  <FormTemplatesTab />
                ) : key === "testMethods" ? (
                  <TestMethodsTab
                    ref={testMethodsRef}
                    onDataChange={() => fetchStatistics()}
                    refreshKey={testMethodsRefreshKey}
                  />
                ) : key === "standards" ? (
                  <StandardsTab
                    ref={standardsRef}
                    onDataChange={() => fetchStatistics()}
                    refreshKey={standardsRefreshKey}
                  />
                ) : key === "testResultValues" ? (
                  <TestResultValuesTab
                    ref={testResultValuesRef}
                    onDataChange={() => fetchStatistics()}
                    refreshKey={testResultValuesRefreshKey}
                  />
                ) : key === "notes" ? (
                  <NotesTab
                    ref={notesRef}
                    onDataChange={() => fetchStatistics()}
                    refreshKey={notesRefreshKey}
                  />
                ) : key === "specimenTypes" ? (
                  <SpecimenTypesTab
                    ref={specimenTypesRef}
                    onDataChange={() => fetchStatistics()}
                    refreshKey={specimenTypesRefreshKey}
                  />
                ) : key === "sampleTypeCategories" ? (
                  <SampleTypeCategoriesTab
                    ref={sampleTypeCategoriesRef}
                    onDataChange={() => fetchStatistics()}
                    refreshKey={sampleTypeCategoriesRefreshKey}
                  />
                ) : key === "sampleConditions" ? (
                  <SampleConditionsTab
                    ref={sampleConditionsRef}
                    onDataChange={() => fetchStatistics()}
                    refreshKey={sampleConditionsRefreshKey}
                  />
                ) : key === "measureUnits" ? (
                  <MeasureUnitsTab
                    ref={measureUnitsRef}
                    onDataChange={() => fetchStatistics()}
                    refreshKey={measureUnitsRefreshKey}
                  />
                ) : key === "services" ? (
                  activeCategory === "services" && <ServiceCatalogPage ref={servicesRef} />
                ) : (
                  <MasterDataTable
                    activeCategory={activeCategory}
                    loading={loading[key]}
                    filteredData={filteredData}
                    columns={columns}
                    pagination={pagination}
                    totalCount={totalCount}
                    searchText={searchText}
                    onSearchChange={setSearchText}
                    onTableChange={handleTableChange}
                  />
                ),
            }))}
          />
        ) : (
          <div className="master-data-empty-state">
            <Empty description="Bạn chưa được cấp quyền truy cập dữ liệu chi tiết." />
          </div>
        )}
      </Card>
      </div>

      {/* Create/Edit Modal */}
      {hasVisibleCategories && (
        <MasterDataModal
          open={isModalOpen}
          loading={modalLoading}
          activeCategory={activeCategory}
          editingItem={editingItem}
          form={form}
          users={users}
          departments={data.departments || []}
          onOk={() => handleModalOk(form)}
          onCancel={() => {
            setIsModalOpen(false);
            setError(null);
            form.resetFields();
          }}
        />
      )}

      {/* Import Excel Modal */}
      {hasVisibleCategories && canImport && importTypeMap[activeCategory] && (
        <ImportExcelModal
          open={importModalOpen}
          onClose={() => setImportModalOpen(false)}
          onSuccess={() => {
            setImportModalOpen(false);
            fetchCategoryData(activeCategory, true);
          }}
          importType={importTypeMap[activeCategory]!}
          title={`Import ${categoryLabels[activeCategory]}`}
        />
      )}
    </div>
  );
};

export default MasterDataList;
