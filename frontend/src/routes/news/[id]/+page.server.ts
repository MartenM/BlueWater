import { serverApiClient } from '$lib/server/api/client';
import { markdownToPlainText } from '$lib/markdown';
import { metaDescription, type PageMeta } from '$lib/site';
import type { PageServerLoad } from './$types';

export const load: PageServerLoad = async ({ params, fetch, cookies }) => {
	const client = serverApiClient(cookies, fetch);

	try {
		const post = await client.newsGET2(params.id);
		const meta: PageMeta = {
			title: post.title,
			description: metaDescription(markdownToPlainText(post.shortText)),
			type: 'article'
		};
		return { post: { ...post }, error: false, meta };
	} catch {
		return { post: null, error: true };
	}
};
