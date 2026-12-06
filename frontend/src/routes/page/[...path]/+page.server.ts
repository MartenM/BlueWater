import { error, redirect } from '@sveltejs/kit';
import type { PageViewDto } from '#lib/api/apiClient.ts';
import { serverApiClient } from '#lib/server/api/client.ts';
import type { PageMeta } from '#lib/site.ts';
import type { PageServerLoad } from './$types';

function status(err: unknown): number | undefined {
	return typeof err === 'object' &&
		err !== null &&
		'status' in err &&
		typeof err.status === 'number'
		? err.status
		: undefined;
}

// CMS pages are always SSR, even members-only/restricted ones: a page's visibility is only known
// after fetching it, and the login-redirect (anonymous) vs 404 (logged in, no access) behaviour needs
// a server load. serverApiClient forwards the visitor's access token.
export const load: PageServerLoad = async ({ params, url, cookies, fetch }) => {
	let result;
	try {
		result = await serverApiClient(cookies, fetch).getPageByPath(params.path);
	} catch (err) {
		const code = status(err);
		if (code === 401) {
			redirect(303, `/login?redirectTo=${encodeURIComponent(url.pathname)}`);
		}
		if (code === 404) {
			error(404, 'Pagina niet gevonden');
		}
		throw err;
	}

	if (result.redirectTo) {
		redirect(301, result.redirectTo);
	}
	if (!result.page) {
		error(404, 'Pagina niet gevonden');
	}

	// structuredClone turns the generated DTO class instances into plain objects SvelteKit can serialize.
	return {
		page: structuredClone(result.page) as PageViewDto,
		meta: { title: result.page.title } satisfies PageMeta
	};
};
