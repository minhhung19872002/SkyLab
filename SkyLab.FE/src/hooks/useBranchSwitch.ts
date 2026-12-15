import { useCallback, useEffect, useRef, useState } from "react";
import { Modal, message } from "antd";
import { authService, type UserInfo } from "../services/authService";
import {
  ALL_BRANCHES,
  getStoredBranch,
  needsConcreteBranch,
  pickConcreteBranch,
  syncStoredBranchFromUser,
  USER_INFO_UPDATED_EVENT,
} from "../services/branchContext";
import {
  getPathAfterBranchSwitch,
  getUnsyncedWork,
  hasTestRequestDrafts,
  isCurrentSelection,
  switchBranch,
} from "../services/branchSwitchService";
import { STORAGE_KEYS } from "../constants/storage";
import { getApiErrorMessage } from "../utils/errorHandler";

interface UseBranchSwitchOptions {
  userInfo: UserInfo | null;
  onUserRefreshed: (user: UserInfo) => void;
}

const getTargetName = (user: UserInfo | null, target: string): string => {
  if (target === ALL_BRANCHES) return "Tất cả chi nhánh";
  return user?.branches?.find((b) => b.id === target)?.name ?? "chi nhánh đã chọn";
};

/**
 * Đổi chi nhánh làm việc từ header + giữ các tab đồng bộ chi nhánh.
 * - Chặn đổi khi còn thao tác offline chưa đồng bộ (sẽ bị đẩy nhầm sang chi nhánh mới).
 * - Tab khác đổi chi nhánh → tab này tải lại ở mục đang mở (trang chi tiết về danh sách).
 * - Phiên đăng nhập cũ (user chưa có thông tin chi nhánh) → lấy lại user từ BE một lần.
 */
export function useBranchSwitch({ userInfo, onUserRefreshed }: UseBranchSwitchOptions) {
  const [switching, setSwitching] = useState(false);
  const switchingRef = useRef(false);
  const legacyRefreshDoneRef = useRef(false);
  const autoSwitchTriedRef = useRef(false);

  // Tab khác vừa đổi chi nhánh → dữ liệu tab này đã thuộc chi nhánh cũ
  useEffect(() => {
    const handleStorage = (event: StorageEvent) => {
      if (event.key === STORAGE_KEYS.BRANCH_SWITCH_SIGNAL && event.newValue && !switchingRef.current) {
        // Tab đổi chi nhánh đã lưu user (quyền) của chi nhánh mới trước khi báo → kiểm tra quyền theo chi nhánh mới
        window.location.href = getPathAfterBranchSwitch();
      }
    };
    window.addEventListener("storage", handleStorage);
    return () => window.removeEventListener("storage", handleStorage);
  }, []);

  // Phiên đăng nhập từ trước khi có chi nhánh: user lưu trên máy thiếu branches
  useEffect(() => {
    if (!userInfo || legacyRefreshDoneRef.current) return;
    legacyRefreshDoneRef.current = true;

    if (userInfo.branches !== undefined) {
      if (!getStoredBranch()) syncStoredBranchFromUser(userInfo);
      return;
    }
    if (!navigator.onLine) return;

    // storeUserInfo bắn USER_INFO_UPDATED_EVENT → listener bên dưới cập nhật header
    void authService.refreshUserInfo();
  }, [userInfo]);

  // Chế độ "Tất cả chi nhánh" đang tắt nhưng phiên vẫn ở đó (phiên cũ / BE trả chi nhánh mặc định của admin)
  // → tự chuyển sang 1 chi nhánh cụ thể, không hỏi. Còn thao tác offline chưa đồng bộ thì để lần sau.
  useEffect(() => {
    if (!userInfo || autoSwitchTriedRef.current || switchingRef.current) return;
    if (!needsConcreteBranch(userInfo) || !navigator.onLine) return;
    const target = pickConcreteBranch(userInfo);
    if (!target) return;
    autoSwitchTriedRef.current = true;

    void (async () => {
      const work = await getUnsyncedWork();
      if (work.syncItems + work.fileUploads > 0) return;
      switchingRef.current = true;
      setSwitching(true);
      try {
        await switchBranch(target);
      } catch (error) {
        switchingRef.current = false;
        setSwitching(false);
        console.warn("[branch] Không tự chuyển được sang chi nhánh cụ thể", error);
      }
    })();
  }, [userInfo]);

  // User lưu trên máy đổi trong cùng tab (vd. sửa danh sách chi nhánh) → vẽ lại header
  useEffect(() => {
    const handleUpdated = () => {
      const stored = localStorage.getItem(STORAGE_KEYS.USER_INFO);
      if (!stored) return;
      try {
        onUserRefreshed(JSON.parse(stored) as UserInfo);
      } catch {
        // bỏ qua dữ liệu hỏng
      }
    };
    window.addEventListener(USER_INFO_UPDATED_EVENT, handleUpdated);
    return () => window.removeEventListener(USER_INFO_UPDATED_EVENT, handleUpdated);
  }, [onUserRefreshed]);

  const selectBranch = useCallback(
    async (target: string) => {
      if (switchingRef.current || isCurrentSelection(target)) return;

      if (!navigator.onLine) {
        message.warning("Cần có kết nối mạng để đổi chi nhánh.");
        return;
      }

      const work = await getUnsyncedWork();
      const unsynced = work.syncItems + work.fileUploads;
      if (unsynced > 0) {
        Modal.warning({
          title: "Chưa thể đổi chi nhánh",
          content: `Còn ${unsynced} thao tác làm offline chưa đồng bộ lên máy chủ ở chi nhánh hiện tại. Vui lòng đồng bộ xong (hoặc xử lý các mục lỗi) rồi mới đổi chi nhánh.`,
          okText: "Đã hiểu",
        });
        return;
      }

      const draftNotice = hasTestRequestDrafts()
        ? " Bản nháp phiếu yêu cầu chưa lưu trên máy này cũng sẽ bị xoá."
        : "";

      Modal.confirm({
        title: `Chuyển sang "${getTargetName(userInfo, target)}"?`,
        content: `Trang sẽ tải lại (đang xem chi tiết thì quay về danh sách), dữ liệu đang nhập dở chưa lưu sẽ mất.${draftNotice} Các tab khác đang mở cũng sẽ chuyển theo.`,
        okText: "Chuyển chi nhánh",
        cancelText: "Hủy",
        onOk: async () => {
          switchingRef.current = true;
          setSwitching(true);
          try {
            await switchBranch(target);
            // Trang đang tải lại — giữ trạng thái đang đổi
          } catch (error) {
            switchingRef.current = false;
            setSwitching(false);
            message.error(
              getApiErrorMessage(error, "Không chuyển được chi nhánh. Vui lòng thử lại.")
            );
          }
        },
      });
    },
    [userInfo]
  );

  return { switching, selectBranch };
}
