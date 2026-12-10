import type { AuthStrategy } from '@jarvis/autotest';
import { buildScopeHeaders, type ScopeHeaderValues } from '../contracts/scope-headers';

/**
 * Header phạm vi App X-Tenant-Id / X-Org-Id, ghép với `BearerTokenAuth` qua `CompositeAuth`.
 * Gửi trùng phiên ⇒ backend xử lý như TH1 (ADR realm-scope-lock §5.2) — giống frontend App gửi kèm mọi request.
 */
export class AppScopeHeadersAuth implements AuthStrategy {
  constructor(private readonly scope: ScopeHeaderValues) {}

  applyHeaders(): Record<string, string> {
    return buildScopeHeaders(this.scope);
  }
}
