import { serverApiClient } from '$lib/server/api/client';
import { isNotFound } from '$lib/gallery';
import type { PageServerLoad } from './$types';

export const load: PageServerLoad = async ({ params, fetch, cookies }) => {
	const client = serverApiClient(cookies, fetch);

	try {
		const photo = await client.photosGET(params.id);
		return {
			photo: { ...photo, tags: photo.tags.map((tag) => ({ ...tag })) },
			notFound: false,
			error: false
		};
	} catch (e) {
		return { photo: null, notFound: isNotFound(e), error: true };
	}
};
