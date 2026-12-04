import { useEffect, useMemo, useState } from "react";
import { userService, UserLookupDto } from "../../../services/userService";

/** Trường lịch sử thay đổi lưu ID người dùng (Người phụ trách / Giám đốc) */
const USER_ID_FIELDS = ["supervisorid", "directorid"];
const GUID_RE = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

export const UNKNOWN_USER_NAME = "(Không xác định)";

export const isUserIdField = (fieldName?: string): boolean =>
  !!fieldName && USER_ID_FIELDS.includes(fieldName.toLowerCase());

const fullNameOf = (user: UserLookupDto): string =>
  [user.surname, user.name].filter(Boolean).join(" ").trim() || user.userName;

interface ChangeLike {
  fieldName?: string;
  oldValue?: unknown;
  newValue?: unknown;
}

/**
 * Tra họ tên cho các ID người dùng trong lịch sử thay đổi.
 * Dùng users/lookup/by-ids (không lọc tài khoản đang hoạt động) nên người đã bị khóa vẫn ra tên.
 * Trả về null khi chưa tra xong / tra lỗi → nơi hiển thị giữ giá trị gốc.
 */
export const useChangeUserNames = (changes: ChangeLike[]): Record<string, string> | null => {
  const idsKey = useMemo(() => {
    const ids = new Set<string>();
    changes.forEach((c) => {
      if (!isUserIdField(c.fieldName)) return;
      [c.oldValue, c.newValue].forEach((v) => {
        if (typeof v === "string" && GUID_RE.test(v)) ids.add(v.toLowerCase());
      });
    });
    return [...ids].sort().join(",");
  }, [changes]);

  const [names, setNames] = useState<Record<string, string> | null>(null);

  useEffect(() => {
    if (!idsKey) {
      setNames({});
      return;
    }
    let cancelled = false;
    setNames(null);
    userService
      .getLookupByIds(idsKey.split(","))
      .then((users) => {
        if (cancelled) return;
        const map: Record<string, string> = {};
        users.forEach((u) => {
          map[u.id.toLowerCase()] = fullNameOf(u);
        });
        setNames(map);
      })
      .catch((error) => {
        console.error("Error loading user names:", error);
      });
    return () => {
      cancelled = true;
    };
  }, [idsKey]);

  return names;
};

/** Hiển thị tên cho ID người dùng; chưa tra được thì giữ nguyên giá trị */
export const resolveUserIdValue = (value: string, names: Record<string, string> | null): string => {
  if (!names || !GUID_RE.test(value)) return value;
  return names[value.toLowerCase()] || UNKNOWN_USER_NAME;
};
