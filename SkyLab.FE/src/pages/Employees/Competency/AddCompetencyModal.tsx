import React from "react";
import { Button, Checkbox, Empty, Modal, Segmented, Spin, Tag, Typography } from "antd";
import { CloseOutlined } from "@ant-design/icons";
import type { EvaluationFormHandlers, EvaluationFormState } from "./useEvaluationForm";
import { EvaluationFields } from "./EvaluationFields";
import { AsyncButton } from "./AsyncButton";
import { GROUP_BY_OPTIONS, type CatalogPanel, type CompetencyGroupBy } from "./utils";

const { Text } = Typography;

export interface AddCompetencyModalProps {
  open: boolean;
  catalogLoading: boolean;
  catalogEmpty: boolean;
  groupBy: CompetencyGroupBy;
  panel: CatalogPanel;
  selectedItems: { key: string; label: string }[];
  form: EvaluationFormState;
  formHandlers: EvaluationFormHandlers;
  error: string | null;
  onGroupByChange: (value: CompetencyGroupBy) => void;
  onSelectGroup: (groupId: string) => void;
  onToggleItem: (key: string) => void;
  onToggleAllInGroup: () => void;
  onClose: () => void;
  onSave: () => Promise<void>;
}

export const AddCompetencyModal: React.FC<AddCompetencyModalProps> = ({
  open,
  catalogLoading,
  catalogEmpty,
  groupBy,
  panel,
  selectedItems,
  form,
  formHandlers,
  error,
  onGroupByChange,
  onSelectGroup,
  onToggleItem,
  onToggleAllInGroup,
  onClose,
  onSave,
}) => {
  const count = selectedItems.length;

  return (
    <Modal
      open={open}
      onCancel={onClose}
      width={1000}
      destroyOnHidden
      maskClosable={false}
      title={
        <div>
          <div>Thêm ủy quyền</div>
          <Text type="secondary" style={{ fontSize: 13, fontWeight: 400 }}>
            Chọn một hoặc nhiều nền mẫu, chỉ tiêu, phương pháp. Các ngày bên dưới áp dụng chung cho tất cả mục đã chọn.
          </Text>
        </div>
      }
      footer={
        <>
          <Button onClick={onClose}>Hủy</Button>
          <AsyncButton type="primary" onClick={onSave} disabled={catalogLoading}>
            {count > 0 ? `Lưu ${count} ủy quyền` : "Lưu"}
          </AsyncButton>
        </>
      }
    >
      <Spin spinning={catalogLoading}>
        {catalogEmpty ? (
          <Empty
            image={Empty.PRESENTED_IMAGE_SIMPLE}
            description="Chưa có chỉ tiêu – phương pháp nào đang hoạt động để ủy quyền."
          />
        ) : (
          <>
            <div className="competency-groupby">
              <Text>Nhóm theo:</Text>
              <Segmented
                value={groupBy}
                onChange={(v) => onGroupByChange(v as CompetencyGroupBy)}
                options={GROUP_BY_OPTIONS}
                style={{ width: 360 }}
                block
              />
            </div>

            <div className="competency-picker">
              <div className="competency-picker-nav">
                {panel.groups.map((g) => (
                  <div
                    key={g.id}
                    className={`competency-picker-nav-item${panel.current?.id === g.id ? " active" : ""}`}
                    onClick={() => onSelectGroup(g.id)}
                    title={g.name}
                  >
                    <span className="competency-picker-nav-name">{g.name}</span>
                    {g.selectedCount > 0 && <Tag color="blue">{g.selectedCount}</Tag>}
                  </div>
                ))}
              </div>

              <div className="competency-picker-body">
                {panel.current && (
                  <div className="competency-picker-head">
                    <Text strong>{panel.current.name}</Text>
                    {panel.freeKeys.length > 0 && (
                      <Button type="link" size="small" onClick={onToggleAllInGroup}>
                        {panel.allFreeSelected ? "Bỏ chọn tất cả" : "Chọn tất cả"}
                      </Button>
                    )}
                  </div>
                )}
                {panel.subGroups.map((sub) => (
                  <div key={sub.id} className="competency-picker-row">
                    <div className="competency-picker-row-name" title={sub.name}>
                      {sub.name}
                    </div>
                    <div className="competency-picker-row-leaves">
                      {sub.leaves.map((leaf) => (
                        <Checkbox
                          key={leaf.key}
                          checked={leaf.authorized || leaf.checked}
                          disabled={leaf.authorized}
                          onChange={() => onToggleItem(leaf.key)}
                        >
                          {leaf.label}
                          {leaf.authorized && <Text type="secondary"> (đã ủy quyền)</Text>}
                        </Checkbox>
                      ))}
                    </div>
                  </div>
                ))}
              </div>
            </div>

            <div className="competency-selected">
              <Text strong>Đã chọn ({count})</Text>
              {count === 0 ? (
                <div className="competency-selected-empty">
                  Chưa chọn mục nào. Chọn một nhóm bên trái, rồi tích các mục bên phải. Có thể chuyển nhóm hoặc đổi cách
                  nhóm mà vẫn giữ các mục đã chọn.
                </div>
              ) : (
                <div className="competency-selected-chips">
                  {selectedItems.map((item) => (
                    <span key={item.key} className="competency-chip">
                      {item.label}
                      <CloseOutlined className="competency-chip-remove" onClick={() => onToggleItem(item.key)} />
                    </span>
                  ))}
                </div>
              )}
            </div>
          </>
        )}

        <EvaluationFields form={form} handlers={formHandlers} evidenceHint="Tệp minh chứng áp dụng chung, không bắt buộc." />

        {error && <div className="competency-error-box">{error}</div>}
      </Spin>
    </Modal>
  );
};

export default AddCompetencyModal;
