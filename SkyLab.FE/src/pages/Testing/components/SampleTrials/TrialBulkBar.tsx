import React from "react";
import { Alert, Button, Checkbox, DatePicker, Form, Modal, Select, Space, Typography } from "antd";
import type { FormInstance } from "antd";
import type { Dayjs } from "dayjs";
import { RedoOutlined, SendOutlined, SwapOutlined } from "../../../../components/common/Icon";
import AsyncSubmitButton from "../../../../components/common/AsyncSubmitButton";
import { MethodLookupDto } from "../../../../types/laboratoryTask";

const { Text } = Typography;

export interface TrialBulkBarProps {
  /** Tổng mẫu thử chọn được (theo bộ lọc) */
  selectableTrialCount: number;
  /** Đã chọn hết mẫu thử chọn được */
  allSelected: boolean;
  selectedTrialCount: number;
  selectedSampleCount: number;
  selectedIndicatorCount: number;
  onToggleSelectAll: () => void;
  /** Điền ngày thử nghiệm (YYYY-MM-DD) cho mẫu thử đã chọn */
  onBulkTestDate: (date: string) => void;
  /** Số mẫu thử đã chọn có thể sửa ngày TN */
  dateEditableCount: number;
  /** Đổi phương pháp hàng loạt */
  methods: MethodLookupDto[];
  methodEditableCount: number;
  methodModalOpen: boolean;
  bulkMethodLoading: boolean;
  methodForm: FormInstance;
  onOpenMethodModal: () => void;
  onCloseMethodModal: () => void;
  onConfirmMethod: () => void;
  /** Gửi KQ / Gửi lại KQ */
  sendableCount: number;
  reopenableCount: number;
  /** Handler tự try/catch, không ném lỗi */
  onSubmitSelected: () => Promise<void>;
  onReopenSelected: () => void;
  notice?: string;
  onCloseNotice: () => void;
}

const TrialBulkBar: React.FC<TrialBulkBarProps> = ({
  selectableTrialCount,
  allSelected,
  selectedTrialCount,
  selectedSampleCount,
  selectedIndicatorCount,
  onToggleSelectAll,
  onBulkTestDate,
  dateEditableCount,
  methods,
  methodEditableCount,
  methodModalOpen,
  bulkMethodLoading,
  methodForm,
  onOpenMethodModal,
  onCloseMethodModal,
  onConfirmMethod,
  sendableCount,
  reopenableCount,
  onSubmitSelected,
  onReopenSelected,
  notice,
  onCloseNotice,
}) => {
  const indeterminate = selectedTrialCount > 0 && !allSelected;

  const renderSendButton = () => {
    if (sendableCount > 0) {
      return (
        <AsyncSubmitButton
          icon={<SendOutlined />}
          label={`Gửi KQ (${sendableCount})`}
          onSubmit={onSubmitSelected}
        />
      );
    }
    if (reopenableCount > 0) {
      return (
        <Button icon={<RedoOutlined />} onClick={onReopenSelected}>
          Gửi lại KQ ({reopenableCount})
        </Button>
      );
    }
    return (
      <Button type="primary" icon={<SendOutlined />} disabled>
        Gửi KQ
      </Button>
    );
  };

  return (
    <>
      <div style={{ display: "flex", flexWrap: "wrap", alignItems: "center", gap: 8, marginTop: 8 }}>
        {selectableTrialCount > 0 && (
          <Checkbox checked={allSelected} indeterminate={indeterminate} onChange={onToggleSelectAll}>
            Chọn tất cả (Đã chọn {selectedSampleCount} mẫu - {selectedIndicatorCount} chỉ tiêu -{" "}
            {selectedTrialCount} mẫu thử)
          </Checkbox>
        )}
        <Space wrap size={8} style={{ marginLeft: "auto" }}>
          <Text type="secondary" style={{ fontSize: 13, whiteSpace: "nowrap" }}>
            Ngày thử nghiệm:
          </Text>
          <DatePicker
            format="DD/MM/YYYY"
            placeholder="Chọn ngày"
            disabled={dateEditableCount === 0}
            onChange={(date: Dayjs | null) => {
              if (date) onBulkTestDate(date.format("YYYY-MM-DD"));
            }}
            style={{ width: 140 }}
          />
          <Button
            icon={<SwapOutlined />}
            disabled={methodEditableCount === 0}
            loading={bulkMethodLoading}
            onClick={onOpenMethodModal}
          >
            Chọn phương pháp{methodEditableCount > 0 ? ` (${methodEditableCount})` : ""}
          </Button>
          {renderSendButton()}
        </Space>
      </div>

      {notice && (
        <Alert
          type="info"
          showIcon
          closable
          message={notice}
          onClose={onCloseNotice}
          style={{ marginTop: 8 }}
        />
      )}

      <Modal
        title={`Chọn phương pháp cho ${methodEditableCount} chỉ tiêu`}
        open={methodModalOpen}
        onOk={onConfirmMethod}
        onCancel={onCloseMethodModal}
        okText="Xác nhận"
        cancelText="Hủy"
        okButtonProps={{ loading: bulkMethodLoading }}
        width={500}
      >
        <Form form={methodForm} layout="vertical">
          <Form.Item
            name="methodId"
            label="Phương pháp"
            rules={[{ required: true, message: "Vui lòng chọn phương pháp" }]}
          >
            <Select
              placeholder="Chọn phương pháp..."
              options={methods.map((m) => ({ value: m.id, label: m.name }))}
              showSearch
              filterOption={(input, option) =>
                (option?.label ?? "").toLowerCase().includes(input.toLowerCase())
              }
            />
          </Form.Item>
        </Form>
      </Modal>
    </>
  );
};

export default TrialBulkBar;
