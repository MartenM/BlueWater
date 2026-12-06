import { PUBLIC_API_BASE_URL } from '$app/env/public';

export type PageAssetVariant = 'original' | 'display' | 'thumbnail';

// Page assets are served straight from the API as plain URLs — the access-token cookie authenticates
// members-only pages, the backend checks access against the owning page. GIFs and documents are
// always served from the original file, whatever variant is requested.
export function pageAssetUrl(id: string, variant: PageAssetVariant = 'display'): string {
	return `${PUBLIC_API_BASE_URL}/api/pages/assets/${id}/${variant}`;
}

export function pageMemberPictureUrl(pageId: string, userId: string): string {
	return `${PUBLIC_API_BASE_URL}/api/pages/${pageId}/members/${userId}/picture`;
}
