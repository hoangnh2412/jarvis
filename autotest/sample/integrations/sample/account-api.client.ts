import { ApiClient, type RawApiResponse } from '@jarvis/autotest';
import type {
  AppLoginData,
  JarvisEnvelope,
  LoginCredentials,
  PlatformLoginData,
} from '../contracts/models';
import { unwrapData } from './envelope';

export const APP_LOGIN_PATH = '/api/v1/app/account/login';
export const PLATFORM_LOGIN_PATH = '/api/v1/platform/account/login';

/**
 * Đăng nhập theo vùng (ADR realm-scope-lock D1, D2).
 * App: body `{ userName, password }` + header X-Tenant-Id / X-Org-Id. Platform: chỉ body (C4).
 */
export class AccountApiClient extends ApiClient {
  async loginApp(credentials: LoginCredentials, scopeHeaders: Record<string, string>): Promise<AppLoginData> {
    const body = await this.post<JarvisEnvelope<AppLoginData>>(APP_LOGIN_PATH, {
      body: credentials,
      headers: scopeHeaders,
    });
    return unwrapData(body, APP_LOGIN_PATH);
  }

  loginAppRaw(
    credentials: LoginCredentials,
    scopeHeaders: Record<string, string>,
  ): Promise<RawApiResponse<JarvisEnvelope<AppLoginData>>> {
    return this.requestRaw<JarvisEnvelope<AppLoginData>>('POST', APP_LOGIN_PATH, {
      body: credentials,
      headers: scopeHeaders,
    });
  }

  async loginPlatform(credentials: LoginCredentials): Promise<PlatformLoginData> {
    const body = await this.post<JarvisEnvelope<PlatformLoginData>>(PLATFORM_LOGIN_PATH, { body: credentials });
    return unwrapData(body, PLATFORM_LOGIN_PATH);
  }

  loginPlatformRaw(credentials: LoginCredentials): Promise<RawApiResponse<JarvisEnvelope<PlatformLoginData>>> {
    return this.requestRaw<JarvisEnvelope<PlatformLoginData>>('POST', PLATFORM_LOGIN_PATH, { body: credentials });
  }
}
