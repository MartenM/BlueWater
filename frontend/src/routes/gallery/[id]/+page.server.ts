import { serverApiClient } from '#lib/server/api/client.ts';
import { galleryDateFormatter, isNotFound, photoUrl } from '#lib/gallery.ts';
import { PhotoStatus } from '#lib/api/apiClient.ts';
import type { PageMeta } from '#lib/site.ts';
import type { PageServerLoad } from './$types';

export const load: PageServerLoad = async ({ params, fetch, cookies }) => {
	const client = serverApiClient(cookies, fetch);

	try {
		const album = await client.albumsGET2(params.id);
		const cover = album.photos.find((p) => p.status === PhotoStatus.Ready && p.displayVersion);
		const count = `${album.photos.length} ${album.photos.length === 1 ? 'foto' : "foto's"}`;
		const meta: PageMeta = {
			title: album.title,
			description: album.date ? `${galleryDateFormatter.format(album.date)} · ${count}` : count,
			// Only someone who could load the album gets here, so its photos are reachable for them too.
			image: cover ? photoUrl(cover.id, 'display', cover.displayVersion!) : undefined
		};
		return {
			album: { ...album, photos: album.photos.map((photo) => ({ ...photo })) },
			notFound: false,
			error: false,
			meta
		};
	} catch (e) {
		return { album: null, notFound: isNotFound(e), error: true };
	}
};
