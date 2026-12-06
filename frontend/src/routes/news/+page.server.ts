import { serverApiClient } from '#lib/server/api/client.ts';
import type { PageMeta } from '#lib/site.ts';
import type { PageServerLoad } from './$types';

const NEWS_PAGE_SIZE = 5;

const meta: PageMeta = { title: 'Nieuws' };

export const load: PageServerLoad = async ({ url, fetch, cookies }) => {
	const page = Number(url.searchParams.get('page') ?? '1') || 1;
	const client = serverApiClient(cookies, fetch);

	try {
		const result = await client.newsGET(page, NEWS_PAGE_SIZE);
		return {
			meta,
			page,
			items: result.items.map((item) => ({ ...item })),
			totalCount: result.totalCount,
			error: false
		};
	} catch {
		return { meta, page, items: [], totalCount: 0, error: true };
	}
};
