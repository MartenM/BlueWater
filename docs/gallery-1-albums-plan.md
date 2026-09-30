# Photo gallery 1/3 — Albums, upload & viewing — implementation plan

## Context

Bluewater has no photo gallery yet (`PLANNER.MD` lists "Gallery" as a required feature). The legacy site had one (albums, member tagging, title proposals, moderation, a "photos of me" profile feed); its spec was reviewed against the current architecture and trimmed. The work is split over three plans:

1. **This plan** — albums, the upload → processing (resize/thumbnail/watermark/EXIF) pipeline, the watermark setting, and public/member viewing.
2. `gallery-2-tags-titles-plan.md` — member tags, title proposals, moderation queue.
3. `gallery-3-profile-agenda-plan.md` — "photos of me" profile tabs, agenda-item link.

Reference existing patterns to imitate:
- **News** (`NewsService.Visible()` / `NewsController` / `NewsServiceTests`) — members-only vs anonymous visibility filtering behind an open endpoint, paging with `PagedResult<T>`.
- **News icons** (`NewsIconService.CreateAsync` / `NewsIconsController` / `NewsIconServiceTests`) — `[FromForm] IFormFile` upload → `IFileStorageService.StoreAsync` → entity with `FileId`; serving a `FileResult`; `BuildPng` test helper.
- **Agenda** (`AgendaService` / `UpsertAgendaItemRequestValidator` / `AgendaServiceTests`) — CRUD + FluentValidation.
- **Mail jobs** (`TransactionalMailJob`, enqueue in `MailService.cs:68`) — Hangfire job class with `ExecuteAsync(id)`.

## Decisions locked in

- **Dropped from legacy spec:** print ordering/basket/orderable flag/ordering right, photographer field, "new since last visit" highlighting, the "show my name to public" privacy setting.
- **Kept:** view counts, random cover thumbnail per album, originals retained (enables reprocessing + manager download).
- **Visibility (reversed from legacy):** albums are **members-only by default** (`GalleryView` needed). A manager can mark an album `IsPublic`; the UI warns ("Let op: je maakt dit album openbaar voor het hele internet!") and asks for confirmation. Unpublished (draft) albums are visible only with `GalleryManage`. Photos have no own visibility — they follow the album.
- **Anonymous visitors on public albums see images only** — names/titles/tags need `GalleryView` (enforced in plan 2).
- **New permissions** (`BluePermission` currently ends at 30):
  - `GalleryView = 31` — see members-only albums, titles and tagged names.
  - `GalleryTag = 32` — tag self/others, remove own tag, propose titles (plan 2).
  - `GalleryModerate = 33` — approve/reject tags & titles, untag anyone, soft-delete photos.
  - `GalleryManage = 34` — album CRUD, upload, see drafts, publish, reprocess, watermark setting, download originals.
- **Image library:** Magick.NET (`Magick.NET-Q8-AnyCPU`, Apache-2.0). ImageSharp stays avoided (licensing — see comment in `PngDimensionReader`).
- **Processing:** asynchronous, one Hangfire job per photo, `[AutomaticRetry(Attempts = 3)]` explicitly (retries are globally 0). Photo status `Processing` → `Ready` | `Failed`.
- **Watermark:** PNG overlay uploaded by managers in-app, stored as `StoredFile`, referenced from `BlueAppSettings.GalleryWatermarkFileId`. Applied to the display image only (not thumbnails), bottom-right, scaled to a fraction of image width. No watermark set → step skipped.
- **Upload:** one file per request; the frontend uploads multiple files sequentially. New uploads into a published album go live as soon as their job completes.
- **Metadata:** all EXIF (incl. GPS) is stripped from display/thumbnail output; `DateTimeOriginal` is read first and stored as `Photo.TakenAt`.
- **Image delivery:** plain `<img src>` pointing at the API — the API already accepts the `bw_access_token` cookie (`WebApplicationBuilderExtensions.cs:104`), so no blob/object-URL fetching.

---

## Phase 1 — Domain, permissions, processing pipeline (backend)

