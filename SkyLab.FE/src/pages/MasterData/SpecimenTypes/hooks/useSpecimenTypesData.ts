import { useState, useEffect, useMemo } from "react";
import { message } from "antd";
import {
  specimenTypeService,
  sampleTypeCategoryService,
} from "../../../../services/masterDataService";
import {
  SpecimenTypeWithIndicatorsDto,
  GroupedSpecimenTypeData,
  SampleTypeCategoryDto,
} from "../types";

export const useSpecimenTypesData = () => {
  const [specimenTypes, setSpecimenTypes] = useState<SpecimenTypeWithIndicatorsDto[]>([]);
  const [categories, setCategories] = useState<SampleTypeCategoryDto[]>([]);
  const [loading, setLoading] = useState(false);
  const [searchText, setSearchText] = useState("");

  // Fetch all data
  const fetchData = async () => {
    setLoading(true);
    try {
      const [typesData, categoriesData] = await Promise.all([
        specimenTypeService.getWithIndicators(),
        sampleTypeCategoryService.getWithCount(),
      ]);

      setSpecimenTypes(typesData || []);
      setCategories(categoriesData || []);
    } catch (error) {
      console.error("Failed to fetch data:", error);
      message.error("Không thể tải dữ liệu nền mẫu");
      setSpecimenTypes([]);
      setCategories([]);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchData();
  }, []);

  // Filter by search text (tên, mô tả, danh mục)
  const filteredData = useMemo(() => {
    if (!searchText) return specimenTypes;

    const lowerSearch = searchText.toLowerCase();
    return specimenTypes.filter(
      (item) =>
        item.name?.toLowerCase().includes(lowerSearch) ||
        item.description?.toLowerCase().includes(lowerSearch) ||
        item.sampleTypeCategoryName?.toLowerCase().includes(lowerSearch)
    );
  }, [specimenTypes, searchText]);

  // Flat list of specimen types with key
  const groupedData: GroupedSpecimenTypeData[] = useMemo(() => {
    return filteredData.map((type) => ({
      ...type,
      key: type.id,
    }));
  }, [filteredData]);

  // Options for category select (for SpecimenTypeModal)
  const categoryOptions = useMemo(() => {
    return categories.map((category) => ({
      value: category.id,
      label: category.name + (!category.isActive ? " (Ngừng)" : ""),
      isActive: category.isActive,
    }));
  }, [categories]);

  return {
    specimenTypes,
    categories,
    loading,
    searchText,
    groupedData,
    categoryOptions,
    setSearchText,
    fetchData,
  };
};
