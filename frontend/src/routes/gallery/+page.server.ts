import { serverApiClient } from '$lib/server/api/client';
import { ALBUM_PAGE_SIZE } from '$lib/gallery';
import type { PageServerLoad } from './$types';

export const load: PageServerLoad = async ({ url, fetch, cookies }) => {
	const page = Number(url.searchParams.get('page') ?? '1') || 1;
	const client = serverApiClient(cookies, fetch);

	try {
		const result = await client.albumsGET(page, ALBUM_PAGE_SIZE, undefined);
		return {
			page,
			items: result.items.map((item) => ({ ...item })),
			totalCount: result.totalCount,
			error: false
		};
	} catch {
		return { page, items: [], totalCount: 0, error: true };
	}
};
