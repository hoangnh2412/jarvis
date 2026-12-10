import type { RawApiResponse } from '@jarvis/autotest';
import { expect } from '@playwright/test';
import { matchesErrorCode, readErrorCode, readErrorMessage } from '../../../integrations/contracts/error-codes';

function describe(response: RawApiResponse): string {
  const preview = response.text.length > 400 ? `${response.text.slice(0, 400)}…` : response.text;
  return `${response.url} → HTTP ${response.status} ${preview}`;
}

/** HTTP `status` + mã lỗi trên dây khớp `{EntryAssembly}:{code}`. */
export function expectApiError(response: RawApiResponse, status: number, code: string): void {
  expect(response.status, describe(response)).toBe(status);
  const wire = readErrorCode(response.body);
  expect(
    matchesErrorCode(wire, code),
    `Mã lỗi mong đợi …:${code}, nhận ${wire ?? '(không có)'} — ${readErrorMessage(response.body) ?? describe(response)}`,
  ).toBe(true);
}

/** Lỗi 4xx (status cụ thể không thuộc hợp đồng) + mã lỗi khớp. */
export function expectClientError(response: RawApiResponse, code: string): void {
  expect(response.status >= 400 && response.status < 500, describe(response)).toBe(true);
  const wire = readErrorCode(response.body);
  expect(matchesErrorCode(wire, code), `Mã lỗi mong đợi …:${code}, nhận ${wire ?? '(không có)'}`).toBe(true);
}

export function expectApiOk(response: RawApiResponse): void {
  expect(response.status, describe(response)).toBe(200);
}
