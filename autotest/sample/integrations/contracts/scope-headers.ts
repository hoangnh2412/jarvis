/** Header phạm vi App (ADR realm-scope-lock D2) — Guid tenant / org. */
export const SCOPE_HEADERS = {
  tenantId: 'X-Tenant-Id',
  orgId: 'X-Org-Id',
} as const;

export interface ScopeHeaderValues {
  tenantId?: string;
  orgId?: string;
}

/** Dựng header phạm vi; trường trống thì không gửi (để tạo được TH1/TH3/TH4). */
export function buildScopeHeaders(scope: ScopeHeaderValues): Record<string, string> {
  const headers: Record<string, string> = {};
  if (scope.tenantId) headers[SCOPE_HEADERS.tenantId] = scope.tenantId;
  if (scope.orgId) headers[SCOPE_HEADERS.orgId] = scope.orgId;
  return headers;
}
