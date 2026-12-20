import { useState, useCallback, useEffect, useMemo, useRef } from 'react';
import { message } from 'antd';
import { useNavigate } from 'react-router-dom';
import dayjs from 'dayjs';
import {
  laboratoryTaskService,
  SampleLogLaboratoryLookupDto,
} from '../../../services/laboratoryTaskService';
import {
  indicatorService,
  IndicatorDto,
  testMethodService,
  TestMethodDto,
} from '../../../services/masterDataService';
import { downloadBlobAsFile } from '../../../services/importService';
import { authService } from '../../../services/authService';
import { PERMISSIONS } from '../../../constants/permissionMapping';
import {
  SampleAssignmentLogDto,
  GetSampleAssignmentLogInput,
} from '../../../types/qualityManagement';
import { UserLookupDto, QLKTDisplayStatus } from '../../../types/laboratoryTask';
import { PATH_ROUTES } from '../../../constants';

interface UseSampleAssignmentLogForQLKTOptions {
  displayStatusFilter?: QLKTDisplayStatus;
}

interface UseSampleAssignmentLogForQLKTResult {
  loading: boolean;
  data: SampleAssignmentLogDto[];
  totalCount: number;

  // Filters
  searchText: string;
  sorting: string;
  dateRange: [dayjs.Dayjs, dayjs.Dayjs] | null;
  selectedLaboratoryIds: string[];
  selectedIndicatorIds: string[];
  selectedMethodIds: string[];
  selectedTechnicianIds: string[];

  // Master data
  /** Chỉ Lab user được xem trong Sổ (Admin: tất cả) */
  laboratories: SampleLogLaboratoryLookupDto[];
  indicators: IndicatorDto[];
  methods: TestMethodDto[];
  technicians: UserLookupDto[];

  // Pagination
  pagination: {
    current: number;
    pageSize: number;
    total: number;
  };

  // Handlers
  handleSearchInputChange: (value: string) => void;
  handleSortChange: (value: string) => void;
  handleDateRangeChange: (dates: [dayjs.Dayjs | null, dayjs.Dayjs | null] | null) => void;
  handleLaboratoryChange: (values: string[]) => void;
  handleIndicatorChange: (values: string[]) => void;
  handleMethodChange: (values: string[]) => void;
  handleTechnicianChange: (values: string[]) => void;
  handleTableChange: (pagination: { current?: number; pageSize?: number }) => void;
  handleRowDoubleClick: (record: SampleAssignmentLogDto) => void;
  handleReload: () => void;
  /** Xuất Excel toàn bộ theo filter đang chọn (không phân trang). Không throw. */
  handleExportExcel: () => Promise<void>;
}

/**
 * Hook để lấy dữ liệu Sổ nhận mẫu giao việc cho QLKT (Quản lý kỹ thuật)
 * Sử dụng API /api/v1/laboratory-tasks/sample-assignment-log
 * Backend tự xác định lab của user thông qua authentication token
 */
