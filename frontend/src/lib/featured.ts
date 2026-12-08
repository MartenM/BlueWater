import { PUBLIC_API_BASE_URL } from '$app/env/public';
import { FeaturedContentType, FeaturedPinStatus } from '#lib/api/apiClient.ts';
import type { IFeaturedItemDto } from '#lib/api/apiClient.ts';

/** The featured block as plain data (serializable from a server load). */
export interface FeaturedBlock {
	isPinned: boolean;
	items: IFeaturedItemDto[];
}

export const featuredTypeLabels: Record<FeaturedContentType, string> = {
	[FeaturedContentType.NewsPost]: 'Nieuws',
	[FeaturedContentType.AgendaItem]: 'Agenda',
	[FeaturedContentType.PhotoAlbum]: 'Fotoalbum',
	[FeaturedContentType.Signup]: 'Inschrijving'
};

/** Call-to-action text shown at the bottom of a featured card. */
export const featuredCtaLabels: Record<FeaturedContentType, string> = {
	[FeaturedContentType.NewsPost]: 'Lees verder',
	[FeaturedContentType.AgendaItem]: 'Bekijk in agenda',
	[FeaturedContentType.PhotoAlbum]: "Bekijk foto's",
	[FeaturedContentType.Signup]: 'Schrijf je in'
};

// The API sends a DateOnly, which the client parses as UTC midnight: format in UTC so the day never shifts.
const featuredDateFormatter = new Intl.DateTimeFormat('nl-NL', {
	day: 'numeric',
	month: 'short',
	timeZone: 'UTC'
});

/** Badge text for a featured item's date; a signup's date is its closing date. */
export function featuredDateLabel(
	type: FeaturedContentType,
	date: Date | undefined
): string | undefined {
	if (!date) return undefined;
	const formatted = featuredDateFormatter.format(new Date(date));
	return type === FeaturedContentType.Signup ? `Sluit ${formatted}` : formatted;
}

export const featuredStatusLabels: Record<FeaturedPinStatus, string> = {
	[FeaturedPinStatus.Scheduled]: 'Gepland',
	[FeaturedPinStatus.Active]: 'Actief',
	[FeaturedPinStatus.Expired]: 'Verlopen'
};

// Featured image URLs come back relative to the API (e.g. `/api/featured/pins/{id}/thumbnail?v=…`),
// like the gallery's photo URLs, so prefix them with the public API origin.
export function featuredImageUrl(path: string | undefined): string | undefined {
	return path ? `${PUBLIC_API_BASE_URL}${path}` : undefined;
}

// `<input type="datetime-local">` works in local time without a zone; the API expects UTC.
export function toDateTimeLocal(date: Date | undefined): string {
	if (!date) return '';
	const offsetMs = date.getTimezoneOffset() * 60_000;
	return new Date(date.getTime() - offsetMs).toISOString().slice(0, 16);
}

export function fromDateTimeLocal(value: string): Date | undefined {
	return value ? new Date(value) : undefined;
}
