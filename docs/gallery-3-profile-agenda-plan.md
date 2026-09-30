# Photo gallery 3/3 — Profile feed & agenda link — implementation plan

## Context

Builds on `gallery-1-albums-plan.md` (albums/photos/visibility) and `gallery-2-tags-titles-plan.md` (approved tags). This plan adds:

- **"Photos of me" on member profiles** (smoelenboek) — a teaser with one random tagged photo and a full paginated "Foto's" tab, built from approved tags.
- **Agenda link** — an album can optionally be linked to an agenda item; the agenda detail page shows its albums.

Reference existing patterns:
- `ProfileView.svelte` (used by `/profile` and `/profile/[id]`) — where the tabs go.
- Inline tab implementations in `routes/tools/groups/+page.svelte` (≈ lines 108–127, `?tab=` seeded) and `routes/tools/signup/[id]/+page.svelte` — to extract a shared `Tabs` component.
- `MemberPicker.svelte` — model for an `AgendaItemPicker`.
- `AgendaService` / `AgendaController` / `routes/agenda/[id]` — agenda detail.

## Decisions locked in

- Feed = photos where the member has an **approved** tag, filtered by the **viewer's** album visibility (drafts only for `GalleryManage`, members-only needs `GalleryView`). No profile-owner preference or opt-out.
- Profile gets tabs **Profiel | Foto's**; the Foto's tab (and teaser) only render for viewers with `GalleryView`.
- Clicking a feed photo opens the normal `/gallery/photo/[id]` page, which already has all tag/title actions — no separate profile photo view.
- Album ↔ agenda: optional, one agenda item per album (nullable FK); an agenda item can have several albums.
- The old "show my name to public" setting is **not** implemented (anonymous visitors never see names anyway).

---

## Phase 1 — Profile photo feed (backend + frontend)

**Core service** — `IUserPhotoFeedService` (`Core/Services/Gallery/`)
- `GetAsync(Guid userId, int page, int pageSize)` → `UserPhotosDto(PagedResult<PhotoSummaryDto> Photos, int TotalPhotos, int CoAppearingPeopleCount)`
  - `PhotoSummaryDto(Id, AlbumId, AlbumTitle, ThumbnailVersion, ApprovedTitle?, TakenAt?)`, ordered by `TakenAt` desc.
  - `CoAppearingPeopleCount` = distinct other users with an approved tag on those (visible) photos, excluding `userId`.
- `GetRandomAsync(Guid userId)` → `PhotoSummaryDto?` (via `EF.Functions.Random()`).
- Uses the plan-1 visibility helper + `Status == Approved` tags only.

**Controller** — on `GalleryController` (`GalleryView`):
- `GET users/{userId}/photos?page&pageSize`
- `GET users/{userId}/photos/random`

**Tests** — `UserPhotoFeedServiceTests`: only approved tags count (pending/rejected/removed excluded); album visibility per viewer (draft hidden without manage, deleted photo hidden); co-appearing count distinct and excludes the member; random returns null when none; paging.

**Frontend**
- Run generate:api.
- Extract `src/lib/components/common/Tabs.svelte` (`tabs: {id, label}[]`, `bind:active`, optional `?tab=` sync via `replaceState`, `border-primary` styling) and switch `tools/groups` and `tools/signup/[id]` to it (fixes the off-theme `border-blue-600`).
- `ProfileView.svelte`:
  - Tabs Profiel | Foto's (Foto's only when `session.hasPermission(BluePermission.GalleryView)`).
  - Profiel tab: existing content + teaser card "Foto's" with the random photo (`PhotoImage` thumbnail), link "Bekijk alle foto's" switching to the tab.
  - Foto's tab: header "{n} foto's met {m} anderen", thumbnail grid (links to `/gallery/photo/[id]`), `Pagination`; empty state "Nog niet getagd op foto's".
  - Needs the viewed user id — for `/profile` use the session user id.
  - **Fix existing bug:** `ProfileView.svelte` ≈ line 68 always fetches `apiClient.getMyProfilePicture()`; for other members use the `{id}/picture` endpoint.

**Critical files:** `Core/Services/Gallery/UserPhotoFeedService.cs`, `GalleryController.cs`, `src/lib/components/ProfileView.svelte`, `src/lib/components/common/Tabs.svelte`.

---

## Phase 2 — Agenda link (backend + frontend)

**Domain / migration**
- `PhotoAlbum.AgendaItemId` (`Guid?`) + `AgendaItem` nav; FK `SetNull`. Agenda items are soft-deleted, so also treat a soft-deleted agenda item as "no link" in projections.
- `dotnet ef migrations add AddAlbumAgendaLink --project src/Bluewater.Infra --startup-project src/Bluewater.Api`

**Core**
- `UpsertAlbumRequest` + `AgendaItemId?`; `UpsertAlbumRequestValidator` adds `MustAsync` existence check (reference: `UpsertNewsPostRequestValidator` DB lookup style).
- `AlbumSummaryDto` / `AlbumDto` + `AgendaItemId?`, `AgendaItemTitle?`.
- `IGalleryAlbumService.ListAsync(page, pageSize, Guid? agendaItemId = null)` — filter (still visibility-filtered).
- Agenda picker search: add an optional `search` parameter to the agenda list endpoint, or a small `GET api/agenda/search?term=` returning `(Id, Title, Date)` (top 10, recent first) — pick whichever fits `AgendaController` with the smaller change.

**Tests** — extend `GalleryAlbumServiceTests` (filter by agenda item, invisible albums still hidden) and the validator (unknown agenda id rejected); `AgendaServiceTests` for the search.

**Frontend**
- Run generate:api.
- `src/lib/components/AgendaItemPicker.svelte` (modelled on `MemberPicker`: debounced search, dropdown, clear button) → used in `AlbumForm` ("Agenda-item (optioneel)").
- `/agenda/[id]`: "Foto's" section between the description and the admin block, loaded client-side (`onMount`, `albums?agendaItemId=`), `AlbumCard` grid; hidden when no visible albums.
- `/gallery/[id]`: link "Bij agenda-item: {title}" when linked.

**Critical files:** `PhotoAlbum.cs`, `UpsertAlbumRequestValidator.cs`, `GalleryAlbumService.cs`, `AgendaController.cs`, `AlbumForm.svelte`, `AgendaItemPicker.svelte`, `src/routes/agenda/[id]/+page.svelte`.

---

## Cross-cutting notes

- Depends on plans 1 and 2.
- After every backend contract change: start API via PowerShell `Start-Process`, `pnpm generate:api`, fix TS errors, stop the process.
- Targeted tests only: `--filter "FullyQualifiedName~UserPhotoFeed|FullyQualifiedName~GalleryAlbum|FullyQualifiedName~Agenda"`.
- The `Tabs` extraction touches two existing pages — run their E2E specs (`groups.spec.ts`, signup specs) after the swap.

## Verification

- Backend: targeted filter green.
- Manual: tag a member on photos in a public, a members-only and a draft album; view their profile as (a) a `GalleryView` member — sees public + members-only, (b) a `GalleryManage` user — also sees draft; counts in the header match. Another member's profile now shows *their* profile picture.
- Link an album to an agenda item → it appears on `/agenda/[id]`; unlink → it disappears.
- Frontend: `pnpm check` clean; extend `e2e/gallery-tags.spec.ts` (or add `e2e/gallery-profile.spec.ts`) to check the approved photo appears in the profile Foto's tab; existing tab-using specs still green.
