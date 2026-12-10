/**
 * BA 07/12: 1 bộ Phương pháp + Nền mẫu + Chỉ tiêu thuộc được nhiều "Tên dịch vụ" (giống nhóm chỉ tiêu P1),
 * dùng chung 1 ĐVT / 1 đơn giá / 1 HĐ phụ. Helper cho cây chọn chỉ tiêu (phiếu thử nghiệm, báo giá).
 */
export interface MemberServiceGroup {
  id: string;
  code?: string | null;
  name: string;
  isActive: boolean;
}

/** Dòng bảng giá có thông tin tên dịch vụ (tên chính + danh sách đầy đủ từ API) */
export interface ServiceGroupMemberInfo {
  serviceGroupId?: string | null;
  serviceGroupCode?: string | null;
  serviceGroupName?: string | null;
  serviceGroupIsActive?: boolean;
  /** Mọi tên dịch vụ của bộ (tên chính trước). BE cũ chưa trả → dùng tên chính */
  serviceGroups?: MemberServiceGroup[] | null;
}

const allServiceGroupsOf = (m: ServiceGroupMemberInfo): MemberServiceGroup[] => {
  if (m.serviceGroups && m.serviceGroups.length > 0) return m.serviceGroups;
  if (!m.serviceGroupId) return [];
  return [
    {
      id: m.serviceGroupId,
      code: m.serviceGroupCode,
      name: m.serviceGroupName || m.serviceGroupCode || "Dịch vụ",
      isActive: m.serviceGroupIsActive !== false,
    },
  ];
};

/**
 * Các nhánh "Dịch vụ" của cây chọn chứa dòng này: chỉ tên đang hoạt động; mọi tên đã ngừng → mọi tên
 * (dòng đó đã "Ngừng", chỉ còn hiện khi phiếu đang sửa chọn sẵn). Rỗng = "Chưa thuộc dịch vụ".
 */
export const treeServiceGroupsOf = (m: ServiceGroupMemberInfo): MemberServiceGroup[] => {
  const all = allServiceGroupsOf(m);
  const active = all.filter((g) => g.isActive);
  return active.length > 0 ? active : all;
};

/** Khóa nhánh "Dịch vụ" của dòng (noServiceKey = chưa thuộc dịch vụ) */
export const serviceKeysOf = (m: ServiceGroupMemberInfo, noServiceKey: string): string[] => {
  const groups = treeServiceGroupsOf(m);
  return groups.length > 0 ? groups.map((g) => g.id) : [noServiceKey];
};

/** Mọi tên dịch vụ của dòng — để tìm kiếm */
export const serviceGroupNamesOf = (m: ServiceGroupMemberInfo): string[] => allServiceGroupsOf(m).map((g) => g.name);
