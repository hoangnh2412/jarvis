import { loadEnv, missingEnv, type SampleEnvKey } from '../../../config/env';
import { test } from './sample-test';

/**
 * Skip khi thiếu biến môi trường — không fail vì thiếu dữ liệu.
 * Gọi trong thân `test.describe` (skip cả nhóm) hoặc trong thân test (skip test đó).
 */
export function skipUnlessEnv(...groups: ReadonlyArray<readonly SampleEnvKey[]>): void {
  const keys = groups.flat();
  const missing = missingEnv(loadEnv(), keys);
  test.skip(missing.length > 0, `Thiếu biến môi trường: ${missing.join(', ')} (xem autotest/sample/.env.example)`);
}
