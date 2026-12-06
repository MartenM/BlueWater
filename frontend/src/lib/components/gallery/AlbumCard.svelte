<script lang="ts">
	import { resolve } from '$app/paths';
	import type { IAlbumSummaryDto } from '#lib/api/apiClient.ts';
	import { galleryDateFormatter } from '#lib/gallery.ts';
	import PhotoImage from './PhotoImage.svelte';

	let { album }: { album: IAlbumSummaryDto } = $props();
</script>

<a
	href={resolve('/gallery/[id]', { id: album.id })}
	class="group block overflow-hidden rounded-md border border-gray-200 bg-white shadow-sm hover:border-primary"
>
	{#if album.coverPhotoId}
		<PhotoImage
			id={album.coverPhotoId}
			version={album.coverThumbnailVersion}
			alt={album.title}
			class="aspect-square w-full object-cover"
		/>
	{:else}
		<PhotoImage id={album.id} alt={album.title} class="aspect-square w-full" />
	{/if}
	<div class="p-3">
		<h2 class="truncate text-sm font-semibold text-gray-900 group-hover:underline">
			{album.title}
		</h2>
		<p class="mt-0.5 text-xs text-gray-500">
			{#if album.date}
				<time datetime={album.date.toISOString()}>{galleryDateFormatter.format(album.date)}</time>
				·
			{/if}
			{album.photoCount}
			{album.photoCount === 1 ? 'foto' : "foto's"}
		</p>
	</div>
</a>
