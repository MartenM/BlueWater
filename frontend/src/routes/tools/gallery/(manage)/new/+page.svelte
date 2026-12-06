<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { apiClient } from '#lib/api/client.ts';
	import { AlbumForm, breadcrumbs } from '#lib';
	import type { UpsertAlbumRequest } from '#lib/api/apiClient.ts';

	async function handleCreate(request: UpsertAlbumRequest) {
		const album = await apiClient.albumsPOST(request);
		goto(resolve('/tools/gallery/(manage)/[id]', { id: album.id }));
	}

	$effect(() => {
		breadcrumbs.set([{ label: 'Fotoalbums', href: '/tools/gallery' }, { label: 'Nieuw album' }]);
		return () => breadcrumbs.clear();
	});
</script>

<div class="max-w-2xl">
	<h1 class="text-2xl font-bold text-gray-900">Nieuw album</h1>
	<div class="mt-6">
		<AlbumForm submitLabel="Aanmaken" onSubmit={handleCreate} />
	</div>
</div>
