/**
 * Nền avatar chữ cái theo Sky Lab DS: 6 tông nhạt, chữ luôn n-900 (≥ 9,9:1).
 * Không dùng danger-bg (dễ hiểu nhầm là lỗi) và không dùng chữ trắng.
 */
export const AVATAR_TONES = [
  "var(--sky-100)",
  "var(--pending-bg)",
  "var(--success-bg)",
  "var(--warning-bg)",
  "var(--n-100)",
  "var(--sky-200)",
] as const;

export const AVATAR_TEXT = "var(--n-900)";

/**
 * Màu nền cố định theo tên (băm chuỗi), nên một người luôn cùng một màu
 * dù danh sách sắp xếp hay lọc thế nào.
 */
export const getAvatarTone = (key: string): string => {
  let hash = 0;
  for (let i = 0; i < key.length; i++) {
    hash = (hash * 31 + key.charCodeAt(i)) | 0;
  }
  return AVATAR_TONES[Math.abs(hash) % AVATAR_TONES.length];
};
