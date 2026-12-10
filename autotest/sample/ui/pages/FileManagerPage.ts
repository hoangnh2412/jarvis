import { SamplePage } from './SamplePage';

/** `FilesPage` (modules/files → FileManagerPage của kit) trên shell App (`/app/files`). Trang App (ADR realm-scope-lock §5.1). */
export class FileManagerPage extends SamplePage {
  async expectLoaded(): Promise<void> {
    await this.driver.expectVisibleText('Upload files');
  }
}
