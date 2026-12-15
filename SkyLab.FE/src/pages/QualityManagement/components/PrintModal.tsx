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
} from "antd";
import {
  PrinterOutlined,
  FileWordOutlined,
} from "../../../components/common/Icon";
import type { ColumnsType } from "antd/es/table";
import {
  QualityManagementIndicatorDto,
  QualityIndicatorApprovalStatus,
} from "../../../types/qualityManagement";
import {
  qualityManagementService,
  TemplateDto,
} from "../../../services/qualityManagementService";
import { API_BASE_URL } from "../../../services/api";
import { testRequestService } from "../../../services/testRequestService";
import userService, { UserLookupDto } from "../../../services/userService";
import { IndicatorName, PrintCopyCountAlert, EllipsisTooltip } from "../../../components/common";
import RichTextEditor from "../../../components/common/RichTextEditor";
import { evaluatePassFail, stripHtmlTags } from "../../../utils/formatters";
import { ResultLanguage } from "../../../types/testRequest";
import { noteService } from "../../../services/noteService";
import { NoteDto } from "../../../types/note";
import NotPrintableSamplesAlert from "./NotPrintableSamplesAlert";

const { Text } = Typography;

// Print result item for batch print
interface PrintResultItem {
  fileName: string;
  laboratoryId: string;
  laboratoryName: string;
  templateName: string;
  sampleCode?: string;
  sampleName?: string;
}

export interface PrintModalProps {
  visible: boolean;
  taskId: string;
  /** Id TestRequest - dùng để lấy "Số bản" cho cảnh báo số bản in */
  testRequestId?: string;
  /** Chỉ tiêu của các mẫu đã được QLCL duyệt hết (mẫu chưa duyệt hết đã bị loại ở màn cha) */
  indicators: QualityManagementIndicatorDto[];
  /** Mã các mẫu bị ẩn vì còn chỉ tiêu chưa được QLCL duyệt */
  notPrintableSampleCodes?: string[];
  onCancel: () => void;
  onSuccess?: () => void;
}

// Đơn vị chọn để in: 1 chỉ tiêu cha (gồm các chỉ tiêu phụ) hoặc 1 chỉ tiêu thường.
// key = rowKey của dòng có checkbox; ids = id gửi API (id chỉ tiêu phụ / chỉ tiêu thường, không gồm cha).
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
  rows: ProcessedIndicator[];
  units: PrintUnit[];
}

// Extended indicator with parent-child metadata for display
interface ProcessedIndicator extends QualityManagementIndicatorDto {
  _isParentWithChildren: boolean;
  _isSubIndicator: boolean;
  _isLastSubIndicator: boolean;
  _rowKey: string;
  /** Id dòng cha mà chỉ tiêu phụ được gắn vào; null với cha/chỉ tiêu thường/chỉ tiêu phụ mồ côi */
  _parentRowId: string | null;
}

// Helper: tạo composite key từ indicatorId + methodId
const makeGroupKey = (indicatorId: string, methodId: string | null | undefined) =>
  `${indicatorId}_${methodId || "no-method"}`;

