// @ts-nocheck
import React, { useRef, useEffect, useState, useMemo, useCallback } from "react";
import {
  Form,
  Input,
  DatePicker,
  Button,
  Select,
  message,
  Spin,
} from "antd";
import dayjs from "dayjs";
import {
  TestRequestStatus,
  ResultLanguage,
  SamplingRequirement,
  SampleStorageOption,
} from "../../../types/testRequest";
import { useTestRequestFormData } from "./hooks/useTestRequestFormData";
import { useTestRequestFormActions } from "./hooks/useTestRequestFormActions";
import {
  ContractInfoSection,
  CustomerInfoSection,
  SampleTableSection,
  CustomerRequirementSection,
  OtherServicesSection,
  HiddenLegacyFields,
  CostInfoSection,
  GroupSelectorModal,
  IndicatorSelectionModal,
  LaboratorySelectionModal,
  StickySummaryBar,
} from "./components";
import { authService } from "../../../services/authService";
import type { CustomIndicatorName } from "../../../utils/indicatorName";
import "../TestRequestForm.css";
import { PATH_ROUTES } from "../../../constants";
import { usePageTitleOverride } from "../../../hooks/usePageTitle";
import { useHeaderHeight } from "../../../hooks/useHeaderHeight";

const TestRequestForm: React.FC = () => {
  // Data hook
  const {
    form,
    isEditMode,
    loading,
    setLoading,
    loadingData,
    id,
    sampleTypeTask,
    comparisonStandardOptions,
    sampleCodePrefix,
    setSampleCodePrefix,
    updateSampleCodesPrefix,
    validateContractNumberDebounced,
    currentStatus,
    isFieldLocked,
    isSamplesLocked,
    isEditRequiresApproval,
    samples,
    setSamples,
    indicatorGroups,
    indicators,
    storageLocations,
    organizations,
    organizationOptions,
    organizationSearching,
    laboratories,
    specimenTypes,
    specimenTypesWithIndicators,
    indicatorToSpecimenTypesMap,
    specimenTypeOptions,
    handleSpecimenTypeSearch,
    handleSpecimenTypeSelect,
    handleOrganizationSearch,
    handleOrganizationSelect,
    handlePhoneBlur,
    handlePhoneEnter,
    sampleConditionOptions,
    sampleTypeCategories,
    totalSampleCost,
    sampleCostMap,
    indicatorModalVisible,
    setIndicatorModalVisible,
    currentSampleKey,
    setCurrentSampleKey,
    tempSelectedIndicators,
    setTempSelectedIndicators,
    tempSelectedIndicatorMethods,
    setTempSelectedIndicatorMethods,
    expandedIndicators,
    setExpandedIndicators,
    selectedGroupFilter,
    setSelectedGroupFilter,
    indicatorSearchText,
    setIndicatorSearchText,
    groupSelectorVisible,
    setGroupSelectorVisible,
    groupSearchText,
    setGroupSearchText,
    currentSampleSpecimenTypeId,
    setCurrentSampleSpecimenTypeId,
    currentSampleSpecimenTypeName,
    setCurrentSampleSpecimenTypeName,
    specimenTypeIndicatorIds,
    setSpecimenTypeIndicatorIds,
    specimenTypeFilterActive,
    setSpecimenTypeFilterActive,
    selectedIndicatorDates,
    setSelectedIndicatorDates,
    checkedIndicators,
    setCheckedIndicators,
    expandedGroups,
    setExpandedGroups,
    expandedGroupsInSelector,
    setExpandedGroupsInSelector,
    indicatorMethodsMap,
    laboratoryModalVisible,
    setLaboratoryModalVisible,
    selectedLaboratoryId,
    setSelectedLaboratoryId,
    laboratoryRequestDate,
    setLaboratoryRequestDate,
    indicatorsToSend,
    setIndicatorsToSend,
    indicatorLaboratoryMap,
    setIndicatorLaboratoryMap,
    expandedLabGroups,
    setExpandedLabGroups,
    sampleIndicatorIdMap,
    customPrices,
    setCustomPrices,
    customIndicatorNames,
    setCustomIndicatorNames,
    getMasterIndicator,
    originalData,
    sourceQuotationId,
    provinces,
    wards,
    setWards,
    selectedProvinceCode,
    setSelectedProvinceCode,
    selectedWardCode,
    setSelectedWardCode,
    getIndicatorInfo,
    resolveIndicator,
    resolveIndicatorMethod,
    getMethodsForIndicator,
    getIndicatorMethodInfo,
    getFilteredIndicators,
    getFilteredGroupsWithIndicators,
    registerQuickCreatedIndicator,
    clearDraft,
    navigate,
  } = useTestRequestFormData();

  // Actions hook
  const {
    addSample,
    addExistingSample,
    removeSample,
    updateSample,
    commitSampleCode,
    duplicateSample,
    openIndicatorModal,
    handleIndicatorModalOk,
    handleIndicatorModalCancel,
    removeIndicatorFromSample,
    toggleIndicator,
    toggleIndicatorMethod,
    handleIndicatorDateChange,
    toggleCheckedIndicator,
    handleSelectAllIndicators,
    handleGroupSelect,
    handleSendToLaboratory,
    handleConfirmSendToLaboratory,
    onFinish,
    handlePreviewForm,
  } = useTestRequestFormActions({
    form,
    isEditMode,
    id,
    samples,
    setSamples,
    resolveIndicator,
    resolveIndicatorMethod,
    indicatorGroups,
    provinces,
    wards,
    sampleCodePrefix,
    totalSampleCost,
    selectedIndicatorDates,
    setSelectedIndicatorDates,
    checkedIndicators,
    setCheckedIndicators,
    indicatorLaboratoryMap,
    setIndicatorLaboratoryMap,
    isSamplesLocked,
    setLoading,
    navigate,
    currentSampleKey,
    setCurrentSampleKey,
    tempSelectedIndicators,
    setTempSelectedIndicators,
    tempSelectedIndicatorMethods,
    setTempSelectedIndicatorMethods,
    setIndicatorModalVisible,
    setSelectedGroupFilter,
    indicatorMethodsMap,
    setCurrentSampleSpecimenTypeId,
    setCurrentSampleSpecimenTypeName,
    setSpecimenTypeIndicatorIds,
    setSpecimenTypeFilterActive,
    laboratories,
    selectedLaboratoryId,
    setSelectedLaboratoryId,
    laboratoryRequestDate,
    setLaboratoryRequestDate,
    indicatorsToSend,
    setIndicatorsToSend,
    setLaboratoryModalVisible,
    expandedLabGroups,
    setExpandedLabGroups,
    sampleIndicatorIdMap,
    originalData,
    isEditRequiresApproval,
    specimenTypes,
    sourceQuotationId,
    customPrices,
    setCustomPrices,
    customIndicatorNames,
    clearDraft,
  });

  // Ref to form sections to detect when scrolled past
  const formSectionsRef = useRef<HTMLDivElement>(null);

  // Admin sửa tên chỉ tiêu trên phiếu (kể cả dòng đã gửi / đã chấp nhận TN) — lưu cùng nút "Lưu phiếu"
  const canEditIndicatorName = useMemo(() => authService.isAdmin(), []);
  const handleIndicatorNameChange = useCallback(
    (key: string, value: CustomIndicatorName) =>
      setCustomIndicatorNames((prev) => ({ ...prev, [key]: value })),
    [setCustomIndicatorNames],
  );

  // Wrapper ổn định (ref-indirection) cho các handler của SampleTableSection:
  // identity tạo đúng 1 lần nên React.memo của bảng mẫu có tác dụng khi gõ ở
  // các field Hợp đồng/Khách hàng, nhưng luôn gọi closure MỚI NHẤT nên không
  // có rủi ro stale — hành vi không đổi
  const sampleHandlersRef = useRef({});
  sampleHandlersRef.current = {
    addSample,
    removeSample,
    updateSample,
    commitSampleCode,
    duplicateSample,
    openIndicatorModal,
    removeIndicatorFromSample,
    handleSpecimenTypeSearch,
    handleSpecimenTypeSelect,
    addExistingSample,
    setSamples,
  };
  // LƯU Ý: isSamplesLocked KHÔNG đi qua wrapper vĩnh viễn — nó được SampleTableSection
  // gọi LÚC RENDER (disabled nút, banner khóa) nên phải giữ identity useCallback
  // [isEditMode, currentStatus] để memo của bảng re-render đúng lúc trạng thái khóa đổi
  const stableSampleHandlers = useMemo(
    () => ({
      addSample: () => sampleHandlersRef.current.addSample(),
      removeSample: (key) => sampleHandlersRef.current.removeSample(key),
      updateSample: (key, field, value) =>
        sampleHandlersRef.current.updateSample(key, field, value),
      commitSampleCode: (key, newCode) =>
        sampleHandlersRef.current.commitSampleCode(key, newCode),
      duplicateSample: (key) => sampleHandlersRef.current.duplicateSample(key),
      openIndicatorModal: (key) =>
        sampleHandlersRef.current.openIndicatorModal(key),
      removeIndicator: (sampleKey, methodKey) =>
        sampleHandlersRef.current.removeIndicatorFromSample(sampleKey, methodKey),
      handleSpecimenTypeSearch: (text) =>
        sampleHandlersRef.current.handleSpecimenTypeSearch(text),
      handleSpecimenTypeSelect: (key, value) =>
        sampleHandlersRef.current.handleSpecimenTypeSelect(key, value),
      onAddExistingSample: (sample, inds) =>
        sampleHandlersRef.current.addExistingSample(sample, inds),
      onImportSamples: (newSamples) =>
        sampleHandlersRef.current.setSamples((prev) => [...prev, ...newSamples]),
    }),
    [],
  );
  const [showSummaryBar, setShowSummaryBar] = useState(false);
  const [summaryBarStyle, setSummaryBarStyle] = useState<React.CSSProperties>(
    {},
  );
  // Mép dưới header (đo thật, đúng cho cả menu ngang 1–2 hàng và menu dọc)
  const headerBottom = useHeaderHeight();
  const headerBottomRef = useRef(headerBottom);
  headerBottomRef.current = headerBottom;

  // Watch specific form values for sticky summary bar
  const watchedCustomerName = Form.useWatch("customerName", form);
  const watchedContactPerson = Form.useWatch("contactPerson", form);
  const watchedPhone = Form.useWatch("phone", form);
  const watchedContractNumber = Form.useWatch("contractNumber", form);
  const watchedExpectedCompletionDate = Form.useWatch(
    "expectedCompletionDate",
    form,
  );

  usePageTitleOverride(
    isEditMode && watchedContractNumber?.trim()
      ? `Sửa phiếu - ${watchedContractNumber.trim()}`
      : undefined,
  );

  useEffect(() => {
    const formSections = formSectionsRef.current;
    if (!formSections) return;

    // Mobile không hiện thanh tóm tắt cố định
    const getHeaderHeight = () =>
      window.innerWidth <= 767 ? 0 : headerBottomRef.current;

    const handleScroll = () => {
      if (formSections) {
        const rect = formSections.getBoundingClientRect();
        const headerHeight = getHeaderHeight();
        // Show summary bar when scrolled past ~25% of the section
        const threshold = rect.height * 0.75;
        setShowSummaryBar(
          headerHeight > 0 && rect.bottom < headerHeight + threshold,
        );

        // Match summary bar width to the content wrapper (same as header)
        const contentWrapper = document.querySelector(".main-content-wrapper");
        if (contentWrapper) {
          const wrapperRect = contentWrapper.getBoundingClientRect();
          setSummaryBarStyle({
            top: headerBottomRef.current,
            left: wrapperRect.left,
            right: window.innerWidth - wrapperRect.right,
            width: wrapperRect.width,
          });
        }
      }
    };

    window.addEventListener("scroll", handleScroll, { passive: true });
    window.addEventListener("resize", handleScroll, { passive: true });
    handleScroll(); // Check initial state

    return () => {
      window.removeEventListener("scroll", handleScroll);
      window.removeEventListener("resize", handleScroll);
    };
  }, []);

  return (
    <>
      {/* Fixed summary bar - appears when scrolled past form sections */}
      {showSummaryBar && (
        <div className="fixed-summary-bar-wrapper" style={summaryBarStyle}>
          <StickySummaryBar
            contractNumber={watchedContractNumber}
            expectedCompletionDate={watchedExpectedCompletionDate}
            customerName={watchedCustomerName}
            contactPerson={watchedContactPerson}
            phone={watchedPhone}
          />
        </div>
      )}

      <div className="test-request-form">
        <Spin spinning={loadingData}>
          {/* [TEMPORARY] Tạm tắt alert cảnh báo cần phê duyệt - KH cho phép edit trực tiếp */}
          {/* [OLD LOGIC]
        {isEditRequiresApproval() && (
          <Alert
            message="Lưu ý: Thay đổi cần phê duyệt"
            description="Phiếu yêu cầu đang ở trạng thái Đã gửi mẫu hoặc Đang thử nghiệm. Bạn chỉ có thể chỉnh sửa Thông tin mẫu. Các thông tin như Số HĐ, Ngày HĐ, Thông tin khách hàng đã bị khóa. Thay đổi sẽ cần được QLCL phê duyệt trước khi được áp dụng."
            type="warning"
            showIcon
            style={{ marginBottom: 16 }}
          />
        )}
        */}

          <Form
            form={form}
            layout="vertical"
            requiredMark={(label, { required }) => (
              <>
                {label}
                {required && <span className="trf-req">*</span>}
              </>
            )}
            onFinish={onFinish}
            onFinishFailed={(errorInfo) => {
              const firstError = errorInfo.errorFields[0];
              if (firstError) {
                message.error(
                  firstError.errors[0] ||
                    "Vui lòng kiểm tra lại các trường bắt buộc",
                );
              } else {
                message.error("Vui lòng kiểm tra lại các trường bắt buộc");
              }
            }}
            onKeyDown={(e) => {
              // Prevent form submission on Enter key press in input fields
              // Only submit form when clicking the Submit button
              if (
                e.key === "Enter" &&
                (e.target as HTMLElement).tagName === "INPUT"
              ) {
                e.preventDefault();
              }
            }}
            initialValues={{
              contractDate: dayjs(),
              requestDate: dayjs(),
              status: TestRequestStatus.Pending,
              resultLanguage: ResultLanguage.Vietnamese,
              samplingRequirement: SamplingRequirement.CustomerSampling,
              samplingMethod: 0,
              sampleStorageOption: SampleStorageOption.No,
              sampleType: ["service"],
              separatePassedResults: true,
              methodRequirement: "westHighlandInstitute",
              deliveryDirectPickup: true,
              deliveryPostal: false,
              deliveryEmail: false,
              deliveryFax: false,
              publicResultViaQr: false,
              returnStoredSample: false,
              reportRecipientIsOther: false,
              invoiceIsOther: false,
              otherServices: [],
              comparisonStandards: [],
            }}
          >
            {/* Top sections row: Hợp đồng (bao gồm Loại hình mẫu), Khách hàng */}
            <div ref={formSectionsRef} className="trf-row">
              <ContractInfoSection
                  isEditMode={isEditMode}
                  isFieldLocked={isFieldLocked}
                  updateSampleCodesPrefix={updateSampleCodesPrefix}
                  validateContractNumberDebounced={
                    validateContractNumberDebounced
                  }
                  currentStatus={currentStatus}
                />
                <CustomerInfoSection
                  form={form}
                  isFieldLocked={isFieldLocked}
                  provinces={provinces}
                  wards={wards}
                  setWards={setWards}
                  selectedProvinceCode={selectedProvinceCode}
                  setSelectedProvinceCode={setSelectedProvinceCode}
                  selectedWardCode={selectedWardCode}
                  setSelectedWardCode={setSelectedWardCode}
                  organizationOptions={organizationOptions}
                  organizationSearching={organizationSearching}
                  handleOrganizationSearch={handleOrganizationSearch}
                  handleOrganizationSelect={handleOrganizationSelect}
                  handlePhoneBlur={handlePhoneBlur}
                  handlePhoneEnter={handlePhoneEnter}
                />
            </div>

            {/* Bảng thông tin mẫu */}
            <SampleTableSection
              samples={samples}
              sampleCodePrefix={sampleCodePrefix}
              isSamplesLocked={isSamplesLocked}
              addSample={stableSampleHandlers.addSample}
              removeSample={stableSampleHandlers.removeSample}
              updateSample={stableSampleHandlers.updateSample}
              commitSampleCode={stableSampleHandlers.commitSampleCode}
              duplicateSample={stableSampleHandlers.duplicateSample}
              openIndicatorModal={stableSampleHandlers.openIndicatorModal}
              removeIndicator={stableSampleHandlers.removeIndicator}
              sampleCostMap={sampleCostMap}
              sampleTypeTask={sampleTypeTask}
              getIndicatorInfo={getIndicatorInfo}
              getIndicatorMethodInfo={getIndicatorMethodInfo}
              indicatorLaboratoryMap={indicatorLaboratoryMap}
              customIndicatorNames={customIndicatorNames}
              specimenTypes={specimenTypes}
              specimenTypeOptions={specimenTypeOptions}
              handleSpecimenTypeSearch={stableSampleHandlers.handleSpecimenTypeSearch}
              handleSpecimenTypeSelect={stableSampleHandlers.handleSpecimenTypeSelect}
              sampleConditionOptions={sampleConditionOptions}
              indicators={indicators}
              indicatorMethodsMap={indicatorMethodsMap}
              onImportSamples={stableSampleHandlers.onImportSamples}
              onAddExistingSample={stableSampleHandlers.onAddExistingSample}
            />

            <div className="trf-row">
              {/* CỘT TRÁI: Yêu cầu của khách hàng */}
              <div className="trf-col">
                <CustomerRequirementSection
                  isFieldLocked={isFieldLocked}
                  comparisonStandardOptions={comparisonStandardOptions}
                />
              </div>

              {/* CỘT PHẢI: Dịch vụ khác + Chi phí */}
              <div className="trf-col">
                <OtherServicesSection
                  disabled={isFieldLocked("otherServices")}
                />
                <CostInfoSection
                  totalSampleCost={totalSampleCost}
                  sampleTypeTask={sampleTypeTask}
                  isEditMode={isEditMode}
                />
              </div>
            </div>

            {/* Các trường đã bỏ khỏi form nhưng vẫn giữ giá trị (phiếu cũ, nhân bản, nháp) */}
            <HiddenLegacyFields />

            {/* Hidden fields for legacy support */}
            <Form.Item name="requestDate" hidden>
              <DatePicker />
            </Form.Item>
            <Form.Item name="status" hidden>
              <Select />
            </Form.Item>
            <Form.Item name="customerEmail" hidden>
              <Input />
            </Form.Item>
          </Form>

          {/* Group Selector Modal */}
          <GroupSelectorModal
            visible={groupSelectorVisible}
            onClose={() => setGroupSelectorVisible(false)}
            groupSearchText={groupSearchText}
            setGroupSearchText={setGroupSearchText}
            indicatorGroups={indicatorGroups}
            indicators={indicators}
            expandedGroupsInSelector={expandedGroupsInSelector}
            setExpandedGroupsInSelector={setExpandedGroupsInSelector}
            selectedGroupFilter={selectedGroupFilter}
            getFilteredGroupsWithIndicators={getFilteredGroupsWithIndicators}
            handleGroupSelect={handleGroupSelect}
            setSelectedGroupFilter={setSelectedGroupFilter}
          />

          {/* Indicator Selection Modal */}
          <IndicatorSelectionModal
            visible={indicatorModalVisible}
            laboratories={laboratories}
            onOk={handleIndicatorModalOk}
            onCancel={handleIndicatorModalCancel}
            currentSampleKey={currentSampleKey}
            tempSelectedIndicators={tempSelectedIndicators}
            setTempSelectedIndicators={setTempSelectedIndicators}
            tempSelectedIndicatorMethods={tempSelectedIndicatorMethods}
            setTempSelectedIndicatorMethods={setTempSelectedIndicatorMethods}
            indicatorMethodsMap={indicatorMethodsMap}
            expandedIndicators={expandedIndicators}
            setExpandedIndicators={setExpandedIndicators}
            toggleIndicatorMethod={toggleIndicatorMethod}
            indicatorGroups={indicatorGroups}
            indicators={indicators}
            expandedGroups={expandedGroups}
            setExpandedGroups={setExpandedGroups}
            selectedGroupFilter={selectedGroupFilter}
            setGroupSelectorVisible={setGroupSelectorVisible}
            indicatorSearchText={indicatorSearchText}
            getFilteredIndicators={getFilteredIndicators}
            getIndicatorInfo={getIndicatorInfo}
            getIndicatorMethodInfo={getIndicatorMethodInfo}
            toggleIndicator={toggleIndicator}
            selectedIndicatorDates={selectedIndicatorDates}
            setSelectedIndicatorDates={setSelectedIndicatorDates}
            checkedIndicators={checkedIndicators}
            setCheckedIndicators={setCheckedIndicators}
            handleIndicatorDateChange={handleIndicatorDateChange}
            toggleCheckedIndicator={toggleCheckedIndicator}
            handleSendToLaboratory={handleSendToLaboratory}
            indicatorLaboratoryMap={indicatorLaboratoryMap}
            setIndicatorLaboratoryMap={setIndicatorLaboratoryMap}
            expandedLabGroups={expandedLabGroups}
            setExpandedLabGroups={setExpandedLabGroups}
            currentSampleSpecimenTypeId={currentSampleSpecimenTypeId}
            currentSampleSpecimenTypeName={currentSampleSpecimenTypeName}
            specimenTypeIndicatorIds={specimenTypeIndicatorIds}
            specimenTypeFilterActive={specimenTypeFilterActive}
            setSpecimenTypeFilterActive={setSpecimenTypeFilterActive}
            specimenTypesWithIndicators={specimenTypesWithIndicators}
            indicatorToSpecimenTypesMap={indicatorToSpecimenTypesMap}
            specimenTypes={specimenTypes}
            sampleTypeCategories={sampleTypeCategories}
            setIndicatorSearchText={setIndicatorSearchText}
            customPrices={customPrices}
            isRequestCompleted={currentStatus === TestRequestStatus.Completed}
            testRequestId={id}
            contractNumber={form.getFieldValue("contractNumber")}
            onQuickIndicatorCreated={registerQuickCreatedIndicator}
            onPriceChange={(key, price) =>
              setCustomPrices((prev) => ({ ...prev, [key]: price }))
            }
            customIndicatorNames={customIndicatorNames}
            getMasterIndicator={getMasterIndicator}
            canEditIndicatorName={canEditIndicatorName}
            onIndicatorNameChange={handleIndicatorNameChange}
          />

          {/* Laboratory Selection Modal */}
          <LaboratorySelectionModal
            visible={laboratoryModalVisible}
            onCancel={() => setLaboratoryModalVisible(false)}
            laboratories={laboratories}
            selectedLaboratoryId={selectedLaboratoryId}
            setSelectedLaboratoryId={setSelectedLaboratoryId}
            laboratoryRequestDate={laboratoryRequestDate}
            setLaboratoryRequestDate={setLaboratoryRequestDate}
            indicatorsToSend={indicatorsToSend}
            getIndicatorMethodInfo={getIndicatorMethodInfo}
            handleConfirmSendToLaboratory={handleConfirmSendToLaboratory}
            customIndicatorNames={customIndicatorNames}
            currentSampleKey={currentSampleKey}
          />
        </Spin>

        <div className="form-section trf-footer">
          <Button
            size="large"
            onClick={() => navigate(PATH_ROUTES.testRequests.index)}
          >
            Hủy
          </Button>
          <Button size="large" onClick={handlePreviewForm} loading={loading}>
            Xem phiếu
          </Button>
          <Button
            size="large"
            type="primary"
            onClick={() => form.submit()}
            loading={loading}
          >
            {isEditMode ? "Cập nhật" : "Tạo yêu cầu"}
          </Button>
        </div>
      </div>
    </>
  );
};

export default TestRequestForm;
