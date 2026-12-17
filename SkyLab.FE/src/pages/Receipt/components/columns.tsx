import { Tag, Button, Tooltip } from "antd";
import { DollarOutlined } from "../../../components/common/Icon";
import type { ColumnsType } from "antd/es/table";
import dayjs from "dayjs";
import {
  ReceiptDto,
  ReceiptStatus,
  ReceiptStatusLabels,
  ReceiptStatusColors,
} from "../../../types/receipt";
import { formatCurrency } from "../../../utils/formatters";
import { authService } from "../../../services/authService";
import { PERMISSIONS } from "../../../constants/permissionMapping";

interface GetColumnsOptions {
  onConfirmPayment?: (testRequestId: string) => void;
}

export const getColumns = (options?: GetColumnsOptions): ColumnsType<ReceiptDto> => [
  {
    title: "Số hợp đồng",
    dataIndex: "contractNumber",
    key: "contractNumber",
    width: 150,
    render: (text: string | undefined) => text || "-",
  },
  {
    title: "Ngày yêu cầu",
    dataIndex: "requestDate",
    key: "requestDate",
    width: 140,
    render: (date: string | undefined) =>
      date ? dayjs(date).format("DD/MM/YYYY") : "-",
  },
  {
    title: "Ngày HT dự kiến",
    dataIndex: "expectedCompletionDate",
    key: "expectedCompletionDate",
    width: 140,
    render: (date: string | undefined) =>
      date ? dayjs(date).format("DD/MM/YYYY") : "-",
  },
  {
    title: "Số phiếu thu",
    dataIndex: "receiptNumber",
    key: "receiptNumber",
    width: 140,
    render: (text: string | undefined) => text || "-",
  },
  {
    // Số tự sinh mỗi lần thanh toán YYMMDD{Số HĐ}XX, tách riêng số kế toán nhập tay (BA #76)
    title: "Số phiếu thu (hệ thống)",
    dataIndex: "autoReceiptNumber",
    key: "autoReceiptNumber",
    width: 180,
    ellipsis: true,
    render: (text: string | undefined) => text || "-",
  },
  {
    title: "Tên khách hàng",
    dataIndex: "customerName",
    key: "customerName",
    ellipsis: true,
    render: (text: string | undefined) => text || "-",
  },
  {
    title: "Tổng tiền",
    dataIndex: "totalCost",
    key: "totalCost",
    width: 140,
    align: "right",
    render: (value: number) => formatCurrency(value),
  },
  {
    title: "Trạng thái",
    dataIndex: "status",
    key: "status",
    width: 150,
    align: "center",
    fixed: "right",
    render: (status: ReceiptStatus) => (
      <Tag
        style={{
          backgroundColor: ReceiptStatusColors[status],
          color: "#FFFFFF",
          border: "none",
          borderRadius: 18,
          padding: "2px 8px",
        }}
      >
        {ReceiptStatusLabels[status]}
      </Tag>
    ),
  },
  {
    title: "Thao tác",
    key: "actions",
    width: 130,
    align: "center",
    fixed: "right",
    render: (_: unknown, record: ReceiptDto) => {
      // Check permission
      const hasConfirmPermission = authService.hasPermission(PERMISSIONS.Receipts.Confirm);

      // Chỉ hiển thị button khi có quyền và status là PendingPayment hoặc PartiallyPaid
      const canConfirmPayment =
        hasConfirmPermission &&
        (record.status === ReceiptStatus.PendingPayment ||
        record.status === ReceiptStatus.PartiallyPaid);

      if (!canConfirmPayment) {
        return null;
      }

      return (
        <Tooltip title="Xác nhận thanh toán">
          <Button
            type="primary"
            size="small"
            icon={<DollarOutlined />}
            onClick={(e) => {
              e.stopPropagation();
              options?.onConfirmPayment?.(record.testRequestId);
            }}
          >
            Thanh toán
          </Button>
        </Tooltip>
      );
    },
  },
];
