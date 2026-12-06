import { serverApiClient } from '#lib/server/api/client.ts';
import { markdownToPlainText } from '#lib/markdown.ts';
import { metaDescription, type PageMeta } from '#lib/site.ts';
import type { PageServerLoad } from './$types';

const dateFormatter = new Intl.DateTimeFormat('nl-NL', {
	day: 'numeric',
	month: 'long',
	year: 'numeric'
});

export const load: PageServerLoad = async ({ params, fetch, cookies }) => {
	const client = serverApiClient(cookies, fetch);

	try {
		const item = await client.agendaGET2(params.id);
		const when = [dateFormatter.format(item.date), item.time].filter(Boolean).join(' ');
		const meta: PageMeta = {
			title: item.title,
			description: metaDescription(`${when} — ${markdownToPlainText(item.description)}`)
		};
		return { item: { ...item }, error: false, meta };
	} catch {
		return { item: null, error: true };
	}
};
