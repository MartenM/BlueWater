import { PageAssetKind, type PageAssetDto } from '#lib/api/apiClient.ts';
import { apiClient } from '#lib/api/client.ts';

// Must match the backend's PageAssetService whitelist (decided by file extension) and size limit.
export const PAGE_ASSET_MAX_BYTES = 25 * 1024 * 1024;
export const IMAGE_EXTENSIONS = ['.jpg', '.jpeg', '.png', '.webp', '.gif'];
export const DOCUMENT_EXTENSIONS = ['.pdf', '.docx', '.xlsx', '.pptx', '.odt', '.txt'];

export function acceptFor(kind: PageAssetKind): string {
	return (kind === PageAssetKind.Image ? IMAGE_EXTENSIONS : DOCUMENT_EXTENSIONS).join(',');
}

export function kindOf(file: File): PageAssetKind | null {
	const ext = file.name.slice(file.name.lastIndexOf('.')).toLowerCase();
	if (IMAGE_EXTENSIONS.includes(ext)) return PageAssetKind.Image;
	if (DOCUMENT_EXTENSIONS.includes(ext)) return PageAssetKind.Document;
	return null;
}

/** Returns an error message for files the backend would reject, or null if the file is fine. */
export function checkFile(file: File, expected?: PageAssetKind): string | null {
	const kind = kindOf(file);
	if (!kind || (expected && kind !== expected)) return 'Dit bestandstype wordt niet ondersteund.';
	if (file.size > PAGE_ASSET_MAX_BYTES) return 'Bestand is groter dan 25 MB.';
	return null;
}

export function uploadPageAsset(pageId: string, file: File): Promise<PageAssetDto> {
	return apiClient.uploadPageAsset(pageId, { data: file, fileName: file.name });
}
