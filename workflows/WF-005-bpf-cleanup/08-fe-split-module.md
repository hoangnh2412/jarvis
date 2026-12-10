# Step 08 — FE tách OrgProfile page → modules/businessprofile/frontend

## Acceptance checklist

| # | Tiêu chí | Kết quả | Bằng chứng |
|---|----------|---------|------------|
| 1 | OrgProfile page nằm trong modules/businessprofile/frontend/ | ✅ | `modules/businessprofile/frontend/src/OrgProfilePage.tsx` |
| 2 | modules/orgs/frontend không còn import OrgProfile | ✅ | Xoá `pages/OrgProfile/`, dọn barrel `index.ts` — 0 reference OrgProfile trong orgs index |
| 3 | Build FE không lỗi mới | ✅ | `tsc --noEmit` pass: orgs, businessprofile, Sample web đều 0 error |

## Thay đổi

### Tạo mới: `modules/businessprofile/frontend/`
- `package.json` — `@platform/businessprofile`, depends on `@platform/core` + `@platform/orgs`
- `tsconfig.json` — paths mapping tới frameworks/frontend
- `src/index.ts` — public API
- `src/OrgProfilePage.tsx` — page component (moved từ orgs)
- `src/types.ts` — OrgProfile types (extracted từ orgs types)
- `src/services.ts` — callGetOrgProfile, callSaveOrgProfile (dùng `platformHttp` trực tiếp)
- `src/utils.ts` — emptyOrgProfileCore, toOrgProfile, unwrapOrgBody, resolveOrgContent
- `src/fieldStyles.ts` — CSS class constants (copy từ orgs)

### Sửa: `modules/orgs/frontend/`
- Xoá `src/features/org/pages/OrgProfile/` (folder + 2 file)
- `src/features/org/pages/index.ts` — bỏ re-export OrgProfilePage
- `src/features/org/index.ts` — bỏ export OrgProfile* types, services, utils, constants (ORG_PROFILE_*)

### Sửa consumers
- `Sample/clients/web/src/routing/sampleShellRoutes.tsx` — import từ `@platform/businessprofile`
- `Sample/clients/web/package.json` — thêm dependency `@platform/businessprofile`
- `Sample/clients/web/tsconfig.app.json` — thêm path + include
- `design/_shared/prototype-app/src/pages/OrgProfilePrototypePage.tsx` — import từ `@platform/businessprofile`
- `design/_shared/prototype-app/package.json` — thêm dependency
- `design/_shared/prototype-app/tsconfig.json` — thêm path + include
- `frameworks/frontend/vite/platformModules.ts` — đăng ký `@platform/businessprofile`
