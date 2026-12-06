import { serverApiClient } from '#lib/server/api/client.ts';
import { isNotFound, photoUrl } from '#lib/gallery.ts';
import type { PageMeta } from '#lib/site.ts';
import type { PageServerLoad } from './$types';

export const load: PageServerLoad = async ({ params, fetch, cookies }) => {
	const client = serverApiClient(cookies, fetch);

	try {
		const photo = await client.photosGET(params.id);
		const meta: PageMeta = {
			title: photo.approvedTitle ?? `Foto uit ${photo.albumTitle}`,
			description: photo.approvedTitle ? `Foto uit ${photo.albumTitle}` : undefined,
			image: photo.displayVersion ? photoUrl(photo.id, 'display', photo.displayVersion) : undefined
		};
		return {
			photo: { ...photo, tags: photo.tags.map((tag) => ({ ...tag })) },
			notFound: false,
			error: false,
			meta
		};
	} catch (e) {
		return { photo: null, notFound: isNotFound(e), error: true };
	}
};
