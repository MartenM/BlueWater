import { serverApiClient } from '$lib/server/api/client';
import { isNotFound } from '$lib/gallery';
import type { PageServerLoad } from './$types';

export const load: PageServerLoad = async ({ params, fetch, cookies }) => {
	const client = serverApiClient(cookies, fetch);

	try {
		const album = await client.albumsGET2(params.id);
		return {
			album: { ...album, photos: album.photos.map((photo) => ({ ...photo })) },
			notFound: false,
			error: false
		};
	} catch (e) {
		return { album: null, notFound: isNotFound(e), error: true };
	}
};
