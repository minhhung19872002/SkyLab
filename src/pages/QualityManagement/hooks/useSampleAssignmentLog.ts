import { useState, useCallback, useEffect, useMemo } from 'react';
import { message } from 'antd';
import { useNavigate } from 'react-router-dom';
import dayjs from 'dayjs';
import { qualityManagementService } from '../../../services/qualityManagementService';
import {
  laboratoryService,
  LaboratoryDto,
  indicatorService,
  IndicatorDto,
  testMethodService,
  TestMethodDto,
} from '../../../services/masterDataService';
import { downloadBlobAsFile } from '../../../services/importService';
import {
  SampleAssignmentLogDto,
  GetSampleAssignmentLogInput,
  QLCLSampleAssignmentLogStatisticsDto,
} from '../../../types/qualityManagement';
import { TestRequestStatus } from '../../../types/testRequest';

interface UseSampleAssignmentLogResult {
  loading: boolean;
  data: SampleAssignmentLogDto[];
  totalCount: number;
  statistics: QLCLSampleAssignmentLogStatisticsDto | null;

  // Filters
  searchText: string;
  sorting: string;
  statusFilter: TestRequestStatus | undefined;
  qlclDisplayStatuses: number[] | undefined;
  dateRange: [dayjs.Dayjs, dayjs.Dayjs] | null;
  laboratoryIds: string[];
  laboratories: LaboratoryDto[];
  indicatorIds: string[];
  indicators: IndicatorDto[];
  methodIds: string[];
  methods: TestMethodDto[];

  // Pagination
  pagination: {
    current: number;
    pageSize: number;
    total: number;
  };

  // Handlers
  handleSearch: (value: string) => void;
  handleSortChange: (value: string) => void;
  handleStatusFilter: (status: TestRequestStatus | undefined) => void;
  handleQlclStatusFilter: (statuses: number[] | undefined) => void;
  handleDateRangeChange: (dates: [dayjs.Dayjs | null, dayjs.Dayjs | null] | null) => void;
  handleLaboratoryChange: (values: string[]) => void;
  handleIndicatorChange: (values: string[]) => void;
  handleMethodChange: (values: string[]) => void;
  handleExportExcel: () => Promise<void>;
  handleTableChange: (pagination: { current?: number; pageSize?: number }) => void;
  handleRowDoubleClick: (record: SampleAssignmentLogDto) => void;
  handleReload: () => void;
}

