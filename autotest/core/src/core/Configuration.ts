export interface Configuration {
  baseUrl: string;
  auth: Record<string, string>;
  env?: Record<string, string>;
}

/** Biến môi trường duy nhất cấp baseUrl — không có chuỗi biến thay nhau (BASE_URL, WEB_URL…). */
export const BASE_URL_ENV = 'AUTOTEST_BASE_URL';

/**
 * Nạp cấu hình: `overrides` do code gọi truyền tường minh; không truyền thì đọc đúng một biến {@link BASE_URL_ENV}.
 * Không có giá trị mặc định — thiếu thì {@link assertConfigurationReady} báo lỗi.
 */
export function loadConfiguration(overrides?: Partial<Configuration>): Configuration {
  return {
    baseUrl: overrides?.baseUrl ?? (process.env[BASE_URL_ENV] ?? '').trim(),
    auth: overrides?.auth ?? {},
    env: overrides?.env ?? {},
  };
}

export function assertConfigurationReady(config: Configuration): void {
  if (!config.baseUrl?.trim()) {
    throw new Error(`Thiếu baseUrl. Đặt ${BASE_URL_ENV} hoặc truyền overrides.baseUrl.`);
  }
}
