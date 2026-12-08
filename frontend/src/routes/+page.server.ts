import type { FeaturedBlock } from '#lib/featured.ts';
import { serverApiClient } from '#lib/server/api/client.ts';
import type { PageServerLoad } from './$types';

export const load: PageServerLoad = async ({ fetch, cookies }) => {
	let featured: FeaturedBlock | undefined;
	try {
		const block = await serverApiClient(cookies, fetch).getFeaturedBlock();
		// Plain objects: SvelteKit can't serialize the generated DTO class instances.
		featured = { isPinned: block.isPinned, items: block.items.map((item) => ({ ...item })) };
	} catch {
		// The featured block is decoration; never fail the homepage over it.
		featured = undefined;
	}
	return { featured };
};
