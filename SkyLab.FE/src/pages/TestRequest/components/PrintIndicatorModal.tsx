import React, { useState, useEffect, useMemo } from "react";
import {
  Modal,
  Table,
  Button,
  Space,
  Typography,
  message,
  Spin,
  Checkbox,
  Radio,
  List,
  Select,
  Row,
  Col,
  Collapse,
  Card,
  Tag,
} from "antd";
import {
  PrinterOutlined,
  FilePdfOutlined,
  FolderOpenOutlined,
} from "../../../components/common/Icon";
import type { ColumnsType } from "antd/es/table";
import {
  QualityManagementIndicatorDto,
  QualityIndicatorApprovalStatus,
} from "../../../types/qualityManagement";
import { ResultLanguage } from "../../../types/testRequest";
import {
  testRequestService,
  TemplateDto,
  PrintResultItem,
} from "../../../services/testRequestService";
import { qualityManagementService } from "../../../services/qualityManagementService";
import { API_BASE_URL } from "../../../services/api";
import userService, { UserLookupDto } from "../../../services/userService";
import { IndicatorName, PrintCopyCountAlert } from "../../../components/common";
import RichTextEditor from "../../../components/common/RichTextEditor";
import { evaluatePassFail, stripHtmlTags } from "../../../utils/formatters";

const { Text } = Typography;

export interface PrintIndicatorModalProps {
  visible: boolean;
  testRequestId: string;
  /** Field "Số bản" từ TestRequest - dùng cho cảnh báo số bản in */
  resultCopyCount?: string;
  resultLanguage?: ResultLanguage;
  conformityDeclaration?: string;
  otherRequirements?: string;
  separatePassedResults?: boolean;
  onCancel: () => void;
  onSuccess?: () => void;
}

// Dòng hiển thị: chỉ tiêu thường / chỉ tiêu phụ / dòng cha dựng từ các chỉ tiêu phụ
// (API chỉ trả chỉ tiêu đã duyệt nên không có dòng cha → dựng từ parentIndicatorId/parentIndicatorName)
interface PrintRow extends QualityManagementIndicatorDto {
  _isParentWithChildren: boolean;
  _isSubIndicator: boolean;
  _isLastSubIndicator: boolean;
  _rowKey: string;
}

// Đơn vị chọn để in: 1 chỉ tiêu cha (gồm các chỉ tiêu phụ) hoặc 1 chỉ tiêu thường.
// key = rowKey của dòng có checkbox; ids = id gửi API (không có id dòng cha).
interface PrintUnit {
  key: string;
  ids: string[];
}

// Group indicators by sample within a lab
interface SampleGroup {
  sampleId: string;
  sampleCode: string;
  sampleName: string;
  indicators: QualityManagementIndicatorDto[];
  rows: PrintRow[];
  units: PrintUnit[];
}

// Group indicators by laboratory, then by sample
interface LabGroup {
  laboratoryId: string;
  laboratoryName: string;
  sampleGroups: SampleGroup[];
  units: PrintUnit[];
  allIndicatorIds: string[];
}

// Dựng dòng cha + chỉ tiêu phụ (gom theo chỉ tiêu cha + phương pháp, trong 1 mẫu), giữ thứ tự gốc
const buildRowsAndUnits = (
  sampleId: string,
  indicators: QualityManagementIndicatorDto[],
): { rows: PrintRow[]; units: PrintUnit[] } => {
  const groupKeyOf = (ind: QualityManagementIndicatorDto) =>
    `parent:${sampleId}:${ind.parentIndicatorId}:${ind.methodId || "no-method"}`;

  const subsByGroup: Record<string, QualityManagementIndicatorDto[]> = {};
  indicators.forEach((ind) => {
    if (!ind.parentIndicatorId) return;
    const key = groupKeyOf(ind);
    (subsByGroup[key] ||= []).push(ind);
  });

  const rows: PrintRow[] = [];
  const units: PrintUnit[] = [];
  const emittedGroups = new Set<string>();

  indicators.forEach((ind) => {
    if (!ind.parentIndicatorId) {
      rows.push({
        ...ind,
        _isParentWithChildren: false,
        _isSubIndicator: false,
        _isLastSubIndicator: false,
        _rowKey: ind.id,
      });
      units.push({ key: ind.id, ids: [ind.id] });
      return;
    }

    const key = groupKeyOf(ind);
    if (emittedGroups.has(key)) return;
    emittedGroups.add(key);

    const children = subsByGroup[key];
    rows.push({
      ...children[0],
      id: key,
      indicatorName: ind.parentIndicatorName || "-",
      indicatorFormattedName: ind.parentIndicatorFormattedName,
      _isParentWithChildren: true,
      _isSubIndicator: false,
      _isLastSubIndicator: false,
      _rowKey: key,
    });
    children.forEach((child, idx) => {
      rows.push({
        ...child,
        _isParentWithChildren: false,
        _isSubIndicator: true,
        _isLastSubIndicator: idx === children.length - 1,
        _rowKey: child.id,
      });
    });
    units.push({ key, ids: children.map((c) => c.id) });
  });

  return { rows, units };
};