**Domain** (`Bluewater.Domain/Models/Gallery/`)
- `PhotoAlbum : IAuditable` — `Id`, `Title`, `Date` (`DateOnly?`, manual override), `IsPublished` (default `false` = draft), `IsPublic` (default `false`), `ICollection<Photo> Photos`, + the six audit fields.
- `Photo : IAuditable` — `Id`, `AlbumId`/`Album`, `OriginalFileId`, `DisplayFileId?`, `ThumbnailFileId?` (FKs to `StoredFile`, `Restrict`), `Status` (`PhotoStatus { Processing, Ready, Failed }`), `FailureReason?`, `TakenAt` (`DateTime?` — EXIF `DateTimeOriginal`, fallback upload time), `ViewCount` (int), + audit fields.
- Effective album date = `Date ?? min(Ready photos' TakenAt)`, computed in the DTO projection (no stored column).
- `BlueAppSettings.GalleryWatermarkFileId` (`Guid?`) + nav, FK `SetNull`.
- `BluePermission`: add `GalleryView = 31`, `GalleryTag = 32`, `GalleryModerate = 33`, `GalleryManage = 34`.

**Context config** (`BluewaterContext.OnModelCreating`)
- `PhotoStatus` stored as string (`.HasConversion<string>()`).
- `Photo`: explicit query filter `x => x.DeletedAt == null && x.Album.DeletedAt == null` (child-of-soft-deletable pattern, see `SignupInputField`); index `(AlbumId, TakenAt)`.
- `PhotoAlbum`: index `(IsPublished, Date)`.

**Migration:** `dotnet ef migrations add AddPhotoGallery --project src/Bluewater.Infra --startup-project src/Bluewater.Api`

**Seeder:** `BluewaterContextSeeder` — grant 31–34 to the seeded admin group (E2E relies on it).

**Config**
- `Bluewater.Infra/Options/GalleryOptions.cs` (section `"Gallery"`): `DisplayMaxSize = 1600`, `ThumbnailSize = 400` (square, cover crop), `JpegQuality = 85`, `MaxUploadBytes = 50 MB`, `WatermarkWidthRatio = 0.15`. Bind in `AddBluewater()`; add the shape to `appsettings.json`.

**Image processing** (Infra, pure — no DB)
- Add `Magick.NET-Q8-AnyCPU` to `Bluewater.Infra.csproj`.
- `Infra/Services/Abstractions/IImageProcessingService.cs` / `Infra/Services/ImageProcessingService.cs`:
  - `bool IsSupportedImage(Stream)` — `MagickImageInfo` ping; accept JPEG/PNG/HEIC/WebP.
  - `ProcessedPhoto Process(Stream original, Stream? watermarkPng)` → `(byte[] Display, byte[] Thumbnail, DateTime? TakenAt)`:
    1. read EXIF `DateTimeOriginal` (parse `yyyy:MM:dd HH:mm:ss`),
    2. `AutoOrient()`,
    3. display: resize to fit within `DisplayMaxSize` (never upscale), composite watermark (resized to `WatermarkWidthRatio × width`) at `Gravity.Southeast` with a small margin,
    4. thumbnail: cover-crop to `ThumbnailSize × ThumbnailSize` (from the oriented, un-watermarked image),
    5. `Strip()` all metadata on both, encode JPEG at `JpegQuality`.
- Register as singleton/scoped in `AddBluewater()`.

**Job**
- `Core/Services/Gallery/PhotoProcessingJob.cs` — `[AutomaticRetry(Attempts = 3)] ExecuteAsync(Guid photoId)`:
  - load `Photo` (ignore if deleted), load original + watermark via `IFileStorageService.RetrieveAsync`,
  - `Process(...)`, `StoreAsync` display + thumbnail (`{photoId}-display.jpg` / `-thumb.jpg`), set `DisplayFileId`, `ThumbnailFileId`, `TakenAt ??= uploadTime`, `Status = Ready`, clear `FailureReason`.
  - On reprocess: store new files first, then delete the old display/thumbnail `StoredFile`s (new file ids ⇒ image URLs stay cache-safe).
  - On exception: set `Status = Failed`, `FailureReason = ex.Message`, save, rethrow (Hangfire retries; the next successful attempt sets it back to `Ready`).
- Register `AddScoped<PhotoProcessingJob>()`.

