import { PUBLIC_API_BASE_URL } from '$app/env/public';
import { extractApiError } from '#lib/forms/apiError.ts';

export type PhotoVariant = 'thumbnail' | 'display' | 'original';

export const ALBUM_PAGE_SIZE = 12;

// Mirrors the backend's Gallery:MaxUploadBytes default, so oversize files fail before uploading.
export const GALLERY_MAX_UPLOAD_BYTES = 50 * 1024 * 1024;

// Images are served straight from the API as plain <img src> — the access-token cookie authenticates
// members-only albums, so no blob fetching is needed. `version` is the current file id and busts the
// immutable cache after a reprocess.
export function photoUrl(id: string, variant: PhotoVariant, version: string): string {
	return `${PUBLIC_API_BASE_URL}/api/gallery/photos/${id}/${variant}?v=${version}`;
}

// Album dates (DateOnly) and photo TakenAt (camera clock time, stored as UTC without shifting) must be
// shown as-is, so format in UTC instead of the browser's timezone.
export const galleryDateFormatter = new Intl.DateTimeFormat('nl-NL', {
	day: 'numeric',
	month: 'long',
	year: 'numeric',
	timeZone: 'UTC'
});

export const galleryDateTimeFormatter = new Intl.DateTimeFormat('nl-NL', {
	day: 'numeric',
	month: 'long',
	year: 'numeric',
	hour: '2-digit',
	minute: '2-digit',
	timeZone: 'UTC'
});

export function isNotFound(error: unknown): boolean {
	return typeof error === 'object' && error !== null && 'status' in error && error.status === 404;
}

// BlueValidationException responses are plain ProblemDetails with the reason in `detail`; show that
// reason to the user instead of the generic form error.
export function apiErrorMessage(error: unknown, fallback: string): string {
	if (typeof error === 'object' && error !== null && 'detail' in error) {
		if (typeof error.detail === 'string' && error.detail) return error.detail;
	}
	return extractApiError(error).formError ?? fallback;
}
