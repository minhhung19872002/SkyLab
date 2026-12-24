import { useCallback, useEffect, useRef, useState } from "react";
import testingService from "../../services/testingService";
import type { TestingFilesDto } from "../../types/testing";

/**
 * Dữ liệu "Tài liệu thử nghiệm" của 1 công việc (tài liệu + hình trước/sau TN, lưu chung 1 chỗ).
 * Trang cha giữ hook này để vừa đếm trên nút của từng mẫu, vừa truyền cho drawer.
 */
export function useTestingFiles(taskId?: string) {
  const [files, setFiles] = useState<TestingFilesDto | null>(null);
  const [loading, setLoading] = useState(false);
  // Bỏ kết quả của lần gọi cũ khi đã có lần gọi mới hơn (đổi task / reload liên tiếp)
  const requestRef = useRef(0);

  const reload = useCallback(async () => {
    if (!taskId) return;
    const requestId = ++requestRef.current;
    setLoading(true);
    try {
      const data = await testingService.getTestingFiles(taskId);
      if (requestId === requestRef.current) setFiles(data);
    } catch (err) {
      // Không chặn trang chính; drawer hiện trạng thái trống
      console.error("Failed to load testing files:", err);
    } finally {
      if (requestId === requestRef.current) setLoading(false);
    }
  }, [taskId]);

  useEffect(() => {
    setFiles(null);
    reload();
  }, [reload]);

  return { files, loading, reload };
}
