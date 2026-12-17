import React from "react";
import { Table } from "antd";
import type { ColumnsType } from "antd/es/table";
import type { SampleStorageHistoryItemDto } from "../../../types/sampleStorage";
import { SpecimenStatus } from "../../../types/specimenHistory";
import { formatDateTime } from "../../../utils/formatters";
import SpecimenStatusTag from "./SpecimenStatusTag";

export interface SampleHistoryTableProps {
  histories: SampleStorageHistoryItemDto[];
}

/** Giữ số 0 (0°C là giá trị hợp lệ), chỉ trống mới hiện "-" */
const formatMeasure = (value: number | null | undefined, unit: string): string =>
  value === null || value === undefined ? "-" : `${value}${unit}`;

const columns: ColumnsType<SampleStorageHistoryItemDto> = [
  {
    title: "Thời gian",
    dataIndex: "time",
    key: "time",
    width: 150,
    render: (time: string) => formatDateTime(time),
  },
  {
    title: "Hành động",
    dataIndex: "action",
    key: "action",
    width: 170,
  },
  {
    title: "Vị trí",
    dataIndex: "location",
    key: "location",
    width: 170,
  },
  {
    title: "Trạng thái",
    dataIndex: "status",
    key: "status",
    width: 140,
    render: (status: SpecimenStatus) => <SpecimenStatusTag status={status} />,
  },
  {
    title: "Nhiệt độ / Độ ẩm",
    key: "measure",
    width: 140,
    render: (_: unknown, record) =>
      `${formatMeasure(record.temperature, "°C")} / ${formatMeasure(record.humidity, "%")}`,
  },
  {
    title: "Người thực hiện",
    dataIndex: "performedByName",
    key: "performedByName",
    width: 150,
    render: (name: string | null) => name || "-",
  },
  {
    title: "Ghi chú",
    dataIndex: "notes",
    key: "notes",
    render: (notes: string | null) => notes || "-",
  },
];

/** Bug #62: Lịch sử lưu mẫu của 1 mẫu, mới nhất trước (BE đã sắp) */
const SampleHistoryTable: React.FC<SampleHistoryTableProps> = ({ histories }) => (
  <Table
    size="small"
    rowKey="id"
    columns={columns}
    dataSource={histories}
    pagination={false}
    scroll={{ x: 900 }}
    locale={{ emptyText: "Chưa có lịch sử lưu mẫu" }}
  />
);

export default SampleHistoryTable;
