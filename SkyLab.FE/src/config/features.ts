/**
 * Chế độ offline (PWA service worker cache, hàng đợi đồng bộ IndexedDB, đăng nhập offline, in offline).
 * Tạm TẮT theo yêu cầu BA vì hay dính cache cũ. Bật lại: đặt VITE_ENABLE_OFFLINE=true khi build.
 * Khi tắt: mọi thao tác gọi thẳng API, lỗi mạng báo lỗi luôn (không lưu tạm, không trả dữ liệu cache).
 * Hàng đợi offline còn sót trên máy người dùng (nếu có) vẫn được đồng bộ nốt.
 */
export const OFFLINE_ENABLED = import.meta.env.VITE_ENABLE_OFFLINE === "true";
