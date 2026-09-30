# Photo gallery 2/3 — Tags, titles & moderation — implementation plan

## Context

Builds on `gallery-1-albums-plan.md` (albums, photos, `GalleryView`/`GalleryTag`/`GalleryModerate`/`GalleryManage` permissions, photo detail page). This plan adds:

- **Tags** — "this member is in this photo", proposed by members (self or others), approved by moderators.
- **Title proposals** — free-text captions proposed by members, approved by moderators, one approved title per photo.
- **Moderation queue** — pending tags and titles grouped by submitter, with single and bulk approve/reject.

Reference existing patterns:
- `MaterialReservationService.cs:203` — "owner or override permission" check (own tag removal vs moderator untag).
- `UserProfileService.SearchActiveAsync` + `MemberPicker.svelte` (has an optional `search` fn prop) — member search.
- `NewsService` / `NewsServiceTests` — DTO fields conditional on permissions.

## Decisions locked in

- Tags and titles are **pending until a moderator approves**; only approved ones are ever shown (photo detail, album grid, counts, profile feed).
- **Duplicate tags:** blocked only when a *pending or approved* tag exists for the same member on the same photo. **Re-tagging after a rejection is allowed** and creates a fresh pending row (rejected history is kept).
- **Titles:** re-proposing is always allowed; approving a title automatically rejects the previously approved one for that photo — at most one approved title per photo.
- **Tag removal** (own tag by the tagged member, any tag by a moderator) is a soft delete (`IAuditable`), history kept.
- **Visibility of names/titles:** only for callers with `GalleryView`; anonymous visitors on public albums see images only.
- **Permissions:** tagging/self-untag/title proposals need `GalleryTag`; reviewing, untagging others need `GalleryModerate`.
- No opt-out of being tagged (as legacy); the only after-the-fact control is removing your own tag.

---

## Phase 1 — Domain, services, endpoints (backend)

**Domain** (`Bluewater.Domain/Models/Gallery/`)
- `ModerationStatus { Pending, Approved, Rejected }` (stored as string).
- `PhotoTag : IAuditable` — `Id` (surrogate Guid — **not** `IAuditableRelation`, because a rejected row and a fresh pending row for the same `(PhotoId, UserId)` must coexist), `PhotoId`/`Photo`, `UserId`/`User` (`BlueUser`), `Status`, `ReviewedAt?`, `ReviewedByUserId?`. Submitter = `CreatedByUserId`.
- `PhotoTitle : IAuditable` — `Id`, `PhotoId`/`Photo`, `Text` (max 200), `Status`, `ReviewedAt?`, `ReviewedByUserId?`. Submitter = `CreatedByUserId`.
- `Photo` gains `ICollection<PhotoTag> Tags`, `ICollection<PhotoTitle> Titles`.

**Context config:** query filters `x.DeletedAt == null && x.Photo.DeletedAt == null && x.Photo.Album.DeletedAt == null` — configure them **after** the `IAuditable` loop in `OnModelCreating` (next to the `Photo` filter), because EF 10's unnamed filter set by the loop replaces any filter configured before it; indexes `(PhotoId, Status)` and `(UserId, Status)` on `PhotoTag`, `(PhotoId, Status)` on `PhotoTitle`.

**Migration:** `dotnet ef migrations add AddPhotoTagsAndTitles --project src/Bluewater.Infra --startup-project src/Bluewater.Api`

**Core services** (`Core/Services/Gallery/`) — all operate only on photos visible to the caller (reuse the plan-1 visibility helper).

`IPhotoTagService`
- `TagAsync(Guid photoId, TagPhotoRequest(Guid UserId))` — existing *Pending* ⇒ `BlueValidationException("{naam} is al gekoppeld aan deze foto en wacht op goedkeuring")`; existing *Approved* ⇒ `BlueValidationException("{naam} staat al op deze foto")`; *Rejected* doesn't block. Unknown user ⇒ `BlueNotFoundException`. "Ik sta op deze foto!" = same call with the caller's own id.
- `RemoveOwnTagAsync(Guid photoId)` — soft-deletes the caller's pending/approved tag; none ⇒ `BlueNotFoundException`.
- `RemoveTagAsync(Guid photoId, Guid userId)` — moderator; soft-deletes that member's pending/approved tag.
- `SearchMembersAsync(string term)` → `ActiveMemberDto[]` — delegates to/reuses the `SearchActiveAsync` query; needed because `GET userProfiles/active` requires `ViewProfiles`, which taggers may lack.

`IPhotoTitleService`
- `ProposeAsync(Guid photoId, ProposePhotoTitleRequest(string Text))` — `ProposePhotoTitleRequestValidator` (required, trimmed, ≤ 200); creates a pending row.

`IGalleryModerationService`
- `GetQueueAsync()` → `ModerationQueueDto(Tags: SubmitterGroup<PendingTagDto>[], Titles: SubmitterGroup<PendingTitleDto>[])`
  - `SubmitterGroup<T>(SubmitterId, SubmitterName, Items)`, ordered by name.
  - `PendingTagDto(Id, PhotoId, ThumbnailVersion, AlbumTitle, TaggedUserId, TaggedUserName, CreatedAt)`.
  - `PendingTitleDto(Id, PhotoId, ThumbnailVersion, AlbumTitle, Text, CurrentApprovedTitle?, CreatedAt)`.
- `ReviewTagsAsync(ReviewRequest(Guid[] Ids, bool Approve))` — only pending rows; sets status + `ReviewedAt/By`. Approving a tag when an approved tag for the same member/photo already exists ⇒ reject the new one instead (keeps the one-approved-tag-per-person rule).
- `ReviewTitlesAsync(ReviewRequest)` — approving sets every other approved title of that photo to `Rejected` in the same `SaveChanges`; if a bulk batch contains several titles for one photo, process in order so the last one wins.

