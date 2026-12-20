import { useState, useEffect, useMemo, useCallback } from "react";
import { message } from "antd";
import { measureUnitService, MeasureUnitDto } from "../../../../services/masterDataService";

export const useMeasureUnitData = () => {
  const [units, setUnits] = useState<MeasureUnitDto[]>([]);
  const [loading, setLoading] = useState(false);
  const [searchText, setSearchText] = useState("");

  const fetchData = useCallback(async () => {
    setLoading(true);
    try {
      const result = await measureUnitService.getList();
      setUnits(result?.items || []);
    } catch (error) {
      console.error("Failed to fetch measure units:", error);
      message.error("Không thể tải dữ liệu đơn vị tính");
      setUnits([]);
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    fetchData();
  }, [fetchData]);

  const filteredUnits = useMemo(() => {
    const keyword = searchText.trim().toLowerCase();
    if (!keyword) return units;
    return units.filter(
      (unit) =>
        unit.name?.toLowerCase().includes(keyword) ||
        unit.code?.toLowerCase().includes(keyword)
    );
  }, [units, searchText]);

  return {
    loading,
    searchText,
    filteredUnits,
    setSearchText,
    fetchData,
  };
};