**Tests**
- `Tests/Services/ImageProcessingServiceTests.cs` (pure, no SQLite base): build a JPEG in-test with Magick (e.g. 3000×2000, EXIF orientation 6 + `DateTimeOriginal`); assert display fits 1600 and is rotated, thumbnail is 400×400, `TakenAt` extracted, output has no EXIF profile; watermark path changes bottom-right pixels; `IsSupportedImage` false for random bytes.
- `Tests/Services/PhotoProcessingJobTests.cs` (`SqliteServiceTestBase`): Ready path (files stored, status/TakenAt set), Failed path on garbage bytes (status Failed + reason, exception rethrown), reprocess replaces file ids and deletes old ones.

**Critical files:** `Bluewater.Domain/Models/Gallery/*`, `BluePermission.cs`, `BlueAppSettings.cs`, `BluewaterContext.cs`, `BluewaterContextSeeder.cs`, `Infra/Services/ImageProcessingService.cs`, `Core/Services/Gallery/PhotoProcessingJob.cs`, `WebApplicationBuilderExtensions.cs`, `SqliteServiceTestBase.cs`.

---

## Phase 2 — Album & photo services, endpoints (backend)

**Core services** (`Core/Services/Gallery/`, interfaces in `Services/Abstractions/`)

A shared visibility helper (e.g. `GalleryVisibility.VisibleAlbums(IQueryable<PhotoAlbum>, ICurrentUserService)`), modelled on `NewsService.Visible()`:
- `GalleryManage` → all albums (incl. drafts).
- `GalleryView` → published albums.
- otherwise (incl. anonymous) → published **and** `IsPublic` albums.