**Photo DTO extensions** (plan-1 DTOs) — filled only when the caller has `GalleryView`, `null`/empty otherwise:
- `PhotoDetailDto` + `ApprovedTitle?`, `Tags: TaggedMemberDto(UserId, Fullname)[]` (approved only), `MyTagStatus?` (caller's own pending/approved tag status, drives "Verwijder mijn tag").
- `AlbumPhotoDto` + `ApprovedTitle?`.

**Controllers**
- On `GalleryController`:
  - `POST photos/{id}/tags` — `GalleryTag`
  - `DELETE photos/{id}/tags/me` — `GalleryTag`
  - `DELETE photos/{id}/tags/{userId}` — `GalleryModerate`
  - `POST photos/{id}/titles` — `GalleryTag`
  - `GET members?search=` — `GalleryTag`
- New `GalleryModerationController` (`api/gallery/moderation`, `GalleryModerate`): `GET` (queue), `POST tags/review`, `POST titles/review`.
- Register services in `AddBluewater()` and `SqliteServiceTestBase`.

**Tests**
- `PhotoTagServiceTests` — create pending; duplicate matrix (pending ⇒ error, approved ⇒ error, rejected ⇒ new pending row); own removal soft-deletes (assert `DeletedAt` via `IgnoreQueryFilters`); remove when none ⇒ not found; moderator removal; tagging on an invisible photo ⇒ not found; member search.
- `PhotoTitleServiceTests` — propose + validator cases.
- `GalleryModerationServiceTests` — queue grouping by submitter, excludes non-pending and deleted; bulk approve/reject; approving a title supersedes the previous approved one; two titles for one photo in one batch ⇒ exactly one approved; pending tags/titles never appear in `PhotoDetailDto`; anonymous caller gets no names/titles.

**Critical files:** `Domain/Models/Gallery/PhotoTag.cs`, `PhotoTitle.cs`, `BluewaterContext.cs`, `Core/Services/Gallery/PhotoTagService.cs`, `PhotoTitleService.cs`, `GalleryModerationService.cs`, `GalleryPhotoService.cs` (DTO extension), `Api/Controllers/Api/GalleryModerationController.cs`.

---

## Phase 2 — generate:api + frontend

- Run the generate:api sequence.
- **Photo detail** (`/gallery/photo/[id]`) — client-side refresh of the detail after each action:
  - `HasPermission GalleryView`: approved title under the image; "Op deze foto" list of tagged members (link to `/profile/[id]`); for `GalleryModerate` an ✕ per name (`ConfirmDialog`).
  - `HasPermission GalleryTag`:
    - "Ik sta op deze foto!" button (hidden when `MyTagStatus` is set).
    - "Koppel ander lid" → `MemberPicker` with `search={(t) => apiClient.members(t)}` (generated name may differ); on pick call tag endpoint and reset the value.
    - "Verwijder mijn tag" when `MyTagStatus` is set (pending shows "wacht op goedkeuring").
    - Title proposal: small inline form using `FormState` + `FormField` ("Titel voorstellen").
    - Feedback via `BlueAlert` (Success: "Gekoppeld, wacht op goedkeuring"; Danger: the duplicate message from the API).
- **Album grid** (`/gallery/[id]`): show `ApprovedTitle` under thumbnails when present.
- **Moderation page** `/tools/gallery/moderation` (`+page.server.ts` `requirePermission(GalleryModerate)`, data in `onMount`):
  - Two sections: "Leden op de foto" and "Foto titels", each grouped by submitter (heading per submitter).
  - `DataTable` with a checkbox column snippet + thumbnail (`PhotoImage`, links to the photo) + details + per-row Goedkeuren/Afwijzen buttons; page-level `selectedIds` `SvelteSet`; "selecteer alles" per group.
  - Bulk buttons "Goedkeuren geselecteerd" / "Afwijzen geselecteerd" per section; empty state "Niets te beoordelen".
- Navigation: "Foto moderatie" under Tools (shown with `GalleryModerate`); optionally a pending count badge later (out of scope).

**E2E** — `e2e/gallery-tags.spec.ts`: using an album/photo created via the manage UI (or API in `beforeAll`): tag self → "wacht op goedkeuring"; tag self again → duplicate message; approve in the moderation queue; name appears under "Op deze foto"; propose title → approve → title shown; "Verwijder mijn tag" removes the name.

**Critical files:** `src/routes/gallery/photo/[id]/+page.svelte`, `src/routes/tools/gallery/moderation/**`, `src/lib/components/gallery/PhotoTagPanel.svelte` (new, keeps the page small), `e2e/gallery-tags.spec.ts`.

---

## Cross-cutting notes

- Depends on plan 1 being merged (entities, visibility helper, photo detail page, `PhotoImage`).
- `MemberPicker` search fn must return the same `ActiveMemberDto` shape — reuse that DTO for `GET gallery/members`.
- After every backend contract change: start API via PowerShell `Start-Process`, `pnpm generate:api`, fix TS errors, stop the process.
- Targeted tests only: `--filter "FullyQualifiedName~PhotoTag|FullyQualifiedName~PhotoTitle|FullyQualifiedName~GalleryModeration"`.

## Verification

- Backend: targeted filter above green; plan-1 `Gallery` tests still green (DTO extensions).
- Manual: as a user with only `GalleryView` + `GalleryTag` (no `ViewProfiles`) the member search still works; logged out on a public album, no names/titles are in the `photos/{id}` JSON response.
- Frontend: `pnpm check` clean; `pnpm test:e2e -- gallery-tags` green.
