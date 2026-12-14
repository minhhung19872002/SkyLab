import React from 'react';
import { Button, Dropdown, Result } from 'antd';
import { DownOutlined } from '../../../components/common/Icon';
import type { BranchOption, ForbiddenReason } from './utils';

export interface ForbiddenViewProps {
  reason: ForbiddenReason;
  message: string;
  /** Có trang để quay về ở chi nhánh hiện tại */
  canGoHome: boolean;
  /** Các chi nhánh khác có thể chuyển sang (rỗng → ẩn nút đổi chi nhánh) */
  otherBranches: BranchOption[];
  switching: boolean;
  onGoHome: () => void;
  onSelectBranch: (value: string) => void;
  onLogout: () => void;
}

const ForbiddenView: React.FC<ForbiddenViewProps> = ({
  reason,
  message,
  canGoHome,
  otherBranches,
  switching,
  onGoHome,
  onSelectBranch,
  onLogout,
}) => (
  <div
    style={{
      display: 'flex',
      justifyContent: 'center',
      alignItems: 'center',
      minHeight: '100vh',
      padding: 16,
      backgroundColor: '#f0f2f5',
    }}
  >
    <Result
      status="403"
      title="403"
      subTitle={<div style={{ maxWidth: 480, margin: '0 auto' }}>{message}</div>}
      extra={
        <div style={{ display: 'flex', flexWrap: 'wrap', justifyContent: 'center', gap: 8 }}>
          {canGoHome && (
            <Button type="primary" onClick={onGoHome}>
              Về trang chủ
            </Button>
          )}
          {otherBranches.length > 0 && (
            <Dropdown
              trigger={['click']}
              disabled={switching}
              menu={{
                items: otherBranches.map((branch) => ({ key: branch.value, label: branch.label })),
                onClick: ({ key }) => onSelectBranch(key),
              }}
            >
              <Button type={canGoHome ? 'default' : 'primary'} loading={switching}>
                Chuyển chi nhánh <DownOutlined />
              </Button>
            </Dropdown>
          )}
          <Button onClick={onLogout}>{reason === 'session' ? 'Đăng nhập lại' : 'Đăng xuất'}</Button>
        </div>
      }
    />
  </div>
);

export default ForbiddenView;
