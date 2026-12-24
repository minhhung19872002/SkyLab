import React, { useCallback, useEffect, useLayoutEffect, useRef } from "react";
import {
  WORK_PANEL_EDGE_MARGIN,
  WorkPanelPosition,
  clampPosition,
  parseStoredPosition,
  toAnchoredPosition,
} from "../components/WorkPanel/utils";

/**
 * Kéo thả khung nổi "Việc cần làm" (nắm header khi mở / nắm nút tròn khi thu gọn).
 *
 * Tối ưu cho máy yếu: trong lúc kéo KHÔNG setState → React không render lại;
 * chỉ ghi `transform: translate3d` (compositor, không layout/paint lại) tối đa 1 lần / frame.
 * Thả tay mới ghi vị trí thật (left/right/top/bottom) + localStorage đúng 1 lần.
 */

const POSITION_STORAGE_KEY = "workPanel.position";
// Di chuyển dưới ngưỡng này coi là bấm, không phải kéo
const DRAG_THRESHOLD_PX = 4;
const DRAG_HANDLE_SELECTOR = "[data-work-panel-drag]";
const INTERACTIVE_SELECTOR = "button, a, input, textarea, select, [role='tab'], [role='button']";
const DRAGGING_CLASS = "work-panel-root--dragging";
// Ngay sau khi thả: tắt transition (hover nhấc nút, bóng đổ) để khung đứng yên tại chỗ, không "trượt"
const SETTLING_CLASS = "work-panel-root--settling";

const getViewport = () => ({ width: document.documentElement.clientWidth, height: document.documentElement.clientHeight });

const readStoredPosition = (): WorkPanelPosition | null => {
  try {
    return parseStoredPosition(localStorage.getItem(POSITION_STORAGE_KEY));
  } catch {
    return null;
  }
};

const writeStoredPosition = (position: WorkPanelPosition | null) => {
  try {
    if (position) localStorage.setItem(POSITION_STORAGE_KEY, JSON.stringify(position));
    else localStorage.removeItem(POSITION_STORAGE_KEY);
  } catch {
    // localStorage bị chặn: chỉ mất ghi nhớ vị trí
  }
};

/** Ghi vị trí vào style; null → bỏ inline style, dùng góc mặc định trong CSS */
const applyPosition = (element: HTMLElement, position: WorkPanelPosition | null) => {
  const style = element.style;
  if (!position) {
    style.left = style.right = style.top = style.bottom = "";
    return;
  }
  const clamped = clampPosition(position, { width: element.offsetWidth, height: element.offsetHeight }, getViewport());
  style.left = clamped.horizontal === "left" ? `${clamped.x}px` : "auto";
  style.right = clamped.horizontal === "right" ? `${clamped.x}px` : "auto";
  style.top = clamped.vertical === "top" ? `${clamped.y}px` : "auto";
  style.bottom = clamped.vertical === "bottom" ? `${clamped.y}px` : "auto";
};

/** Nhấn vào vùng nắm (không phải nút/ô nhập bên trong nó) → trả về vùng nắm */
const findDragHandle = (target: EventTarget | null): HTMLElement | null => {
  if (!(target instanceof Element)) return null;
  const handle = target.closest<HTMLElement>(DRAG_HANDLE_SELECTOR);
  if (!handle) return null;
  const interactive = target.closest(INTERACTIVE_SELECTOR);
  if (interactive && interactive !== handle && handle.contains(interactive)) return null;
  return handle;
};

// Chặn đúng 1 cú click phát sinh ngay sau khi thả (để kéo nút tròn không bị mở khung)
const swallowNextClick = () => {
  const swallow = (event: MouseEvent) => {
    event.stopPropagation();
    event.preventDefault();
  };
  window.addEventListener("click", swallow, { capture: true, once: true });
  window.setTimeout(() => window.removeEventListener("click", swallow, true), 0);
};

export interface WorkPanelDragHandlers {
  onPointerDown: (event: React.PointerEvent<HTMLElement>) => void;
  onDoubleClick: (event: React.MouseEvent<HTMLElement>) => void;
}

/**
 * @param rootRef phần tử position: fixed bọc cả khung + nút tròn
 * @param mounted khung đang hiển thị (để gắn lại theo dõi cỡ khi phần tử được tạo lại)
 */