`IGalleryAlbumService`
- `ListAsync(int page, int pageSize)` → `PagedResult<AlbumSummaryDto>` — `AlbumSummaryDto(Id, Title, Date?, PhotoCount, CoverPhotoId?, IsPublished, IsPublic)`, visible albums only, ordered by effective date desc; cover = random Ready photo (`OrderBy(_ => EF.Functions.Random()).Select(p => p.Id).FirstOrDefault()`); `PhotoCount` counts Ready photos. Paging clamps as in `NewsService`.
- `GetAsync(Guid id)` → `AlbumDto(Id, Title, Date?, IsPublished, IsPublic, Photos: AlbumPhotoDto(Id, Status, ViewCount, FailureReason?)[])` — non-Ready photos only for managers; invisible album ⇒ `BlueNotFoundException` (don't leak existence).
- `CreateAsync(UpsertAlbumRequest)` / `UpdateAsync(Guid, UpsertAlbumRequest)` — `UpsertAlbumRequest(Title, Date?, IsPublic)`; `UpsertAlbumRequestValidator` (Title required, ≤ 200). `ValidateAndThrowAsync` first in both.
- `PublishAsync(id)`, `UnpublishAsync(id)`, `DeleteAsync(id)` (soft delete via `Remove()`).
- `ReprocessAsync(id)` — sets all photos to `Processing` and enqueues a job per photo (e.g. after a watermark change or for Failed photos).

`IGalleryPhotoService`
- `UploadAsync(Guid albumId, Stream, string fileName, string contentType)` → `AlbumPhotoDto` — copy to `MemoryStream`, reject > `MaxUploadBytes` or `!IsSupportedImage` with `BlueValidationException` ("Alleen foto's zijn toegestaan"), `StoreAsync` original, create `Photo { Status = Processing }`, enqueue `PhotoProcessingJob`.
- `GetDetailAsync(Guid id)` → `PhotoDetailDto(Id, AlbumId, AlbumTitle, PrevId?, NextId?, TakenAt?, ViewCount)` — visible Ready photos only; prev/next ordered by `(TakenAt, Id)` within the album; increments `ViewCount` (single `ExecuteUpdateAsync`, no audit stamp).
- `GetImageAsync(Guid id, PhotoVariant variant)` → `(StoredFile, Stream)` — `PhotoVariant { Thumbnail, Display, Original }`; same visibility check; `Original` requires `GalleryManage` (else `BlueNotFoundException`).
- `DeleteAsync(Guid id)` — soft delete (files kept).

`IGallerySettingsService`
- `HasWatermarkAsync()`, `GetWatermarkAsync()` → `(StoredFile, Stream)`, `SetWatermarkAsync(Stream, fileName, contentType)` (PNG only — reuse `PngDimensionReader` or Magick ping; replaces and deletes the old file, like `UserProfileService` picture replace), `ClearWatermarkAsync()`.

**Controller** — `Api/Controllers/Api/GalleryController.cs`, route `api/gallery`

| Method & route | Access |
|---|---|
| `GET albums?page&pageSize` | anonymous (filtered) |
| `GET albums/{id}` | anonymous (filtered) |
| `POST albums` / `PUT albums/{id}` / `DELETE albums/{id}` | `GalleryManage` |
| `POST albums/{id}/publish` / `unpublish` / `reprocess` | `GalleryManage` |
| `POST albums/{id}/photos` (`[FromForm] IFormFile file`, `[RequestSizeLimit(52_428_800)]`) | `GalleryManage` |
| `GET photos/{id}` | anonymous (filtered) |
| `DELETE photos/{id}` | `GalleryModerate` |
| `GET photos/{id}/thumbnail` / `display` / `original` | anonymous (filtered); `original` needs `GalleryManage` |
| `GET` / `PUT` / `DELETE settings/watermark` | `GalleryManage` |

- Image endpoints return `FileResult` with `[Produces("application/octet-stream")]` (as `NewsIconsController.GetContent`) and set `Cache-Control: private, max-age=31536000, immutable`. The URL is keyed by *photo* id while reprocessing produces new file ids, so the frontend appends `?v={fileId}` as a cache-buster — expose `DisplayVersion` / `ThumbnailVersion` (the current file ids) in the photo DTOs for that purpose.
- Register all services in `AddBluewater()` **and** `SqliteServiceTestBase`.

**Tests**
- `GalleryAlbumServiceTests` — visibility matrix (anonymous / `GalleryView` / `GalleryManage` × draft / published-private / published-public) for list and get; CRUD + validator cases; publish/unpublish; soft-delete hides album and its photos; cover is a Ready photo; `BlueNotFoundException` for unknown and invisible ids.
- `GalleryPhotoServiceTests` — upload stores original + enqueues job (`FakeBackgroundJobClient.EnqueuedJobs`); rejects non-image and oversize; prev/next ordering; `ViewCount` increments; image access matrix incl. `Original` requiring manage; delete hides photo.
- `GallerySettingsServiceTests` — set/replace (old file deleted)/clear, non-PNG rejected.

**Critical files:** `Core/Services/Gallery/*`, `Core/Dto/Gallery/*`, `Core/Validators/UpsertAlbumRequestValidator.cs`, `Api/Controllers/Api/GalleryController.cs`.

---

## Phase 3 — generate:api + public viewing (frontend)

- Run the generate:api sequence (see Cross-cutting notes).
- `src/lib/components/gallery/PhotoImage.svelte` — `<img src="{apiBase}/api/gallery/photos/{id}/{variant}?v={version}" loading="lazy">` using the same base URL as `src/lib/api/client.ts`; placeholder for Processing/Failed.
- `src/lib/components/gallery/AlbumCard.svelte` — cover, title, date, photo count (cards per `STYLEGUIDE.md`).
- Routes (public SSR, like `news/+page.server.ts` — map class instances to plain objects):
  - `/gallery` — album card grid + `Pagination` (`?page=`, later pages via `apiClient` + `pushState`).
  - `/gallery/[id]` — album title/date, thumbnail grid with view counts.
  - `/gallery/photo/[id]` — display image, date, view count; prev/next buttons + ←/→ keys; breadcrumbs Foto's › album › foto; `HasPermission GalleryModerate` delete with `ConfirmDialog` → back to album.
- `src/lib/navigation.ts` — "Foto's" under Actueel.
- Handle `BlueNotFound` (private album, logged out) with a friendly "Album niet gevonden of je moet inloggen" message + login link.

**Critical files:** `src/routes/gallery/**`, `src/lib/components/gallery/*`, `src/lib/navigation.ts`, `src/lib/index.ts`.

---

## Phase 4 — Management UI (frontend)

- `/tools/gallery/+layout.server.ts` — `requirePermission(locals.user, BluePermission.GalleryManage, resolve('/'))`.
- `/tools/gallery` — table (DataTable) of all albums incl. drafts, badges "Concept" / "Openbaar", link to edit; "Nieuw album" button.
- `src/lib/components/gallery/AlbumForm.svelte` — `FormState` + `BlueForm` + `FormField` (reference `NewsForm.svelte`): Titel, Datum (optional; "leeg = datum van de foto's"), Openbaar checkbox. Ticking Openbaar opens a `ConfirmDialog` with the internet warning; while checked a `BlueAlert` Warning stays visible.
- `/tools/gallery/new` → create → `goto` edit page.
- `/tools/gallery/[id]`:
  - `AlbumForm` for edit.
  - `src/lib/components/gallery/PhotoUploader.svelte` — multi-file `<input type="file" accept="image/*" multiple>` + drag-and-drop zone; sequential upload (one request per file) with per-file status (in wachtrij / uploaden / klaar / fout + message); client-side size check against 50 MB.
  - Photo grid: thumbnails; Processing placeholder; Failed with reason; per-photo delete (if `GalleryModerate`). Poll `albums/{id}` every 3 s while any photo is Processing (stop on destroy).
  - Buttons: Publiceren / Depubliceren, Opnieuw verwerken, Album verwijderen (`ConfirmDialog`).
- `/tools/gallery/settings` — watermark: current preview (`<img>` of `settings/watermark`), upload PNG (inline `FormState` upload, `IconPicker` pattern), remove; hint that existing photos need "Opnieuw verwerken".
- Navigation: "Fotoalbums" under Tools (shown with `GalleryManage`).

**E2E** — `e2e/gallery-manage.spec.ts`:
- create album with a `Date.now()` title; public toggle shows the warning dialog (cancel keeps it private);
- upload a canvas-generated JPEG (technique from `profile-picture.spec.ts`), wait for the thumbnail to become Ready;
- publish; album visible on `/gallery`; open photo detail.

**Critical files:** `src/routes/tools/gallery/**`, `AlbumForm.svelte`, `PhotoUploader.svelte`, `e2e/gallery-manage.spec.ts`.

---

## Cross-cutting notes

- **New package:** `Magick.NET-Q8-AnyCPU` (Infra). Native binaries add ~20 MB to the publish output.
- **New permissions 31–34** must be added to the dev seeder admin group; existing sessions only pick them up after token refresh / re-login.
- **Cookie-authenticated `<img>`:** production must serve frontend and API **same-site** so the `Lax` access-token cookie is sent on image requests. An expired access token makes images 401 until the next SSR navigation refreshes the cookie (`hooks.server.ts`) — acceptable known edge case.
- **Disk usage:** each photo stores 3 files (original, display, thumbnail). Soft-deleted photos/albums keep their files; no purge job (out of scope).
- **Request size:** Kestrel's default max body is 30 MB — the upload action's `[RequestSizeLimit]` raises it for that endpoint only.
- **After every backend contract change** (root `CLAUDE.md`): start the API via PowerShell `Start-Process dotnet run --project src/Bluewater.Api`, wait, run `pnpm generate:api` in `frontend/`, fix TS errors, stop the process.
- **Tests:** run targeted (`dotnet test src/Bluewater.Tests/Bluewater.Tests.csproj --filter "FullyQualifiedName~Gallery"` etc.), not the full suite per change.
- **Implementation:** fork per phase; main thread reviews.

## Verification

- Phase 1: `--filter "FullyQualifiedName~ImageProcessing|FullyQualifiedName~PhotoProcessingJob"` green; migration applies on startup.
- Phase 2: `--filter "FullyQualifiedName~Gallery"` green.
- Manual end-to-end (after Phase 4): upload a real phone JPEG shot in portrait → display is upright, watermark bottom-right, `exiftool` on the downloaded display image shows no GPS/EXIF; Hangfire dashboard (`/hangfire`) shows the jobs succeeded; logged out, a private album URL shows "niet gevonden" and a public album shows images; upload a `.txt` renamed to `.jpg` → rejected.
- Frontend: `pnpm check` clean; `pnpm test:e2e -- gallery-manage` green.
