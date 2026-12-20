# CLAUDE.md

Frontend for Bluewater, a rowing club management app, built with SvelteKit. Supports guest (unauthenticated) and member (authenticated) browsing. Consumes the sibling `backend` API (JWT access+refresh tokens; errors are RFC ProblemDetails).

## Commands

pnpm only (`engine-strict=true`).

- `pnpm check` — svelte-check (type checking)
- `pnpm lint` — prettier --check + eslint (run before considering a change done)
- `pnpm generate:api` — regenerate `src/lib/api/apiClient.ts` via NSwag; requires the backend running at the URL in `nswag.json`
- `pnpm exec playwright test e2e/foo.spec.ts` — run a targeted E2E spec while iterating; the full suite (`pnpm test:e2e`) is run periodically, not per change

## Rules

- `src/lib/api/apiClient.ts` is generated — never hand-edit; change the backend and re-run `pnpm generate:api`.
- E2E specs are part of the deliverable. Never delete or skip them to make a change easier; ask the user first.
- Follow `STYLEGUIDE.md` for visual/design decisions.

## Key locations

| What                                                   | Where                                                   |
| ------------------------------------------------------ | ------------------------------------------------------- |
| Common primitives (Button, Modal, Page, etc.)          | `src/lib/components/common/`                            |
| Form building blocks                                   | `src/lib/forms/` (`FormState`, `FormField`, `apiError`) |
| Fetched-resource helper (`resource`, `AsyncContent`)   | `src/lib/resource/`                                     |
| Global styles / Tailwind v4 theme (no tailwind.config) | `src/routes/layout.css`                                 |

## Conventions

- **`#lib` import alias** (SvelteKit 3; `$lib` no longer exists): `#lib` → `src/lib/index.ts`, `#lib/*` → `src/lib/*`. Imports must include the file extension (`#lib/auth/session.svelte.ts`). Re-export shared modules through `src/lib/index.ts`.
- **Environment variables**: declared in `src/env.ts` via `defineEnvVars`, imported from `$app/env/public` / `$app/env/private`. Read at runtime.
- **Shallow URL updates**: `goto('?page=2', { shallow: true })` (+ `replace: true` to replace) — `pushState`/`replaceState` are deprecated. Use `refreshAll` instead of `invalidateAll`.
- **Navigation**: the top nav is driven by `NavItem[]` from `GET /api/navigation` (loaded in root `+layout.server.ts`, filtered per visitor by the backend). `src/lib/navigation.ts` only holds the type.
- **Data fetching**:
  - _Private pages_ (require auth): fetch client-side via the generated API client — no `+page.server.ts`.
  - _Public pages_: SSR via `+page.server.ts` for any full navigation (first load, pagination, URL filters). Client-side requests only for in-page interactions that don't change the URL.
  - _Exception — CMS pages (`src/routes/page/[...path]`)_: always SSR via `serverApiClient` (forwards the access token), even for restricted pages — visibility is only known after fetching, and anonymous → `/login?redirectTo=` vs logged-in-without-access → 404 needs a server load.
- **Page layout**: wrap every page outside `/tools/*` in `<Page>` — never a hand-written `mx-auto max-w-…` div. Pick `width` per the table in the component's doc comment. `/tools/*` gets `<Page width="wide">` from its layout; tool pages use `<PageHeader>` for their title row.
- **Client-side loads**: don't hand-roll `onMount` + `loading`/`error` state. Use `const x = resource(() => apiClient.foo(params.id))` and render with `<AsyncContent resource={x} errorMessage="X kon niet worden geladen.">{#snippet children(data)}…{/snippet}</AsyncContent>`. Reference: `src/routes/tools/material/[id]/+page.svelte`.
- **Search inputs**: debounce 300 ms via `$effect` + `setTimeout`/`clearTimeout`, no submit button; reset `page` to 1 on each trigger. Reference: `src/routes/tools/material/+page.svelte`.
- **Forms**: any form submitting to the API must use `src/lib/forms/` — wrap the handler in `form.submit(...)`, use `<FormField errors={form.errorsFor('field')}>`. Reference: `src/lib/components/NewsForm.svelte`.
  - Gotcha: the generated client throws the parsed response body directly (e.g. a bare `ValidationProblemDetails`), not `ApiException`, whenever the response has a body. Check `instanceof ValidationProblemDetails` for validation errors. `extractApiError` handles this, and matches field keys case-insensitively (backend PascalCase vs frontend camelCase).
