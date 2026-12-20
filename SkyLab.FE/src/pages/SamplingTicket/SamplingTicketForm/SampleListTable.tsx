import React from "react";
import { Card, Table } from "antd";
import type { ColumnsType } from "antd/es/table";
import { SamplingTestRequestSampleDto, SamplingTicketDisplayStatus } from "../../../types/samplingTicket";
import SamplingStatusTag from "../shared/SamplingStatusTag";

export interface SampleListTableProps {
  samples: SamplingTestRequestSampleDto[];
  loading?: boolean;
  /** Trạng thái mẫu đồng bộ theo trạng thái phiếu */
  status: SamplingTicketDisplayStatus;
  /** Mẫu đã lấy (khi phiếu đã có mẫu được xác nhận lấy) */
  takenIds?: Set<string>;
}

/** "Danh sách mẫu cần lấy" — tự lấy theo phiếu thử nghiệm */
const SampleListTable: React.FC<SampleListTableProps> = ({ samples, loading, status, takenIds }) => {
  const columns: ColumnsType<SamplingTestRequestSampleDto> = [
    { title: "Mã mẫu", dataIndex: "sampleCode", width: 130, render: (v) => <b>{v}</b> },
    { title: "Tên mẫu", dataIndex: "sampleName", ellipsis: true },
    { title: "Nền mẫu", dataIndex: "specimenTypeName", width: 160, render: (v) => v || "—" },
    { title: "Lượng mẫu", dataIndex: "quantity", width: 140, render: (v) => v || "—" },
    {
      title: "Trạng thái",
      key: "status",
      width: 140,
      render: (_, r) =>
        takenIds?.has(r.id) ? (
          <SamplingStatusTag status={SamplingTicketDisplayStatus.Sampled} label="Đã lấy" size="small" />
        ) : (
          <SamplingStatusTag status={status} size="small" />
        ),
    },
  ];
  return (
    <Card className="list-card is-table" title={`Danh sách mẫu cần lấy (${samples.length} mẫu)`}>
      <Table
        rowKey="id"
        size="small"
        bordered
        columns={columns}
        dataSource={samples}
        loading={loading}
        pagination={samples.length > 20 ? { pageSize: 20, showSizeChanger: false } : false}
        scroll={{ x: 700 }}
        locale={{ emptyText: "Phiếu thử nghiệm chưa có mẫu nào, không thể tạo phiếu lấy mẫu" }}
      />
    </Card>
  );
};

export default React.memo(SampleListTable);
