import React, { useMemo, useState } from "react";
import { CloseOutlined, PlusOutlined, SearchOutlined } from "@ant-design/icons";
import type { UserLookupDto } from "../../../../services/userService";
import "./TechnicalManagerPicker.css";

/**
 * Chọn nhiều Quản lý kỹ thuật — 2 cột: "Người dùng" (bấm + để thêm) | "Đã chọn" (bấm × để bỏ).
 * Dùng trong Form.Item như control thường: value/onChange là mảng user id, thứ tự = thứ tự chọn.
 */
export interface TechnicalManagerPickerProps {
  value?: string[];
  onChange?: (value: string[]) => void;
  users: UserLookupDto[];
  /** Tên (id → tên) của các QLKT đang gán, dùng khi user không còn trong `users` */
  knownNames?: Record<string, string>;
  disabled?: boolean;
}

/** displayName từ API đã là "Họ tên (username)" → tách họ tên riêng để username chỉ hiện 1 lần (màu xám) */
const UserLabel: React.FC<{ user: UserLookupDto }> = ({ user }) => {
  const fullName = `${user.surname ?? ""} ${user.name ?? ""}`.trim();
  if (!fullName) return <>{user.userName}</>;
  return (
    <>
      {fullName} <span className="tm-picker__username">({user.userName})</span>
    </>
  );
};

const normalize = (text: string) =>
  text.normalize("NFD").replace(/[̀-ͯ]/g, "").replace(/đ/g, "d").replace(/Đ/g, "D").toLowerCase();

const TechnicalManagerPicker: React.FC<TechnicalManagerPickerProps> = ({
  value,
  onChange,
  users,
  knownNames,
  disabled,
}) => {
  const [query, setQuery] = useState("");
  const selectedIds = useMemo(() => value ?? [], [value]);
  const userById = useMemo(() => new Map(users.map((u) => [u.id, u])), [users]);

  const available = useMemo(() => {
    const selected = new Set(selectedIds);
    const q = normalize(query.trim());
    return users.filter(
      (u) =>
        !selected.has(u.id) &&
        (!q || normalize(u.displayName ?? "").includes(q) || normalize(u.userName ?? "").includes(q)),
    );
  }, [users, selectedIds, query]);

  const emit = (next: string[]) => onChange?.(next);
  const add = (id: string) => emit([...selectedIds, id]);
  const remove = (id: string) => emit(selectedIds.filter((x) => x !== id));
  const addAll = () => emit([...selectedIds, ...available.map((u) => u.id)]);
  const clearAll = () => emit([]);

  return (
    <div className={`tm-picker${disabled ? " tm-picker--disabled" : ""}`}>
      <div className="tm-picker__box">
        <div className="tm-picker__header">
          <span className="tm-picker__title">Người dùng</span>
          <button
            type="button"
            className="tm-picker__link"
            onClick={addAll}
            disabled={disabled || available.length === 0}
          >
            Thêm tất cả
          </button>
        </div>
        <div className="tm-picker__search">
          <SearchOutlined className="tm-picker__search-icon" />
          <input
            aria-label="Tìm người dùng"
            value={query}
            onChange={(e) => setQuery(e.target.value)}
            placeholder="Tìm theo tên hoặc tài khoản"
            disabled={disabled}
          />
        </div>
        <div className="tm-picker__list tm-picker__list--available">
          {available.map((u) => (
            <button
              type="button"
              key={u.id}
              className="tm-picker__item tm-picker__item--available"
              onClick={() => add(u.id)}
              disabled={disabled}
              aria-label={`Thêm ${u.displayName}`}
            >
              <span className="tm-picker__name">
                <UserLabel user={u} />
              </span>
              <PlusOutlined className="tm-picker__add-icon" />
            </button>
          ))}
          {available.length === 0 && <div className="tm-picker__empty">Không có người dùng phù hợp</div>}
        </div>
      </div>

      <div className="tm-picker__box tm-picker__box--selected">
        <div className="tm-picker__header tm-picker__header--selected">
          <span className="tm-picker__title tm-picker__title--selected">Đã chọn ({selectedIds.length})</span>
          {selectedIds.length > 0 && (
            <button type="button" className="tm-picker__link" onClick={clearAll} disabled={disabled}>
              Bỏ chọn tất cả
            </button>
          )}
        </div>
        <div className="tm-picker__list">
          {selectedIds.map((id) => {
            const user = userById.get(id);
            // Không có trong lookup (đã khóa / không còn thuộc chi nhánh) → hiện tên BE trả về, đánh dấu ngừng
            const fallbackName = knownNames?.[id] ?? "(Không xác định)";
            const displayName = user?.displayName ?? fallbackName;
            return (
              <div key={id} className="tm-picker__item tm-picker__item--selected">
                <span className="tm-picker__name">
                  {user ? (
                    <UserLabel user={user} />
                  ) : (
                    <>
                      {fallbackName} <span className="tm-picker__username">(Ngừng)</span>
                    </>
                  )}
                </span>
                <button
                  type="button"
                  className="tm-picker__remove"
                  onClick={() => remove(id)}
                  disabled={disabled}
                  aria-label={`Bỏ chọn ${displayName}`}
                >
                  <CloseOutlined />
                </button>
              </div>
            );
          })}
          {selectedIds.length === 0 && (
            <div className="tm-picker__empty">Chưa chọn ai. Bấm dấu + ở cột bên trái để thêm.</div>
          )}
        </div>
      </div>
    </div>
  );
};

export default TechnicalManagerPicker;