export function useWorkPanelDrag(rootRef: React.RefObject<HTMLElement>, mounted: boolean): WorkPanelDragHandlers {
  const positionRef = useRef<WorkPanelPosition | null>(readStoredPosition());
  const cleanupDragRef = useRef<(() => void) | null>(null);

  // Áp vị trí trước khi vẽ (không nháy) + kẹp lại khi khung đổi cỡ (mở/thu gọn, chữ to, tải xong
  // dữ liệu) hoặc cửa sổ đổi cỡ. ResizeObserver chạy trước paint của cùng frame → không giật.
  useLayoutEffect(() => {
    const element = rootRef.current;
    if (!mounted || !element) return;
    const reapply = () => {
      if (!element.classList.contains(DRAGGING_CLASS)) applyPosition(element, positionRef.current);
    };
    reapply();

    let frame = 0;
    const onWindowResize = () => {
      if (frame) return;
      frame = window.requestAnimationFrame(() => {
        frame = 0;
        reapply();
      });
    };
    window.addEventListener("resize", onWindowResize);
    const observer = typeof ResizeObserver !== "undefined" ? new ResizeObserver(reapply) : null;
    observer?.observe(element);

    return () => {
      window.removeEventListener("resize", onWindowResize);
      observer?.disconnect();
      if (frame) window.cancelAnimationFrame(frame);
    };
  }, [rootRef, mounted]);

  // Rời trang / tắt khung giữa lúc kéo → gỡ listener
  useEffect(() => () => cleanupDragRef.current?.(), []);

  const onPointerDown = useCallback(
    (event: React.PointerEvent<HTMLElement>) => {
      const root = rootRef.current;
      if (!root || !event.isPrimary || (event.pointerType === "mouse" && event.button !== 0)) return;
      const handle = findDragHandle(event.target);
      if (!handle) return;
      // Chuột: chặn bôi đen chữ khi kéo header (bấm vẫn sinh click bình thường)
      if (event.pointerType === "mouse") event.preventDefault();

      cleanupDragRef.current?.();
      const pointerId = event.pointerId;
      const startX = event.clientX;
      const startY = event.clientY;
      const startRect = root.getBoundingClientRect();
      let dragging = false;
      let bounds = { minX: 0, maxX: 0, minY: 0, maxY: 0 };
      let dx = 0;
      let dy = 0;
      let lastX = startX;
      let lastY = startY;
      let viewport = getViewport();
      let frame = 0;
      const clampX = (value: number) => Math.min(Math.max(value, bounds.minX), Math.max(bounds.minX, bounds.maxX));
      const clampY = (value: number) => Math.min(Math.max(value, bounds.minY), Math.max(bounds.minY, bounds.maxY));

      // Gọi trực tiếp lúc thả thì phải huỷ frame đang chờ: nếu không, frame đó chạy SAU khi đã dọn
      // → gắn lại transform lên vị trí mới → khung bị dịch thêm 1 quãng kéo (kéo nhanh = văng khỏi màn hình)
      const paint = () => {
        if (frame) window.cancelAnimationFrame(frame);
        frame = 0;
        root.style.transform = `translate3d(${dx}px, ${dy}px, 0)`;
      };

      const startDragging = () => {
        dragging = true;
        try {
          handle.setPointerCapture(pointerId); // kéo ra ngoài cửa sổ / qua iframe vẫn nhận
        } catch {
          // pointer đã kết thúc
        }
        viewport = getViewport();
        bounds = {
          minX: WORK_PANEL_EDGE_MARGIN - startRect.left,
          maxX: viewport.width - WORK_PANEL_EDGE_MARGIN - (startRect.left + startRect.width),
          minY: WORK_PANEL_EDGE_MARGIN - startRect.top,
          maxY: viewport.height - WORK_PANEL_EDGE_MARGIN - (startRect.top + startRect.height),
        };
        // Neo tạm theo trái/trên tại chỗ đang đứng, rồi chỉ dịch bằng transform
        const style = root.style;
        style.left = `${startRect.left}px`;
        style.top = `${startRect.top}px`;
        style.right = style.bottom = "auto";
        root.classList.add(DRAGGING_CLASS);
      };

      // Cộng dồn từng bước rồi kẹp tại mép: chạm mép thì dừng, đảo chiều là đi theo ngay.
      // Toạ độ chuột kẹp trong màn hình: ra ngoài cửa sổ rồi quay vào không bị lệch/nhảy.
      const track = (pointerEvent: PointerEvent) => {
        const pointerX = Math.min(Math.max(pointerEvent.clientX, 0), viewport.width);
        const pointerY = Math.min(Math.max(pointerEvent.clientY, 0), viewport.height);
        dx = clampX(dx + pointerX - lastX);
        dy = clampY(dy + pointerY - lastY);
        lastX = pointerX;
        lastY = pointerY;
      };

      const onMove = (moveEvent: PointerEvent) => {
        if (moveEvent.pointerId !== pointerId) return;
        // Đã nhả chuột ở ngoài cửa sổ mà không nhận được pointerup → kết thúc luôn, không kéo tiếp
        if (moveEvent.pointerType === "mouse" && moveEvent.buttons === 0) {
          finish(moveEvent);
          return;
        }
        if (!dragging) {
          if (
            Math.abs(moveEvent.clientX - startX) < DRAG_THRESHOLD_PX &&
            Math.abs(moveEvent.clientY - startY) < DRAG_THRESHOLD_PX
          ) {
            return;
          }
          startDragging();
        }
        moveEvent.preventDefault();
        track(moveEvent);
        if (!frame) frame = window.requestAnimationFrame(paint);
      };

      const finish = (endEvent: PointerEvent | FocusEvent) => {
        if (endEvent instanceof PointerEvent && endEvent.pointerId !== pointerId) return;
        // Khung bị gỡ khỏi DOM giữa lúc kéo (tắt khung / đổi trang) → không lưu vị trí rác
        if (dragging && root.isConnected) {
          // Lấy vị trí thật đang hiển thị (đã gồm transform): khung có thể đổi cỡ giữa lúc kéo
          // (vd dữ liệu vừa tải xong → nút tròn rộng ra) nên không dùng cỡ lúc bắt đầu kéo
          // Vẩy nhanh: toạ độ lúc nhả có thể khác lần move cuối → lấy đúng chỗ nhả tay
          if (endEvent.type === "pointerup") track(endEvent as PointerEvent);
          paint();
          const rect = root.getBoundingClientRect();
          const position = toAnchoredPosition(
            { left: rect.left, top: rect.top, width: rect.width, height: rect.height },
            getViewport()
          );
          positionRef.current = position;
          writeStoredPosition(position);
          if (endEvent.type === "pointerup") swallowNextClick();
        }
        cleanup(); // bỏ transform + áp vị trí mới trong cùng 1 frame
      };

      // lostpointercapture nổi bọt: chỉ tính khi chính vùng nắm mất capture (cảm ứng tự capture vào
      // phần tử con lúc chạm → chuyển sang vùng nắm cũng sinh sự kiện này ở phần tử con)
      const onLostCapture = (lostEvent: PointerEvent) => {
        if (dragging && lostEvent.target === handle) finish(lostEvent);
      };

      const cleanup = () => {
        cleanupDragRef.current = null;
        window.removeEventListener("pointermove", onMove);
        window.removeEventListener("pointerup", finish);
        window.removeEventListener("pointercancel", finish);
        window.removeEventListener("blur", finish);
        handle.removeEventListener("lostpointercapture", onLostCapture);
        if (frame) window.cancelAnimationFrame(frame);
        frame = 0;
        root.style.transform = "";
        if (dragging) {
          root.classList.add(SETTLING_CLASS);
          // 2 frame: frame đầu áp style mới khi chưa có transition, frame sau mới bật lại
          window.requestAnimationFrame(() =>
            window.requestAnimationFrame(() => root.classList.remove(SETTLING_CLASS))
          );
        }
        root.classList.remove(DRAGGING_CLASS);
        if (handle.hasPointerCapture?.(pointerId)) handle.releasePointerCapture(pointerId);
        if (dragging) applyPosition(root, positionRef.current);
      };

      cleanupDragRef.current = cleanup;
      window.addEventListener("pointermove", onMove, { passive: false });
      window.addEventListener("pointerup", finish);
      window.addEventListener("pointercancel", finish);
      // Mất capture mà không có pointerup (trình duyệt/extension cướp chuột) hoặc Alt+Tab giữa lúc kéo
      // → kết thúc tại chỗ, không để khung kẹt ở trạng thái đang kéo
      window.addEventListener("blur", finish);
      handle.addEventListener("lostpointercapture", onLostCapture);
    },
    [rootRef]
  );

  // Nhấp đúp vào vùng nắm → về góc mặc định (phải dưới)
  const onDoubleClick = useCallback(
    (event: React.MouseEvent<HTMLElement>) => {
      const root = rootRef.current;
      if (!root || !findDragHandle(event.target) || !positionRef.current) return;
      positionRef.current = null;
      applyPosition(root, null);
      writeStoredPosition(null);
    },
    [rootRef]
  );

  return { onPointerDown, onDoubleClick };
}