// Process indicators with parent-child hierarchy
// FIX: Xử lý trường hợp có nhiều parents cùng indicatorId+methodId
const processIndicatorsWithHierarchy = (
  indicators: QualityManagementIndicatorDto[]
): ProcessedIndicator[] => {
  const result: ProcessedIndicator[] = [];

  // Separate parents and subs
  const parents = indicators.filter((ind) => !ind.parentIndicatorId);
  const subs = indicators.filter((ind) => ind.parentIndicatorId);

  // Group parents by indicatorId+methodId -> array of parents
  const parentsByKey: Record<string, QualityManagementIndicatorDto[]> = {};
  parents.forEach((p) => {
    const key = makeGroupKey(p.indicatorId, p.methodId);
    if (!parentsByKey[key]) {
      parentsByKey[key] = [];
    }
    parentsByKey[key].push(p);
  });

  // Group subs by parentIndicatorId+methodId
  const subsByKey: Record<string, QualityManagementIndicatorDto[]> = {};
  subs.forEach((s) => {
    const key = makeGroupKey(s.parentIndicatorId!, s.methodId);
    if (!subsByKey[key]) {
      subsByKey[key] = [];
    }
    subsByKey[key].push(s);
  });

  // Create sub-to-parent mapping: distribute subs evenly among parents with same key
  const subToParentMapping: Record<string, string> = {};
  const orphans: QualityManagementIndicatorDto[] = [];

  Object.entries(subsByKey).forEach(([key, subList]) => {
    const parentList = parentsByKey[key] || [];
    if (parentList.length === 0) {
      subList.forEach((sub) => {
        subToParentMapping[sub.id] = "";
        orphans.push(sub);
      });
    } else if (parentList.length === 1) {
      subList.forEach((sub) => {
        subToParentMapping[sub.id] = parentList[0].id;
      });
    } else {
      const subsPerParent = Math.ceil(subList.length / parentList.length);
      subList.forEach((sub, idx) => {
        const parentIdx = Math.floor(idx / subsPerParent);
        const safeParentIdx = Math.min(parentIdx, parentList.length - 1);
        subToParentMapping[sub.id] = parentList[safeParentIdx].id;
      });
    }
  });

  // Build result: for each parent, add it and its assigned children
  parents.forEach((parent) => {
    const children = subs.filter((sub) => subToParentMapping[sub.id] === parent.id);
    const hasChildren = children.length > 0;

    result.push({
      ...parent,
      _isParentWithChildren: hasChildren,
      _isSubIndicator: false,
      _isLastSubIndicator: false,
      _rowKey: parent.id,
      _parentRowId: null,
    });

    children.forEach((child, idx) => {
      result.push({
        ...child,
        _isParentWithChildren: false,
        _isSubIndicator: true,
        _isLastSubIndicator: idx === children.length - 1,
        _rowKey: child.id, // Use actual id for selection to work with API
        _parentRowId: parent.id,
      });
    });
  });

  // Add orphans
  orphans.forEach((ind) => {
    if (!result.some((r) => r.id === ind.id)) {
      result.push({
        ...ind,
        _isParentWithChildren: false,
        _isSubIndicator: true,
        _isLastSubIndicator: true,
        _rowKey: ind.id, // Use actual id for selection to work with API
        _parentRowId: null,
      });
    }
  });

  return result;
};

// Chỉ chọn ở cấp chỉ tiêu cha: cha có con → 1 unit gồm các con đã duyệt; chỉ tiêu thường / phụ mồ côi → unit của chính nó.
const buildPrintUnits = (
  rows: ProcessedIndicator[],
  approvedIds: Set<string>,
): PrintUnit[] => {
  const units: PrintUnit[] = [];
  rows.forEach((row) => {
    if (row._isParentWithChildren) {
      const ids = rows
        .filter((r) => r._parentRowId === row.id && approvedIds.has(r.id))
        .map((r) => r.id);
      if (ids.length > 0) units.push({ key: row._rowKey, ids });
    } else if (!row._parentRowId && approvedIds.has(row.id)) {
      units.push({ key: row._rowKey, ids: [row.id] });
    }
  });
  return units;
};

const isUnitSelected = (unit: PrintUnit, selectedIds: Set<string>) =>
  unit.ids.every((id) => selectedIds.has(id));

// Group indicators by laboratory, then by sample
interface LabGroup {
  laboratoryId: string;
  laboratoryName: string;
  sampleGroups: SampleGroup[];
  units: PrintUnit[];
  allIndicatorIds: string[];
}

