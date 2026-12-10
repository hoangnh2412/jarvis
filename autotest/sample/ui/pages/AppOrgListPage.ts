import { SamplePage } from './SamplePage';

/**
 * `OrgListPage` (modules/orgs) trên shell App (`/app/orgs`) — ORG-AC-026..034: quản trị tenant tự
 * tạo/sửa/khoá Org trong nhánh tenant đang làm việc. Khác `OrgListPage.ts` (Platform, chỉ đọc + lọc):
 * trang này thao tác ghi qua `AppOrgController` mới.
 *
 * Nhãn/text lấy từ `modules/orgs/frontend/src/features/org/localization/vi.ts` — đổi văn án ở đó thì
 * sửa theo đây. Nút "Thêm organization" dùng chung chữ cho cả nút mở dialog và nút submit tạo — phải
 * scope theo dialog (role `dialog` + tiêu đề) để không bấm nhầm.
 */
export const APP_ORG_ADMIN_TEXT = {
  openCreate: 'Thêm organization',
  createDialogTitle: 'Tạo organization',
  editDialogTitle: 'Cập nhật organization',
  submitEdit: 'Lưu',
  /**
   * `/app/orgs` không truyền `content` cho `OrgListPage` → render qua `AdminList` mặc định
   * (`frameworks/frontend/src/common/AdminList.tsx`), KHÔNG phải `OrgTable` — hai nơi đặt `aria-label`
   * khác nhau cho nút mở menu dòng: `AdminList` dùng `"Thao tác dòng"`, `OrgTable` dùng `"Thao tác"`.
   */
  rowActionsTrigger: 'Thao tác dòng',
  editAction: 'Sửa',
  lockWriteAction: 'Chỉ đọc',
  lockNoneAction: 'Bỏ khoá',
  /** Bỏ dấu `?` có chủ đích — so khớp chứa (không `exact`) với tiêu đề thật "Đổi mức khoá organization?". */
  confirmLockDialogTitlePrefix: 'Đổi mức khoá organization',
  confirmLockButton: 'Đổi mức khoá',
} as const;

export const APP_ORG_FORM_SELECTORS = {
  code: '#org-code',
  name: '#org-name',
  adminUsername: '#org-admin-username',
  adminPassword: '#org-admin-password',
} as const;

export type CreateAppOrgInput = {
  code: string;
  name: string;
  adminUsername: string;
  adminPassword: string;
};

export class AppOrgListPage extends SamplePage {
  /** Trang đã tải: nút "Thêm organization" (mở dialog) hiện — chỉ hiện khi `canManage` (site App ghi được). */
  async expectLoaded(): Promise<void> {
    await this.driver.waitForRole('button', APP_ORG_ADMIN_TEXT.openCreate);
  }

  /** Mở dialog Tạo, điền form, submit — dialog tự đóng khi thành công (ORG-AC-026). */
  async createOrg(input: CreateAppOrgInput): Promise<void> {
    await this.driver.clickRoleExact('button', APP_ORG_ADMIN_TEXT.openCreate);
    await this.driver.waitForRole('dialog', APP_ORG_ADMIN_TEXT.createDialogTitle);
    await this.driver.fill(APP_ORG_FORM_SELECTORS.code, input.code);
    await this.driver.fill(APP_ORG_FORM_SELECTORS.name, input.name);
    await this.driver.fill(APP_ORG_FORM_SELECTORS.adminUsername, input.adminUsername);
    await this.driver.fill(APP_ORG_FORM_SELECTORS.adminPassword, input.adminPassword);
    // Scope theo dialog: nút submit tạo dùng chung chữ "Thêm organization" với nút mở dialog.
    await this.driver.clickRoleWithin(
      'dialog',
      APP_ORG_ADMIN_TEXT.createDialogTitle,
      'button',
      APP_ORG_ADMIN_TEXT.openCreate,
    );
  }

  /**
   * Dòng bảng chứa `rowText` (vd. mã Org, hoặc tên mới sau khi sửa) đang hiện. Dùng `expectVisibleText`
   * nền tảng (không qua `waitForRole('row', …)`) — accessible name của `<tr>` nối cả text nút "Thao tác"
   * nên so khớp `exact` qua `waitForRole` sẽ không bao giờ trúng.
   */
  async expectRowVisible(rowText: string): Promise<void> {
    await this.driver.expectVisibleText(rowText);
  }

  /**
   * Đúng dòng khớp `rowText` (vd. mã Org cố định suốt test) có chứa `innerText` không — assert chính
   * xác hơn `expectRowVisible` khi nhiều dòng khác có thể cùng trạng thái (vd. cùng badge "Chỉ đọc").
   */
  async expectRowContains(rowText: string, innerText: string): Promise<void> {
    const found = await this.driver.rowContainsText(rowText, innerText);
    if (!found) {
      throw new Error(`Dòng khớp "${rowText}" không chứa "${innerText}"`);
    }
  }

  /** Mở menu "Thao tác" của dòng khớp `rowText`, bấm `actionLabel` (Sửa / mức khoá). */
  private async openRowAction(rowText: string, actionLabel: string): Promise<void> {
    await this.driver.clickRoleWithin('row', rowText, 'button', APP_ORG_ADMIN_TEXT.rowActionsTrigger);
    // Menu portal ra ngoài DOM dòng bảng — bấm toàn trang, chỉ một menu đang mở tại một thời điểm.
    await this.driver.clickRoleExact('button', actionLabel);
  }

  /** Mở dialog Sửa của dòng khớp `rowText`, đổi tên, submit (ORG-AC-029). Mã không đổi được (98309, `codeReadOnly`). */
  async editName(rowText: string, newName: string): Promise<void> {
    await this.openRowAction(rowText, APP_ORG_ADMIN_TEXT.editAction);
    await this.driver.waitForRole('dialog', APP_ORG_ADMIN_TEXT.editDialogTitle);
    await this.driver.fill(APP_ORG_FORM_SELECTORS.name, newName);
    await this.driver.clickRoleWithin(
      'dialog',
      APP_ORG_ADMIN_TEXT.editDialogTitle,
      'button',
      APP_ORG_ADMIN_TEXT.submitEdit,
    );
  }

  /** Đổi mức khoá dòng khớp `rowText` qua menu + `ConfirmDialog` (ORG-AC-031/032). */
  async changeLock(rowText: string, action: 'write' | 'none'): Promise<void> {
    const label = action === 'write' ? APP_ORG_ADMIN_TEXT.lockWriteAction : APP_ORG_ADMIN_TEXT.lockNoneAction;
    await this.openRowAction(rowText, label);
    await this.driver.clickRoleWithin(
      'dialog',
      APP_ORG_ADMIN_TEXT.confirmLockDialogTitlePrefix,
      'button',
      APP_ORG_ADMIN_TEXT.confirmLockButton,
    );
  }
}