const isUnitSelected = (unit: PrintUnit, selectedIds: Set<string>) =>
  unit.ids.every((id) => selectedIds.has(id));

const PrintIndicatorModal: React.FC<PrintIndicatorModalProps> = ({
  visible,
  testRequestId,
  resultCopyCount,
  resultLanguage,
  conformityDeclaration,
  otherRequirements,
  separatePassedResults,
  onCancel,
  onSuccess,
}) => {
  const [selectedIndicatorIds, setSelectedIndicatorIds] = useState<string[]>(
    [],
  );
  const [selectedTemplates, setSelectedTemplates] = useState<string[]>([]);
  const [loading, setLoading] = useState(false);
  const [loadingIndicators, setLoadingIndicators] = useState(false);
  const [note, setNote] = useState<string>("");
  const [templates, setTemplates] = useState<TemplateDto[]>([]);
  const [loadingTemplates, setLoadingTemplates] = useState(false);
  const [indicators, setIndicators] = useState<QualityManagementIndicatorDto[]>(
    [],
  );
  const [generatedResults, setGeneratedResults] = useState<PrintResultItem[]>(
    [],
  );
  const [showResults, setShowResults] = useState(false);
  // Mã phiên bản báo cáo vừa tạo (mỗi lần In kết quả = 1 phiên bản mới)
  const [generatedVersionCode, setGeneratedVersionCode] = useState<string>();
  const [vicePresidents, setVicePresidents] = useState<UserLookupDto[]>([]);
  const [selectedVicePresidentId, setSelectedVicePresidentId] = useState<
    string | undefined
  >(undefined);
  const [loadingVicePresidents, setLoadingVicePresidents] = useState(false);

  // Get only approved indicators - must be defined before useEffects that use it
  const approvedIndicators = useMemo(
    () =>
      indicators.filter(
        (ind) => ind.approvalStatus === QualityIndicatorApprovalStatus.Approved,
      ),
    [indicators],
  );

  // Track previously selected IDs to detect new selections
  const prevSelectedIdsRef = React.useRef<string[]>([]);

  // Load indicators when modal opens
  useEffect(() => {
    if (visible && testRequestId) {
      loadIndicators();
      loadTemplates();
      loadVicePresidents();
    }
  }, [visible, testRequestId]);

  // Reset state when modal opens
  useEffect(() => {
    if (visible) {
      setSelectedIndicatorIds([]);
      setSelectedTemplates([]);
      setNote("");
      setGeneratedResults([]);
      setShowResults(false);
      setSelectedVicePresidentId(undefined);
      prevSelectedIdsRef.current = []; // Reset ref
    }
  }, [visible]);

  // Auto-append notes when new indicators are selected
  useEffect(() => {
    const prevIds = prevSelectedIdsRef.current;
    const newlySelectedIds = selectedIndicatorIds.filter(
      (id) => !prevIds.includes(id),
    );

    if (newlySelectedIds.length > 0) {
      // Get newly selected indicators
      const newIndicators = approvedIndicators.filter((ind) =>
        newlySelectedIds.includes(ind.id),
      );

      // Collect unique master data notes and free text notes
      // Note content is HTML (rich text) - use plain text for deduplication
      const existingPlainText = stripHtmlTags(note);
      const newHtmlParts: string[] = [];

      // First, collect all master data notes (deduplicated by plain text)
      const addedMasterNotes = new Set<string>();
      newIndicators.forEach((ind) => {
        if (ind.masterDataNotes && ind.masterDataNotes.length > 0) {
          ind.masterDataNotes.forEach((masterNote) => {
            if (masterNote) {
              const plainNote = stripHtmlTags(masterNote);
              if (
                plainNote &&
                !addedMasterNotes.has(plainNote) &&
                !existingPlainText.includes(plainNote)
              ) {
                addedMasterNotes.add(plainNote);
                newHtmlParts.push(masterNote);
              }
            }
          });
        }
      });

      // Then collect free text notes (deduplicated)
      // Keep original HTML from freeTextNote
      const addedFreeTexts = new Set<string>();
      newIndicators.forEach((ind) => {
        if (ind.freeTextNote && ind.freeTextNote.trim()) {
          const plainFreeText = stripHtmlTags(ind.freeTextNote);
          if (
            plainFreeText &&
            !addedFreeTexts.has(plainFreeText) &&
            !existingPlainText.includes(plainFreeText)
          ) {
            addedFreeTexts.add(plainFreeText);
            newHtmlParts.push(ind.freeTextNote);
          }
        }
      });

      // Append new notes as HTML
      if (newHtmlParts.length > 0) {
        setNote((prev) => {
          const trimmedPrev = stripHtmlTags(prev);
          if (trimmedPrev) {
            return prev + newHtmlParts.join("");
          }
          return newHtmlParts.join("");
        });
      }
    }

    // Update ref for next comparison
    prevSelectedIdsRef.current = selectedIndicatorIds;
  }, [selectedIndicatorIds, approvedIndicators]);

  const loadIndicators = async () => {
    setLoadingIndicators(true);
    try {
      const result =
        await testRequestService.getApprovedIndicators(testRequestId);
      setIndicators(result);
    } catch (error) {
      console.error("Error loading indicators:", error);
      message.error("Không thể tải danh sách chỉ tiêu");
    } finally {
      setLoadingIndicators(false);
    }
  };

  const loadTemplates = async () => {
    setLoadingTemplates(true);
    try {
      const result = await qualityManagementService.getTemplates();
      setTemplates(result);
      // Set BM01 as default selected template (first one usually)
      if (result.length > 0) {
        // Find BM01 or use first template
        const bm01 = result.find((t) => t.name.includes("BM01"));
        setSelectedTemplates([bm01?.name || result[0].name]);
      }
    } catch (error) {
      console.error("Error loading templates:", error);
    } finally {
      setLoadingTemplates(false);
    }
  };

  const loadVicePresidents = async () => {
    setLoadingVicePresidents(true);
    try {
      const result = await userService.getVicePresidents();
      setVicePresidents(result);
    } catch (error) {
      console.error("Error loading vice presidents:", error);
    } finally {
      setLoadingVicePresidents(false);
    }
  };

  // Group indicators by laboratory, then by sample
  const labGroups: LabGroup[] = useMemo(() => {
    const groups: Record<
      string,
      {
        lab: Omit<LabGroup, "sampleGroups" | "units" | "allIndicatorIds">;
        samples: Record<string, Omit<SampleGroup, "rows" | "units">>;
      }
    > = {};

    approvedIndicators.forEach((indicator) => {
      const labId = indicator.laboratoryId || "unknown";
      const labName = indicator.laboratoryName || "Không xác định";
      const sampleId = indicator.sampleId || "unknown";

      if (!groups[labId]) {
        groups[labId] = {
          lab: { laboratoryId: labId, laboratoryName: labName },
          samples: {},
        };
      }

      if (!groups[labId].samples[sampleId]) {
        groups[labId].samples[sampleId] = {
          sampleId,
          sampleCode: indicator.sampleCode || "",
          sampleName: indicator.sampleName || "",
          indicators: [],
        };
      }

      groups[labId].samples[sampleId].indicators.push(indicator);
    });

    return Object.values(groups).map(({ lab, samples }) => {
      const sampleGroups: SampleGroup[] = Object.values(samples).map((s) => ({
        ...s,
        ...buildRowsAndUnits(s.sampleId, s.indicators),
      }));
      const units = sampleGroups.flatMap((s) => s.units);
      const allIndicatorIds = units.flatMap((u) => u.ids);
      return { ...lab, sampleGroups, units, allIndicatorIds };
    });
  }, [approvedIndicators]);

  const selectedIdSet = useMemo(
    () => new Set(selectedIndicatorIds),
    [selectedIndicatorIds],
  );

  // Số chỉ tiêu đã chọn - đếm theo chỉ tiêu cha (cha có N con = 1)
  const selectedUnitCount = useMemo(
    () =>
      labGroups.reduce(
        (sum, lg) =>
          sum + lg.units.filter((u) => isUnitSelected(u, selectedIdSet)).length,
        0,
      ),
    [labGroups, selectedIdSet],
  );

  // Function to open all tabs - triggered by user click
  const handleOpenAllTabs = () => {
    let blockedCount = 0;

    // Try to open all PDFs
    generatedResults.forEach((item) => {
      const pdfUrl = `${API_BASE_URL}/api/v1/result-forms/view/${encodeURIComponent(
        item.fileName,
      )}`;
      const newWindow = window.open(pdfUrl, "_blank");

      // Check if popup was blocked
      if (
        !newWindow ||
        newWindow.closed ||
        typeof newWindow.closed === "undefined"
      ) {
        blockedCount++;
      }
    });

    // If some popups were blocked, show instruction
    if (blockedCount > 0) {
      Modal.warning({
        title: "Trình duyệt đã chặn popup",
        content: (
          <div>
            <p>Trình duyệt đã chặn {blockedCount} cửa sổ popup.</p>
            <p>Để mở tất cả file PDF, vui lòng:</p>
            <ol>
              <li>
                Click vào biểu tượng popup bị chặn trên thanh địa chỉ (thường ở
                góc phải)
              </li>
              <li>Chọn "Luôn cho phép popup từ trang này"</li>
              <li>Sau đó click lại nút "Mở toàn bộ"</li>
            </ol>
            <p>Hoặc bạn có thể click từng nút "Xem PDF" bên dưới.</p>
          </div>
        ),
        okText: "Đã hiểu",
      });
    }
  };

  const handlePrint = async () => {
    if (selectedIndicatorIds.length === 0) {
      message.warning("Vui lòng chọn ít nhất một chỉ tiêu để in");
      return;
    }

    if (selectedTemplates.length === 0) {
      message.warning("Vui lòng chọn ít nhất một biểu mẫu");
      return;
    }

    setLoading(true);

    try {
      // Call API to generate PDFs
      const result = await testRequestService.printMultiSingleResult(
        testRequestId,
        selectedIndicatorIds,
        selectedTemplates,
        note || undefined,
        selectedVicePresidentId,
      );

      message.success(`Đã tạo ${result.results.length} phiếu kết quả${result.versionCode ? ` — phiên bản ${result.versionCode}` : ""}`);
      setGeneratedVersionCode(result.versionCode);

      // Store results and show results view
      setGeneratedResults(result.results);
      setShowResults(true);
    } catch (error: any) {
      console.error("Error printing:", error);
      message.error(
        error?.response?.data?.error?.message || "Không thể in kết quả",
      );
    } finally {
      setLoading(false);
    }
  };

  const handleCloseResults = () => {
    setShowResults(false);
    setGeneratedResults([]);
    setSelectedIndicatorIds([]);
    setNote("");
    onCancel();
    onSuccess?.();
  };

  const handleCancel = () => {
    setSelectedIndicatorIds([]);
    setSelectedTemplates([]);
    setNote("");
    setIndicators([]);
    setGeneratedResults([]);
    setShowResults(false);
    setSelectedVicePresidentId(undefined);
    onCancel();
  };

  const columns: ColumnsType<PrintRow> = [
    {
      title: "Tên chỉ tiêu",
      dataIndex: "indicatorName",
      key: "indicatorName",
      ellipsis: true,
      render: (_: any, record: PrintRow) => {
        // Tree line for sub-indicators
        const classNames = ["print-indicator-name-wrapper"];
        if (record._isSubIndicator) {
          classNames.push("has-tree-line");
          if (record._isLastSubIndicator) classNames.push("is-last-sub");
        }
        return (
          <div
            className={classNames.join(" ")}
            style={{
              paddingLeft: record._isSubIndicator ? 24 : 0,
              position: "relative",
            }}
          >
            <IndicatorName
              name={record.indicatorName || ""}
              formattedName={record.indicatorFormattedName}
            />
          </div>
        );
      },
    },
    {
      title: "Phương pháp",
      dataIndex: "methodName",
      key: "methodName",
      ellipsis: true,
      render: (_: any, record: PrintRow) => (
        <IndicatorName
          name={record.methodName || ""}
          formattedName={record.methodFormattedName}
        />
      ),
    },
    {
      title: "ĐVT",
      dataIndex: "unit",
      key: "unit",
      width: 70,
      render: (text: string, record: PrintRow) => {
        if (record._isParentWithChildren) return "-";
        return text ? <IndicatorName name={text} /> : "-";
      },
    },
    {
      title: "Kết quả",
      dataIndex: "result",
      key: "result",
      width: 100,
      render: (text: string, record: PrintRow) => {
        if (record._isParentWithChildren) return "-";
        return <Text strong>{text || "-"}</Text>;
      },
    },
    {
      title: "Giới hạn",
      key: "limit",
      width: 100,
      render: (_: any, record: PrintRow) => {
        if (record._isParentWithChildren) return "-";
        if (record.comparisonOperator && record.allowedLimit) {
          return (
            <Text>
              {record.comparisonOperator} {record.allowedLimit}
            </Text>
          );
        }
        return "-";
      },
    },
    {
      title: "Tiêu chuẩn",
      dataIndex: "standardName",
      key: "standardName",
      width: 120,
      ellipsis: true,
      render: (text: string, record: PrintRow) => {
        if (record._isParentWithChildren) return "-";
        return text || "-";
      },
    },
    {
      title: "Kết luận",
      key: "conclusion",
      width: 100,
      render: (_: any, record: PrintRow) => {
        if (record._isParentWithChildren) return "-";
        const passFailStatus = evaluatePassFail(
          record.result,
          record.comparisonOperator,
          record.allowedLimit,
        );

        if (passFailStatus === "pass") {
          return (
            <Text strong style={{ color: "#52c41a" }}>
              Đạt
            </Text>
          );
        } else if (passFailStatus === "fail") {
          return (
            <Text strong style={{ color: "#ff4d4f" }}>
              Không đạt
            </Text>
          );
        }
        return "-";
      },
    },
  ];

  // Render results view when PDFs are generated
  if (showResults) {
    return (
      <Modal
        title={
          <span>
            <FilePdfOutlined style={{ marginRight: 8 }} />
            Kết quả đã tạo ({generatedResults.length} file)
            {generatedVersionCode && <Tag color="blue" style={{ marginLeft: 8 }}>{generatedVersionCode}</Tag>}
          </span>
        }
        open={visible}
        onCancel={handleCloseResults}
        width={600}
        centered
        footer={
          <Space>
            <Button onClick={handleCloseResults}>Đóng</Button>
            {generatedResults.length > 0 && (
              <Button
                type="primary"
                icon={<FolderOpenOutlined />}
                onClick={handleOpenAllTabs}
              >
                Mở toàn bộ ({generatedResults.length} file)
              </Button>
            )}
          </Space>
        }
      >
        <div style={{ marginBottom: 16 }}>
          <Text type="secondary">
            Click "Mở toàn bộ" để mở tất cả file PDF, hoặc click từng file bên
            dưới.
          </Text>
        </div>
        <PrintCopyCountAlert
          resultCopyCount={resultCopyCount}
          resultLanguage={resultLanguage}
          conformityDeclaration={conformityDeclaration}
          otherRequirements={otherRequirements}
          separatePassedResults={separatePassedResults}
        />
        <div style={{ maxHeight: "calc(100vh - 350px)", overflowY: "auto" }}>
          <List
            dataSource={generatedResults}
            renderItem={(item, index) => (
              <List.Item
                actions={[
                  <Button
                    type="link"
                    icon={<FilePdfOutlined />}
                    onClick={() => {
                      const pdfUrl = `${API_BASE_URL}/api/v1/result-forms/view/${encodeURIComponent(
                        item.fileName,
                      )}`;
                      window.open(pdfUrl, "_blank");
                    }}
                  >
                    Xem PDF
                  </Button>,
                ]}
              >
                <List.Item.Meta
                  avatar={
                    <FilePdfOutlined
                      style={{ fontSize: 24, color: "#f5222d" }}
                    />
                  }
                  title={`File ${index + 1}: ${item.laboratoryName || "PDF"}${
                    item.sampleCode ? ` - ${item.sampleCode}` : ""
                  }`}
                  description={`Template: ${item.templateName || "BM01"}`}
                />
              </List.Item>
            )}
          />
        </div>
      </Modal>
    );
  }

  return (
    <Modal
      title={
        <span>
          <PrinterOutlined style={{ marginRight: 8 }} />
          In kết quả
        </span>
      }
      open={visible}
      onCancel={handleCancel}
      width={1200}
      centered
      className="testrequest-print-modal"
      styles={{
        body: {
          maxHeight: "calc(100vh - 200px)",
          overflowY: "auto",
          overflowX: "hidden",
        },
      }}
      footer={
        <Space>
          <Button onClick={handleCancel}>Hủy</Button>
          <Button
            type="primary"
            icon={<PrinterOutlined />}
            onClick={handlePrint}
            loading={loading}
            disabled={
              selectedIndicatorIds.length === 0 ||
              loadingIndicators ||
              selectedTemplates.length === 0
            }
          >
            In ({selectedUnitCount} chỉ tiêu)
          </Button>
        </Space>
      }
    >
      {loadingIndicators || loadingTemplates ? (
        <div style={{ textAlign: "center", padding: 40 }}>
          <Spin tip="Đang tải dữ liệu..." />
        </div>
      ) : approvedIndicators.length === 0 ? (
        <div style={{ textAlign: "center", padding: 40 }}>
          <Text type="secondary">Không có mẫu nào được QLKT duyệt hết chỉ tiêu để in kết quả</Text>
        </div>
      ) : (
        <Row gutter={24}>
          {/* Left column - Indicators grouped by Lab > Sample */}
          <Col span={16} style={{ overflow: "hidden" }}>
            <style>
              {`
                /* Tree line cho chỉ tiêu phụ trong modal In KQ */
                .testrequest-print-modal .print-indicator-name-wrapper {
                  position: relative;
                }
                .testrequest-print-modal .print-indicator-name-wrapper.has-tree-line::before {
                  content: '';
                  position: absolute;
                  left: 0;
                  top: -100%;
                  bottom: -100%;
                  width: 1px;
                  background-color: #d9d9d9;
                }
                .testrequest-print-modal .print-indicator-name-wrapper.has-tree-line::after {
                  content: '';
                  position: absolute;
                  left: 0;
                  top: 50%;
                  width: 16px;
                  height: 1px;
                  background-color: #d9d9d9;
                }
                .testrequest-print-modal .print-indicator-name-wrapper.has-tree-line.is-last-sub::before {
                  bottom: 50%;
                }
                .testrequest-print-modal .print-parent-row > td {
                  background-color: #f5f5f5 !important;
                  font-weight: 500;
                }
                .testrequest-print-modal .print-sub-row > td {
                  background-color: #fafafa !important;
                }
              `}
            </style>
            <div
              style={{
                maxHeight: "calc(100vh - 280px)",
                overflowY: "auto",
                overflowX: "hidden",
              }}
            >
              <Collapse
                defaultActiveKey={labGroups.map((lg) => lg.laboratoryId)}
                expandIconPosition="end"
                className="testrequest-print-lab-collapse"
                style={{ background: "transparent", border: "none" }}
                items={labGroups.map((labGroup, labIndex) => {
                  const selectedInLab = labGroup.units.filter((u) =>
                    isUnitSelected(u, selectedIdSet),
                  ).length;
                  const allLabSelected =
                    selectedInLab === labGroup.units.length;
                  const someLabSelected = selectedInLab > 0 && !allLabSelected;
                  const isLastLab = labIndex === labGroups.length - 1;

                  return {
                    key: labGroup.laboratoryId,
                    label: (
                      <div
                        style={{
                          display: "flex",
                          alignItems: "center",
                          gap: 8,
                        }}
                        onClick={(e) => e.stopPropagation()}
                      >
                        <Checkbox
                          checked={allLabSelected}
                          indeterminate={someLabSelected}
                          onChange={(e) => {
                            e.stopPropagation();
                            if (e.target.checked) {
                              setSelectedIndicatorIds([
                                ...new Set([
                                  ...selectedIndicatorIds,
                                  ...labGroup.allIndicatorIds,
                                ]),
                              ]);
                            } else {
                              setSelectedIndicatorIds(
                                selectedIndicatorIds.filter(
                                  (id) =>
                                    !labGroup.allIndicatorIds.includes(id),
                                ),
                              );
                            }
                          }}
                        />
                        <Text strong style={{ fontSize: 14, color: "#0958d9" }}>
                          {labGroup.laboratoryName}
                        </Text>
                        <Text type="secondary" style={{ fontSize: 12 }}>
                          ({selectedInLab}/{labGroup.units.length} chỉ tiêu)
                        </Text>
                      </div>
                    ),
                    style: {
                      marginBottom: isLastLab ? 0 : 8,
                      background: "#F0F5FF",
                      borderRadius: 8,
                      border: "1px solid var(--ant-color-border)",
                    },
                    children: (
                      <div style={{ margin: "-16px" }}>
                        <Collapse
                          defaultActiveKey={labGroup.sampleGroups.map(
                            (sg) => sg.sampleId,
                          )}
                          expandIconPosition="end"
                          style={{ background: "transparent", border: "none" }}
                          items={labGroup.sampleGroups.map(
                            (sampleGroup, sampleIndex) => {
                              const sampleIndicatorIds = sampleGroup.units.flatMap(
                                (u) => u.ids,
                              );
                              const unitKeySet = new Set(
                                sampleGroup.units.map((u) => u.key),
                              );
                              const selectedInSample = sampleGroup.units.filter(
                                (u) => isUnitSelected(u, selectedIdSet),
                              ).length;
                              const allSampleSelected =
                                selectedInSample === sampleGroup.units.length;
                              const someSampleSelected =
                                selectedInSample > 0 && !allSampleSelected;
                              const isLastSample =
                                sampleIndex ===
                                labGroup.sampleGroups.length - 1;

                              return {
                                key: sampleGroup.sampleId,
                                label: (
                                  <div
                                    style={{
                                      display: "flex",
                                      alignItems: "center",
                                      gap: 8,
                                      flex: 1,
                                    }}
                                    onClick={(e) => e.stopPropagation()}
                                  >
                                    <Checkbox
                                      checked={allSampleSelected}
                                      indeterminate={someSampleSelected}
                                      onChange={(e) => {
                                        e.stopPropagation();
                                        if (e.target.checked) {
                                          setSelectedIndicatorIds([
                                            ...new Set([
                                              ...selectedIndicatorIds,
                                              ...sampleIndicatorIds,
                                            ]),
                                          ]);
                                        } else {
                                          setSelectedIndicatorIds(
                                            selectedIndicatorIds.filter(
                                              (id) =>
                                                !sampleIndicatorIds.includes(
                                                  id,
                                                ),
                                            ),
                                          );
                                        }
                                      }}
                                    />
                                    <Text style={{ fontSize: 13 }}>
                                      {sampleGroup.sampleCode}
                                    </Text>
                                    {sampleGroup.sampleName && (
                                      <Text
                                        type="secondary"
                                        style={{ fontSize: 12 }}
                                      >
                                        - {sampleGroup.sampleName}
                                      </Text>
                                    )}
                                    <Text
                                      type="secondary"
                                      style={{
                                        fontSize: 12,
                                        marginLeft: "auto",
                                        marginRight: 8,
                                      }}
                                    >
                                      {selectedInSample}/
                                      {sampleGroup.units.length}
                                    </Text>
                                  </div>
                                ),
                                style: {
                                  marginBottom: 0,
                                  background: "none",
                                  borderRadius: isLastSample
                                    ? "0 0 8px 8px"
                                    : 0,
                                  border: "none",
                                  borderTop:
                                    sampleIndex > 0
                                      ? "1px solid #e8e8e8"
                                      : "none",
                                },
                                children: (
                                  <Card
                                    size="small"
                                    style={{
                                      borderRadius: 8,
                                      overflow: "hidden",
                                      boxShadow: "none",
                                    }}
                                    bodyStyle={{ padding: 0 }}
                                  >
                                    <Table
                                      dataSource={sampleGroup.rows}
                                      columns={columns}
                                      rowKey="_rowKey"
                                      size="small"
                                      pagination={false}
                                      scroll={{ x: "max-content" }}
                                      bordered
                                      style={{ maxWidth: "100%" }}
                                      rowClassName={(record: PrintRow) => {
                                        if (record._isParentWithChildren) return "print-parent-row";
                                        if (record._isSubIndicator) return "print-sub-row";
                                        return "";
                                      }}
                                      rowSelection={{
                                        // Chỉ chọn ở cấp chỉ tiêu cha: tick cha = chọn hết chỉ tiêu phụ
                                        selectedRowKeys: sampleGroup.units
                                          .filter((u) =>
                                            isUnitSelected(u, selectedIdSet),
                                          )
                                          .map((u) => u.key),
                                        onChange: (keys) => {
                                          const keySet = new Set(
                                            keys as string[],
                                          );
                                          const otherIds =
                                            selectedIndicatorIds.filter(
                                              (id) =>
                                                !sampleIndicatorIds.includes(
                                                  id,
                                                ),
                                            );
                                          const pickedIds = sampleGroup.units
                                            .filter((u) => keySet.has(u.key))
                                            .flatMap((u) => u.ids);
                                          setSelectedIndicatorIds([
                                            ...otherIds,
                                            ...pickedIds,
                                          ]);
                                        },
                                        type: "checkbox",
                                        getCheckboxProps: (record: PrintRow) => ({
                                          disabled: !unitKeySet.has(record._rowKey),
                                        }),
                                        // Dòng chỉ tiêu phụ không có checkbox
                                        renderCell: (_checked, record, _index, originNode) =>
                                          unitKeySet.has(record._rowKey)
                                            ? originNode
                                            : null,
                                      }}
                                    />
                                  </Card>
                                ),
                              };
                            },
                          )}
                        />
                      </div>
                    ),
                  };
                })}
              />
            </div>
          </Col>

          {/* Right column - Options */}
          <Col span={8}>
            <div style={{ marginBottom: 24 }}>
              <Text strong style={{ display: "block", marginBottom: 12 }}>
                Template in kết quả
              </Text>
              <Radio.Group
                value={selectedTemplates[0]}
                onChange={(e) => setSelectedTemplates([e.target.value])}
                style={{ width: "100%" }}
              >
                <Space direction="vertical">
                  {templates.map((template) => (
                    <Radio key={template.name} value={template.name}>
                      {template.displayName}
                    </Radio>
                  ))}
                </Space>
              </Radio.Group>
            </div>

            {/* Vice President selection */}
            <div style={{ marginBottom: 24 }}>
              <Text strong style={{ display: "block", marginBottom: 8 }}>
                Phó Giám đốc ký (không bắt buộc)
              </Text>
              <Select
                style={{ width: "100%" }}
                placeholder="Chọn"
                allowClear
                showSearch
                optionFilterProp="label"
                loading={loadingVicePresidents}
                value={selectedVicePresidentId}
                onChange={(value) => setSelectedVicePresidentId(value)}
                options={vicePresidents.map((vp) => ({
                  value: vp.id,
                  label: vp.displayName,
                }))}
              />
              <Text type="secondary" style={{ fontSize: 12 }}>
                Nếu chọn, tên sẽ được thay thế v...
              </Text>
            </div>

            {/* Note input field */}
            <div>
              <Text strong style={{ display: "block", marginBottom: 8 }}>
                Ghi chú (không bắt buộc)
              </Text>
              <RichTextEditor
                value={note}
                onChange={(html) => setNote(html)}
                placeholder="Nhập ghi chú sẽ được đưa vào phần cuối của báo cáo..."
                showToolbar
                minHeight={100}
              />
            </div>
          </Col>
        </Row>
      )}
    </Modal>
  );
};

export default PrintIndicatorModal;