export const useSampleAssignmentLogForQLKT = (
  options?: UseSampleAssignmentLogForQLKTOptions
): UseSampleAssignmentLogForQLKTResult => {
  const navigate = useNavigate();
  const displayStatusFilter = options?.displayStatusFilter;

  // State
  const [loading, setLoading] = useState(false);
  const [data, setData] = useState<SampleAssignmentLogDto[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [searchText, setSearchText] = useState('');
  const [sorting, setSorting] = useState('ContractDate desc');
  const [debouncedSearchText, setDebouncedSearchText] = useState('');
  const [dateRange, setDateRange] = useState<[dayjs.Dayjs, dayjs.Dayjs] | null>(null);
  const [selectedLaboratoryIds, setSelectedLaboratoryIds] = useState<string[]>([]);
  const [selectedIndicatorIds, setSelectedIndicatorIds] = useState<string[]>([]);
  const [selectedMethodIds, setSelectedMethodIds] = useState<string[]>([]);
  const [selectedTechnicianIds, setSelectedTechnicianIds] = useState<string[]>([]);

  // Master data
  const [laboratories, setLaboratories] = useState<SampleLogLaboratoryLookupDto[]>([]);
  const [indicators, setIndicators] = useState<IndicatorDto[]>([]);
  const [methods, setMethods] = useState<TestMethodDto[]>([]);
  const [technicians, setTechnicians] = useState<UserLookupDto[]>([]);

  const [pagination, setPagination] = useState({
    current: 1,
    pageSize: 20,
    total: 0,
  });

  // Debounce search text
  const debounceTimerRef = useRef<ReturnType<typeof setTimeout> | null>(null);
  useEffect(() => {
    if (debounceTimerRef.current) clearTimeout(debounceTimerRef.current);
    debounceTimerRef.current = setTimeout(() => {
      setDebouncedSearchText(searchText);
      setPagination((prev) => prev.current === 1 ? prev : { ...prev, current: 1 });
    }, 500);
    return () => {
      if (debounceTimerRef.current) clearTimeout(debounceTimerRef.current);
    };
  }, [searchText]);

  // Load master data for filter dropdowns (mỗi nguồn độc lập: 1 cái lỗi không làm trống các bộ lọc khác)
  useEffect(() => {
    laboratoryTaskService.getSampleAssignmentLogLaboratories().then(setLaboratories).catch(console.error);
    // Lọc chỉ tiêu / phương pháp: liệt kê tất cả, gồm cả mục ngừng (phiếu cũ vẫn dùng) — giống Sổ QLCL
    indicatorService.getActive(true).then(setIndicators).catch(console.error);
    testMethodService.getAll().then(setMethods).catch(console.error);
    laboratoryTaskService.getTechniciansByLaboratory().then(setTechnicians).catch(console.error);
  }, []);

  // Filter đang chọn (dùng chung cho danh sách và Xuất Excel)
  const filterInput = useMemo<GetSampleAssignmentLogInput>(() => ({
    sorting,
    search: debouncedSearchText || undefined,
    fromDate: dateRange?.[0]?.startOf('day').format('YYYY-MM-DD') || undefined,
    toDate: dateRange?.[1]?.endOf('day').format('YYYY-MM-DD') || undefined,
    laboratoryIds: selectedLaboratoryIds.length > 0 ? selectedLaboratoryIds : undefined,
    indicatorIds: selectedIndicatorIds.length > 0 ? selectedIndicatorIds : undefined,
    methodIds: selectedMethodIds.length > 0 ? selectedMethodIds : undefined,
    technicianIds: selectedTechnicianIds.length > 0 ? selectedTechnicianIds : undefined,
    qlktDisplayStatuses: displayStatusFilter !== undefined ? [displayStatusFilter] : undefined,
  }), [
    sorting, debouncedSearchText, dateRange, selectedLaboratoryIds, selectedIndicatorIds,
    selectedMethodIds, selectedTechnicianIds, displayStatusFilter,
  ]);

  // Load data
  const loadData = useCallback(async () => {
    setLoading(true);
    try {
      const input: GetSampleAssignmentLogInput = {
        ...filterInput,
        skipCount: (pagination.current - 1) * pagination.pageSize,
        maxResultCount: pagination.pageSize,
      };

      const result = await laboratoryTaskService.getSampleAssignmentLog(input);

      setData(result.items);
      setTotalCount(result.totalCount);
      setPagination(prev => ({ ...prev, total: result.totalCount }));
    } catch (error) {
      console.error('Failed to load sample assignment log:', error);
      message.error('Không thể tải dữ liệu sổ nhận mẫu giao việc');
    } finally {
      setLoading(false);
    }
  }, [pagination.current, pagination.pageSize, filterInput]);

  // Xuất Excel: cùng filter + sắp xếp như màn hình, không phân trang (không chọn ngày → xuất hết)
  const handleExportExcel = useCallback(async () => {
    try {
      // Ô tìm kiếm có debounce → lấy giá trị đang gõ để khớp đúng những gì người dùng thấy
      const blob = await laboratoryTaskService.exportSampleAssignmentLog({
        ...filterInput,
        search: searchText.trim() || undefined,
      });
      downloadBlobAsFile(blob, `SoNhanMauGiaoViec_${dayjs().format('YYYYMMDD_HHmm')}.xlsx`);
    } catch (error) {
      console.error('Failed to export sample assignment log:', error);
      message.error('Không thể xuất Excel sổ nhận mẫu giao việc');
    }
  }, [filterInput, searchText]);

  // Initial load and reload on filter changes
  useEffect(() => {
    loadData();
  }, [loadData]);

  useEffect(() => {
    setPagination(prev => ({ ...prev, current: 1 }));
  }, [displayStatusFilter]);

  // Handlers
  const handleSearchInputChange = useCallback((value: string) => {
    setSearchText(value);
  }, []);

  const handleSortChange = useCallback((value: string) => {
    setSorting(value);
    setPagination(prev => ({ ...prev, current: 1 }));
  }, []);

  const handleDateRangeChange = useCallback((dates: [dayjs.Dayjs | null, dayjs.Dayjs | null] | null) => {
    if (dates && dates[0] && dates[1]) {
      setDateRange([dates[0], dates[1]]);
    } else {
      setDateRange(null);
    }
    setPagination(prev => ({ ...prev, current: 1 }));
  }, []);

  const handleLaboratoryChange = useCallback((values: string[]) => {
    setSelectedLaboratoryIds(values);
    setPagination(prev => ({ ...prev, current: 1 }));
  }, []);

  const handleIndicatorChange = useCallback((values: string[]) => {
    setSelectedIndicatorIds(values);
    setPagination(prev => ({ ...prev, current: 1 }));
  }, []);

  const handleMethodChange = useCallback((values: string[]) => {
    setSelectedMethodIds(values);
    setPagination(prev => ({ ...prev, current: 1 }));
  }, []);

  const handleTechnicianChange = useCallback((values: string[]) => {
    setSelectedTechnicianIds(values);
    setPagination(prev => ({ ...prev, current: 1 }));
  }, []);

  const handleTableChange = useCallback((paginationInfo: { current?: number; pageSize?: number }) => {
    setPagination(prev => ({
      ...prev,
      current: paginationInfo.current || prev.current,
      pageSize: paginationInfo.pageSize || prev.pageSize,
    }));
  }, []);

  // Đã gửi PTN → chi tiết công việc (QLKT); chưa gửi → chi tiết phiếu yêu cầu (nếu có quyền xem phiếu)
  const handleRowDoubleClick = useCallback((record: SampleAssignmentLogDto) => {
    if (record.laboratoryTaskId) {
      navigate(PATH_ROUTES.tasks.detail(record.laboratoryTaskId));
      return;
    }
    if (authService.hasAnyPermission([PERMISSIONS.TestRequests.Default])) {
      navigate(PATH_ROUTES.testRequests.detail(record.testRequestId));
      return;
    }
    message.info('Chỉ tiêu chưa được gửi phòng thí nghiệm');
  }, [navigate]);

  const handleReload = useCallback(() => {
    setSearchText('');
    setDebouncedSearchText('');
    setDateRange(null);
    setSelectedLaboratoryIds([]);
    setSelectedIndicatorIds([]);
    setSelectedMethodIds([]);
    setSelectedTechnicianIds([]);
    setPagination(prev => ({ ...prev, current: 1 }));
  }, []);

  return {
    loading,
    data,
    totalCount,
    searchText,
    sorting,
    dateRange,
    selectedLaboratoryIds,
    selectedIndicatorIds,
    selectedMethodIds,
    selectedTechnicianIds,
    laboratories,
    indicators,
    methods,
    technicians,
    pagination,
    handleSearchInputChange,
    handleSortChange,
    handleDateRangeChange,
    handleLaboratoryChange,
    handleIndicatorChange,
    handleMethodChange,
    handleTechnicianChange,
    handleTableChange,
    handleRowDoubleClick,
    handleReload,
    handleExportExcel,
  };
};

export default useSampleAssignmentLogForQLKT;
