import type { IBrowserDriver } from '@jarvis/autotest';

/**
 * Vai trò ARIA mà page object của sample dùng — chọn theo role + tên hiển thị (ổn định hơn class CSS).
 * `dialog` (PrimeReact `Dialog.Root`, tự set `role="dialog"` + `aria-labelledby` trỏ `Dialog.Title`) và
 * `row` (`<tr>` của `<table>` native — accessible name = nối toàn bộ text các ô) dùng làm phạm vi quét
 * qua `clickRoleWithin`, không bấm trực tiếp.
 */
export type SampleAriaRole = 'button' | 'link' | 'heading' | 'combobox' | 'textbox' | 'alert' | 'dialog' | 'row';

/** Vai trò ARIA dùng làm phạm vi quét (không phải đích bấm trực tiếp). */
export type SampleAriaScopeRole = 'dialog' | 'row';

export interface RoleTarget {
  role: SampleAriaRole;
  name: string;
}

/**
 * Port trình duyệt mở rộng cho sample (engine-agnostic) — bổ sung những thao tác `IBrowserDriver` của core chưa có:
 * chọn option, so tên role chính xác, đếm phần tử, reload, đọc localStorage.
 * Không sửa core cho nhu cầu riêng của sample (core/README.md › Mở rộng sản phẩm).
 */
export interface SampleBrowserDriver extends IBrowserDriver {
  /** Chọn option theo `value` của `<select>` — chờ option xuất hiện (danh mục nạp bất đồng bộ). */
  selectOption(selector: string, value: string): Promise<void>;
  /** Click phần tử đầu tiên khớp role + tên chính xác (bỏ qua phần tử `aria-hidden`). */
  clickRoleExact(role: SampleAriaRole, name: string): Promise<void>;
  /** Chờ phần tử khớp role + tên chính xác hiện ra. */
  waitForRole(role: SampleAriaRole, name: string, timeoutMs?: number): Promise<void>;
  /** Có phần tử khớp role + tên chính xác đang hiện không (không chờ). */
  isRoleVisible(role: SampleAriaRole, name: string): Promise<boolean>;
  /** Số phần tử khớp role + tên chính xác trong cây accessibility. */
  countRole(role: SampleAriaRole, name: string): Promise<number>;
  /** Chờ tới khi một trong các đích hiện ra; trả chỉ số đích hiện trước (theo thứ tự truyền vào). */
  waitForFirstVisible(targets: readonly RoleTarget[], timeoutMs?: number): Promise<number>;
  /**
   * Bấm phần tử role+tên chính xác, quét **bên trong** phạm vi khớp `scopeRole` + `scopeName` (so khớp chứa,
   * không cần chính xác — ví dụ tên dialog hoặc nội dung một dòng bảng). Dùng khi cùng tên hiện ở nhiều nơi
   * (nút mở dialog và nút submit cùng chữ), hoặc nhiều dòng bảng dùng chung một nút thao tác ẩn danh.
   */
  clickRoleWithin(
    scopeRole: SampleAriaScopeRole,
    scopeName: string,
    role: SampleAriaRole,
    name: string,
  ): Promise<void>;
  /**
   * Dòng bảng khớp `rowText` (so khớp chứa) có đang chứa `innerText` không — dùng assert đúng dòng
   * thay vì `expectVisibleText` toàn trang (tránh trùng với dòng khác cùng trạng thái, vd. cùng "Chỉ đọc").
   */
  rowContainsText(rowText: string, innerText: string): Promise<boolean>;
  reload(): Promise<void>;
  /** `pathname` của URL hiện tại (không query/hash). */
  pathname(): string;
  readLocalStorage(key: string): Promise<string | null>;
}