const PrintModal: React.FC<PrintModalProps> = ({
  visible,
  taskId,
  testRequestId,
  indicators,
  notPrintableSampleCodes,
  onCancel,
  onSuccess,
}) => {
  const [selectedIndicatorIds, setSelectedIndicatorIds] = useState<string[]>(
    [],
  );
  const [selectedTemplates, setSelectedTemplates] = useState<string[]>([]);
  const [loading, setLoading] = useState(false);
  const [note, setNote] = useState<string>("");
  const [templates, setTemplates] = useState<TemplateDto[]>([]);
  const [loadingTemplates, setLoadingTemplates] = useState(false);
  const [generatedResults, setGeneratedResults] = useState<PrintResultItem[]>(
    [],
  );
  const [showResults, setShowResults] = useState(false);
  const [viewedFiles, setViewedFiles] = useState<Set<string>>(new Set());
  const [vicePresidents, setVicePresidents] = useState<UserLookupDto[]>([]);
  const [selectedVicePresidentId, setSelectedVicePresidentId] = useState<
    string | undefined
  >(undefined);
  const [loadingVicePresidents, setLoadingVicePresidents] = useState(false);
  const [resultRequirement, setResultRequirement] = useState<{
    resultCopyCount?: string;
    resultLanguage?: ResultLanguage;
    conformityDeclaration?: string;
    otherRequirements?: string;
    separatePassedResults?: boolean;
  }>({});
  const [masterNotes, setMasterNotes] = useState<NoteDto[]>([]);
  const [selectedMasterNoteIds, setSelectedMasterNoteIds] = useState<Set<string>>(new Set());

  // Get approved indicators AND their parent indicators
  // Parent indicators don't have approvalStatus but need to be shown for hierarchy
  // RULE: Chỉ hiển thị parent indicator khi TẤT CẢ sub-indicators của nó đều đã được duyệt
  const approvedIndicatorsWithParents = useMemo(() => {
    // Separate parents and sub-indicators
    const parents = indicators.filter((ind) => !ind.parentIndicatorId);
    const subs = indicators.filter((ind) => ind.parentIndicatorId);
    // Key phải kèm sampleId: nhiều mẫu cùng chỉ tiêu cha → không gom chỉ tiêu phụ của mẫu khác
    const parentKeyOf = (p: QualityManagementIndicatorDto) =>
      `${p.sampleId}|${makeGroupKey(p.indicatorId, p.methodId)}`;
    const subParentKeyOf = (s: QualityManagementIndicatorDto) =>
      `${s.sampleId}|${makeGroupKey(s.parentIndicatorId!, s.methodId)}`;

    // Group sub-indicators by parentKey (sampleId + parentIndicatorId + methodId)
    const subsByParentKey: Record<string, QualityManagementIndicatorDto[]> = {};
    subs.forEach((sub) => {
      const parentKey = subParentKeyOf(sub);
      if (!subsByParentKey[parentKey]) {
        subsByParentKey[parentKey] = [];
      }
      subsByParentKey[parentKey].push(sub);
    });

    // Find parent keys where ALL sub-indicators are approved
    const fullyApprovedParentKeys = new Set<string>();
    Object.entries(subsByParentKey).forEach(([parentKey, subList]) => {
      const allSubsApproved = subList.every(
        (sub) => sub.approvalStatus === QualityIndicatorApprovalStatus.Approved,
      );
      if (allSubsApproved) {
        fullyApprovedParentKeys.add(parentKey);
      }
    });

    // Build result:
    // 1. Include parent indicators whose ALL subs are approved
    // 2. Include sub-indicators whose parent has ALL subs approved
    // 3. Include standalone approved indicators (no parent, no children)
    const result: QualityManagementIndicatorDto[] = [];
    const addedIds = new Set<string>();

    // Add parent indicators that have ALL subs approved
    parents.forEach((parent) => {
      const parentKey = parentKeyOf(parent);
      const hasSubIndicators = subsByParentKey[parentKey]?.length > 0;

      if (hasSubIndicators) {
        // Parent has sub-indicators -> only include if ALL subs are approved
        if (fullyApprovedParentKeys.has(parentKey)) {
          result.push(parent);
          // Also add all its sub-indicators — 1 mẫu có thể có nhiều chỉ tiêu cha trùng key → mỗi sub chỉ thêm 1 lần
          subsByParentKey[parentKey].forEach((sub) => {
            if (!addedIds.has(sub.id)) {
              addedIds.add(sub.id);
              result.push(sub);
            }
          });
        }
        // If not all subs approved -> don't include parent or any subs
      } else {
        // Standalone parent (no sub-indicators) -> include if approved
        if (parent.approvalStatus === QualityIndicatorApprovalStatus.Approved) {
          result.push(parent);
        }
      }
    });

    // Add orphan sub-indicators (parent not in list) that are approved
    subs.forEach((sub) => {
      const parentKey = subParentKeyOf(sub);
      const parentExists = parents.some((p) => parentKeyOf(p) === parentKey);
      if (
        !parentExists &&
        sub.approvalStatus === QualityIndicatorApprovalStatus.Approved
      ) {
        // Check if already added
        if (!result.some((r) => r.id === sub.id)) {
          result.push(sub);
        }
      }
    });

    return result;
  }, [indicators]);

  // Get only approved indicator IDs (for selection - excludes parents with children)
  // Only includes indicators that are in approvedIndicatorsWithParents AND have approvalStatus = Approved
  const approvedIndicatorIds = useMemo(
    () =>
      approvedIndicatorsWithParents
        .filter(
          (ind) =>
            ind.approvalStatus === QualityIndicatorApprovalStatus.Approved,
        )
        .map((ind) => ind.id),
    [approvedIndicatorsWithParents],
  );

  // Group indicators by laboratory, then by sample
  const labGroups: LabGroup[] = useMemo(() => {
    const groups: Record<
      string,
      {
        lab: Omit<LabGroup, "sampleGroups" | "units" | "allIndicatorIds">;
        samples: Record<string, Omit<SampleGroup, "rows" | "units">>;
      }
    > = {};

    approvedIndicatorsWithParents.forEach((indicator) => {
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

    const approvedIdSet = new Set(approvedIndicatorIds);
    return Object.values(groups).map(({ lab, samples }) => {
      const sampleGroups: SampleGroup[] = Object.values(samples).map((s) => {
        const rows = processIndicatorsWithHierarchy(s.indicators);
        return { ...s, rows, units: buildPrintUnits(rows, approvedIdSet) };
      });
      const units = sampleGroups.flatMap((s) => s.units);
      // allIndicatorIds = id gửi API (chỉ tiêu phụ + chỉ tiêu thường đã duyệt)
      const allIndicatorIds = units.flatMap((u) => u.ids);
      return { ...lab, sampleGroups, units, allIndicatorIds };
    });
  }, [approvedIndicatorsWithParents, approvedIndicatorIds]);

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

  // Load templates when modal opens
  useEffect(() => {
    if (visible) {
      loadTemplates();
      loadVicePresidents();
      loadResultCopyCount();
      loadMasterNotes();
    }
  }, [visible]);

  // Track previously selected IDs to detect new selections
  const prevSelectedIdsRef = React.useRef<string[]>([]);

  // Reset state when modal opens
  useEffect(() => {
    if (visible) {
      setSelectedIndicatorIds([]);
      setSelectedTemplates([]);
      setNote("");
      setGeneratedResults([]);
      setShowResults(false);
      setViewedFiles(new Set());
      setSelectedVicePresidentId(undefined);
      setSelectedMasterNoteIds(new Set());
      prevSelectedIdsRef.current = []; // Reset ref
    }
  }, [visible]);

  const handleToggleMasterNote = (noteId: string) => {
    setSelectedMasterNoteIds((prev) => {
      const next = new Set(prev);
      if (next.has(noteId)) next.delete(noteId);
      else next.add(noteId);
      return next;
    });
  };

  // Auto-append notes when new indicators are selected
  useEffect(() => {
    const prevIds = prevSelectedIdsRef.current;
    const newlySelectedIds = selectedIndicatorIds.filter(
      (id) => !prevIds.includes(id),
    );

    if (newlySelectedIds.length > 0) {
      // Get newly selected indicators (use full list to get notes from approved indicators)
      const newIndicators = approvedIndicatorsWithParents.filter((ind) =>
        newlySelectedIds.includes(ind.id),
      );

      // Auto-tick master data notes matching the indicator's assigned notes
      const newMasterNoteIds = new Set<string>();
      newIndicators.forEach((ind) => {
        ind.masterDataNotes?.forEach((noteContent) => {
          if (noteContent) {
            const plainContent = stripHtmlTags(noteContent);
            const matched = masterNotes.find(
              (n) => stripHtmlTags(n.content) === plainContent,
            );
            if (matched) newMasterNoteIds.add(matched.id);
          }
        });
      });
      if (newMasterNoteIds.size > 0) {
        setSelectedMasterNoteIds((prev) => {
          const next = new Set(prev);
          newMasterNoteIds.forEach((id) => next.add(id));
          return next;
        });
      }

      // Collect free text notes
      const existingPlainText = stripHtmlTags(note);
      const newHtmlParts: string[] = [];

      // Collect free text notes (deduplicated)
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
  }, [selectedIndicatorIds, approvedIndicatorsWithParents, masterNotes]);

  const loadTemplates = async () => {
    setLoadingTemplates(true);
    try {
      const result = await qualityManagementService.getTemplates();
      setTemplates(result);
      // Set BM01 as default selected template
      if (result.length > 0) {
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

  // Lấy "Số bản" từ TestRequest để hiển thị cảnh báo số bản in
  const loadResultCopyCount = async () => {
    if (!testRequestId) return;
    try {
      const result = await testRequestService.get(testRequestId);
      setResultRequirement({
        resultCopyCount: result.resultCopyCount,
        resultLanguage: result.resultLanguage,
        conformityDeclaration: result.conformityDeclaration,
        otherRequirements: result.otherRequirements,
        separatePassedResults: result.separatePassedResults,
      });
    } catch (error) {
      console.error("Error loading test request:", error);
    }
  };

  const loadMasterNotes = async () => {
    try {
      const notes = await noteService.getActiveNotes();
      setMasterNotes(notes || []);
    } catch (error) {
      console.error("Error loading master notes:", error);
      setMasterNotes([]);
    }
  };

  // Function to open all tabs - triggered by user click (available for future use)
  const _handleOpenAllTabs = () => {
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

  // Suppress unused variable warning
  void _handleOpenAllTabs;

  // Get indicator IDs to send to API
  // NOTE: Only send approved indicator IDs (sub-indicators with results)
  // Parents are NOT approved (no results), backend should handle grouping using parentIndicatorId
  const getIndicatorIdsForPrint = (): string[] => {
    // Only return selected indicator IDs (which are already filtered to approved only)
    return [...selectedIndicatorIds];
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

    // Get indicator IDs including parents
    const indicatorIdsForPrint = getIndicatorIdsForPrint();

    // Merge checked master data notes + free text note
    const checkedNoteHtmls = masterNotes
      .filter((n) => selectedMasterNoteIds.has(n.id))
      .map((n) => {
        const c = n.content?.trim();
        if (!c) return "";
        return /<[a-z]/i.test(c) ? c : `<p>${c}</p>`;
      })
      .filter(Boolean);
    const hasEditorText = stripHtmlTags(note).trim().length > 0;
    const finalNote =
      [...checkedNoteHtmls, ...(hasEditorText ? [note] : [])].join("") ||
      undefined;

    try {
      // Call API to generate PDFs (batch processing)
      const result = await qualityManagementService.printMultiSingleResult(
        taskId,
        indicatorIdsForPrint,
        selectedTemplates,
        finalNote,
        selectedVicePresidentId,
      );

      message.success(`Đã tạo ${result.results.length} phiếu kết quả`);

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
    setGeneratedResults([]);
    setShowResults(false);
    setSelectedVicePresidentId(undefined);
    onCancel();
  };

  // Open Word editor in new tab
  const handleOpenEditor = (fileName: string) => {
    // Get the .docx file name (replace .pdf extension if any)
    const docxFileName = fileName.replace(/\.pdf$/i, ".docx");
    // Open in new tab with full screen editor
    window.open(
      `/document-editor?file=${encodeURIComponent(docxFileName)}`,
      "_blank",
    );
    // Mark file as viewed
    setViewedFiles((prev) => new Set(prev).add(fileName));
  };

  const columns: ColumnsType<ProcessedIndicator> = [
    {
      title: "Tên chỉ tiêu",
      dataIndex: "indicatorName",
      key: "indicatorName",
      ellipsis: true,
      render: (value: string, record: ProcessedIndicator) => {
        const content = value ? (
          <IndicatorName
            name={value}
            formattedName={record.indicatorFormattedName}
          />
        ) : (
          "-"
        );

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
            {content}
          </div>
        );
      },
    },
    {
      title: "Phương pháp",
      dataIndex: "methodName",
      key: "methodName",
      ellipsis: true,
      render: (_: any, record: ProcessedIndicator) => (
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
      render: (text: string, record: ProcessedIndicator) => {
        if (record._isParentWithChildren) return "-";
        return text ? <IndicatorName name={text} /> : "-";
      },
    },
    {
      title: "Kết quả",
      dataIndex: "result",
      key: "result",
      width: 100,
      render: (text: string, record: ProcessedIndicator) => {
        if (record._isParentWithChildren) return "-";
        return <Text strong>{text || "-"}</Text>;
      },
    },
    {
      title: "Giới hạn",
      key: "limit",
      width: 100,
      render: (_: any, record: ProcessedIndicator) => {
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
      render: (text: string, record: ProcessedIndicator) => {
        if (record._isParentWithChildren) return "-";
        return text || "-";
      },
    },
    {
      title: "Kết luận",
      key: "conclusion",
      width: 100,
      render: (_: any, record: ProcessedIndicator) => {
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

  // Render results view when documents are generated
  if (showResults) {
    return (
      <Modal
        title={
          <span>
            <FileWordOutlined style={{ marginRight: 8, color: "#2b579a" }} />
            Kết quả đã tạo ({generatedResults.length} file)
          </span>
        }
        open={visible}
        onCancel={handleCloseResults}
        width={700}
        centered
        footer={null}
      >
        <div style={{ marginBottom: 16 }}>
          <Text type="secondary">
            Click "Xem" để mở tài liệu trong trình soạn thảo Word.
          </Text>
        </div>
        <PrintCopyCountAlert
          {...resultRequirement}
        />
        <div style={{ maxHeight: "calc(100vh - 350px)", overflowY: "auto" }}>
          <List
            dataSource={generatedResults}
            renderItem={(item, index) => {
              const isViewed = viewedFiles.has(item.fileName);
              return (
                <List.Item
                  actions={[
                    <Button
                      type={isViewed ? "default" : "primary"}
                      icon={<FileWordOutlined />}
                      onClick={() => handleOpenEditor(item.fileName)}
                      style={
                        isViewed
                          ? { color: "#52c41a", borderColor: "#52c41a" }
                          : undefined
                      }
                    >
                      {isViewed ? "Đã xem" : "Xem"}
                    </Button>,
                  ]}
                >
                  <List.Item.Meta
                    avatar={
                      <FileWordOutlined
                        style={{
                          fontSize: 24,
                          color: isViewed ? "#52c41a" : "#2b579a",
                        }}
                      />
                    }
                    title={`File ${index + 1}: ${item.laboratoryName || "Document"}${
                      item.sampleCode ? ` - ${item.sampleCode}` : ""
                    }`}
                    description={`Template: ${item.templateName || "BM01"}`}
                  />
                </List.Item>
              );
            }}
          />
        </div>
      </Modal>
    );
  }

  return (
    <Modal
      className="quality-print-modal"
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
              loadingTemplates ||
              selectedTemplates.length === 0
            }
          >
            In ({selectedUnitCount} chỉ tiêu)
          </Button>
        </Space>
      }
    >
      {!loadingTemplates && (
        <NotPrintableSamplesAlert sampleCodes={notPrintableSampleCodes} />
      )}
      {loadingTemplates ? (
        <div style={{ textAlign: "center", padding: 40 }}>
          <Spin tip="Đang tải dữ liệu..." />
        </div>
      ) : approvedIndicatorIds.length === 0 ? (
        <div style={{ textAlign: "center", padding: 40 }}>
          <Text type="secondary">Không có mẫu nào được QLCL duyệt hết chỉ tiêu để in kết quả</Text>
        </div>
      ) : (
        <Row gutter={24}>
          {/* Left column - Indicators grouped by Lab > Sample */}
          <Col span={16} style={{ overflow: "hidden" }}>
            <div
              style={{
                maxHeight: "calc(100vh - 280px)",
                overflowY: "auto",
                overflowX: "hidden",
              }}
            >
              <Collapse
                className="quality-print-lab-collapse"
                defaultActiveKey={labGroups.map((lg) => lg.laboratoryId)}
                expandIconPosition="end"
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
                      borderRadius: 8,
                      border: "1px solid var(--ant-color-border)",
                      background: "#F0F5FF",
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
                              // id gửi API của mẫu (chỉ tiêu phụ + chỉ tiêu thường đã duyệt, không gồm cha)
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
                                children: (() => {
                                  const processedIndicators = sampleGroup.rows;

                                  return (
                                    <Card
                                      size="small"
                                      style={{
                                        borderRadius: 8,
                                        overflow: "hidden",
                                        boxShadow: "none",
                                      }}
                                      bodyStyle={{ padding: 0 }}
                                    >
                                      <style>
                                        {`
                                          /* Ensure sub/sup tags inherit text color properly */
                                          .ant-table sub,
                                          .ant-table sup,
                                          .ant-table-cell sub,
                                          .ant-table-cell sup {
                                            color: inherit !important;
                                          }
                                          /* Tree line styles for sub-indicators in print modal */
                                          .print-indicator-name-wrapper {
                                            position: relative;
                                          }
                                          .print-indicator-name-wrapper.has-tree-line::before {
                                            content: '';
                                            position: absolute;
                                            left: 0;
                                            top: -100%;
                                            bottom: -100%;
                                            width: 1px;
                                            background-color: #d9d9d9;
                                          }
                                          .print-indicator-name-wrapper.has-tree-line::after {
                                            content: '';
                                            position: absolute;
                                            left: 0;
                                            top: 50%;
                                            width: 16px;
                                            height: 1px;
                                            background-color: #d9d9d9;
                                          }
                                          .print-indicator-name-wrapper.has-tree-line.is-last-sub::before {
                                            bottom: 50%;
                                          }
                                          .print-parent-row > td {
                                            background-color: #f5f5f5 !important;
                                            font-weight: 500;
                                          }
                                          .print-sub-row > td {
                                            background-color: #fafafa !important;
                                          }
                                        `}
                                      </style>
                                      <Table
                                        dataSource={processedIndicators}
                                        columns={columns}
                                        rowKey="_rowKey"
                                        size="small"
                                        pagination={false}
                                        scroll={{ x: "max-content" }}
                                        bordered
                                        style={{ maxWidth: "100%" }}
                                        rowClassName={(record: ProcessedIndicator) => {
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
                                          getCheckboxProps: (record: ProcessedIndicator) => ({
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
                                  );
                                })(),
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

            {/* Master data notes list */}
            {masterNotes.length > 0 && (
              <div style={{ marginBottom: 24 }}>
                <Text strong style={{ display: "block", marginBottom: 8 }}>
                  Ghi chú từ danh sách
                </Text>
                <div
                  style={{
                    maxHeight: 200,
                    overflowY: "auto",
                    border: "1px solid #d9d9d9",
                    borderRadius: 6,
                    padding: 8,
                    display: "flex",
                    flexDirection: "column",
                    gap: 6,
                  }}
                >
                  <style>{`
                    .print-master-note-item .sal-cell-ellipsis {
                      display: block;
                      overflow: hidden;
                      white-space: nowrap;
                      text-overflow: ellipsis;
                      font-size: 13px;
                    }
                    .print-master-note-item .sal-cell-ellipsis > * {
                      display: inline;
                      margin: 0;
                    }
                    .print-master-note-item.is-selected .sal-cell-ellipsis {
                      color: #1890ff;
                    }
                  `}</style>
                  {masterNotes.map((masterNote) => {
                    const isSelected = selectedMasterNoteIds.has(masterNote.id);
                    return (
                      <div
                        key={masterNote.id}
                        className={`print-master-note-item${isSelected ? " is-selected" : ""}`}
                        onClick={() => handleToggleMasterNote(masterNote.id)}
                        style={{
                          cursor: "pointer",
                          padding: "6px 10px",
                          borderRadius: 4,
                          backgroundColor: isSelected
                            ? "#e6f7ff"
                            : "transparent",
                          border: isSelected
                            ? "1px solid #91d5ff"
                            : "1px solid #f0f0f0",
                          display: "flex",
                          alignItems: "center",
                          gap: 8,
                          transition: "all 0.2s",
                        }}
                      >
                        <Checkbox checked={isSelected} />
                        <div style={{ flex: 1, minWidth: 0, overflow: "hidden" }}>
                          <EllipsisTooltip
                            title={
                              <div dangerouslySetInnerHTML={{ __html: masterNote.content }} />
                            }
                            html={masterNote.content}
                          />
                        </div>
                      </div>
                    );
                  })}
                </div>
              </div>
            )}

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

export default PrintModal;