export const useSampleAssignmentLog = (): UseSampleAssignmentLogResult => {
  const navigate = useNavigate();

  // State
  const [loading, setLoading] = useState(false);
  const [data, setData] = useState<SampleAssignmentLogDto[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [statistics, setStatistics] = useState<QLCLSampleAssignmentLogStatisticsDto | null>(null);
  const [searchText, setSearchText] = useState('');
  const [sorting, setSorting] = useState('ContractDate desc');
  const [statusFilter, setStatusFilter] = useState<TestRequestStatus | undefined>(undefined);
  const [qlclDisplayStatuses, setQlclDisplayStatuses] = useState<number[] | undefined>(undefined);
  const [dateRange, setDateRange] = useState<[dayjs.Dayjs, dayjs.Dayjs] | null>(null);
  const [laboratoryIds, setLaboratoryIds] = useState<string[]>([]);
  const [laboratories, setLaboratories] = useState<LaboratoryDto[]>([]);
  const [indicatorIds, setIndicatorIds] = useState<string[]>([]);
  const [indicators, setIndicators] = useState<IndicatorDto[]>([]);
  const [methodIds, setMethodIds] = useState<string[]>([]);
  const [methods, setMethods] = useState<TestMethodDto[]>([]);
  const [pagination, setPagination] = useState({
    current: 1,
    pageSize: 20,
    total: 0,
  });

  // Load master data
  useEffect(() => {
    laboratoryService.getActive().then(setLaboratories).catch(console.error);
    // Lọc chỉ tiêu / phương pháp: liệt kê tất cả, gồm cả mục ngừng (phiếu cũ vẫn dùng)
    indicatorService.getActive(true).then(setIndicators).catch(console.error);
    testMethodService.getAll().then(setMethods).catch(console.error);
  }, []);

  // Filter đang chọn (dùng chung cho danh sách và Xuất Excel)
  const filterInput = useMemo<GetSampleAssignmentLogInput>(() => ({
    sorting,
    search: searchText || undefined,
    testRequestStatus: statusFilter,
    qlclDisplayStatuses,
    fromDate: dateRange?.[0]?.startOf('day').format('YYYY-MM-DD') || undefined,
    toDate: dateRange?.[1]?.endOf('day').format('YYYY-MM-DD') || undefined,
    laboratoryIds: laboratoryIds.length > 0 ? laboratoryIds : undefined,
    indicatorIds: indicatorIds.length > 0 ? indicatorIds : undefined,
    methodIds: methodIds.length > 0 ? methodIds : undefined,
  }), [sorting, searchText, statusFilter, qlclDisplayStatuses, dateRange, laboratoryIds, indicatorIds, methodIds]);

  // Load data
  const loadData = useCallback(async () => {
    setLoading(true);
    try {
      const input: GetSampleAssignmentLogInput = {
        ...filterInput,
        skipCount: (pagination.current - 1) * pagination.pageSize,
        maxResultCount: pagination.pageSize,
      };

      const [result, statsResult] = await Promise.all([
        qualityManagementService.getSampleAssignmentLog(input),
        qualityManagementService.getSampleAssignmentLogStatistics(),
      ]);

      setData(result.items);
      setTotalCount(result.totalCount);
      setPagination(prev => ({ ...prev, total: result.totalCount }));
      setStatistics(statsResult);
    } catch (error) {
      console.error('Failed to load sample assignment log:', error);
      message.error('Không thể tải dữ liệu sổ nhận mẫu giao việc');
    } finally {
      setLoading(false);
    }
  }, [pagination.current, pagination.pageSize, filterInput]);

  // Xuất Excel: cùng filter + tình trạng + sắp xếp như màn hình, không phân trang (không chọn ngày → xuất hết)
  const handleExportExcel = useCallback(async () => {
    try {
      const blob = await qualityManagementService.exportSampleAssignmentLog(filterInput);
      downloadBlobAsFile(blob, `SoNhanMauGiaoViec_${dayjs().format('YYYYMMDD_HHmm')}.xlsx`);
    } catch (error) {
      console.error('Failed to export sample assignment log:', error);
      message.error('Không thể xuất Excel sổ nhận mẫu giao việc');
    }
  }, [filterInput]);

  // Initial load and reload on filter changes
  useEffect(() => {
    loadData();
  }, [loadData]);

  // Handlers
  const handleSearch = useCallback((value: string) => {
    setSearchText(value);
    setPagination(prev => ({ ...prev, current: 1 }));
  }, []);

  const handleSortChange = useCallback((value: string) => {
    setSorting(value);
    setPagination(prev => ({ ...prev, current: 1 }));
  }, []);

  const handleStatusFilter = useCallback((status: TestRequestStatus | undefined) => {
    setStatusFilter(status);
    setPagination(prev => ({ ...prev, current: 1 }));
  }, []);

  const handleQlclStatusFilter = useCallback((statuses: number[] | undefined) => {
    setQlclDisplayStatuses(statuses);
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
    setLaboratoryIds(values);
    setPagination(prev => ({ ...prev, current: 1 }));
  }, []);

  const handleIndicatorChange = useCallback((values: string[]) => {
    setIndicatorIds(values);
    setPagination(prev => ({ ...prev, current: 1 }));
  }, []);

  const handleMethodChange = useCallback((values: string[]) => {
    setMethodIds(values);
    setPagination(prev => ({ ...prev, current: 1 }));
  }, []);

  const handleTableChange = useCallback((paginationInfo: { current?: number; pageSize?: number }) => {
    setPagination(prev => ({
      ...prev,
      current: paginationInfo.current || prev.current,
      pageSize: paginationInfo.pageSize || prev.pageSize,
    }));
  }, []);

  const handleRowDoubleClick = useCallback((record: SampleAssignmentLogDto) => {
    // Navigate based on available IDs
    if (record.qualityTaskId) {
      // Đã gửi QLCL → trang chi tiết QLCL
      navigate(`/quality-management/${record.qualityTaskId}`);
    } else if (record.laboratoryTaskId) {
      // Đã gửi Lab nhưng chưa gửi QLCL → trang chi tiết Lab task
      navigate(`/testing/${record.laboratoryTaskId}`);
    } else {
      // Chưa gửi Lab → trang chi tiết phiếu yêu cầu
      navigate(`/test-requests/${record.testRequestId}`);
    }
  }, [navigate]);

  const handleReload = useCallback(() => {
    loadData();
  }, [loadData]);

  return {
    loading,
    data,
    totalCount,
    statistics,
    searchText,
    sorting,
    statusFilter,
    qlclDisplayStatuses,
    dateRange,
    laboratoryIds,
    laboratories,
    indicatorIds,
    indicators,
    methodIds,
    methods,
    pagination,
    handleSearch,
    handleSortChange,
    handleStatusFilter,
    handleQlclStatusFilter,
    handleDateRangeChange,
    handleLaboratoryChange,
    handleIndicatorChange,
    handleMethodChange,
    handleExportExcel,
    handleTableChange,
    handleRowDoubleClick,
    handleReload,
  };
};

export default useSampleAssignmentLog;
