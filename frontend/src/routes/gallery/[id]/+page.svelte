<script lang="ts">
	import { resolve } from '$app/paths';
	import { Eye } from '@lucide/svelte';
	import { breadcrumbs } from '$lib';
	import { PhotoStatus } from '$lib/api/apiClient';
	import PhotoImage from '$lib/components/gallery/PhotoImage.svelte';
	import GalleryNotFound from '$lib/components/gallery/GalleryNotFound.svelte';
	import { galleryDateFormatter } from '$lib/gallery';
	import type { PageProps } from './$types';

	let { data }: PageProps = $props();

	const album = $derived(data.album);

	$effect(() => {
		if (!album) return;
		breadcrumbs.set([{ label: "Foto's", href: '/gallery' }, { label: album.title }]);
		return () => breadcrumbs.clear();
	});
</script>

<div class="mx-auto max-w-6xl px-4 py-12 sm:px-6 lg:px-8">
	{#if data.notFound}
		<GalleryNotFound />
	{:else if data.error || !album}
		<p class="text-sm text-gray-600">Album kon niet worden geladen.</p>
	{:else}
		<h1 class="text-2xl font-bold text-gray-900">{album.title}</h1>
		<p class="mt-1 text-sm text-gray-500">
			{#if album.date}
				<time datetime={album.date.toISOString()}>{galleryDateFormatter.format(album.date)}</time>
				·
			{/if}
			{album.photos.length}
			{album.photos.length === 1 ? 'foto' : "foto's"}
		</p>
		{#if album.agendaItemId && album.agendaItemTitle}
			<p class="mt-1 text-sm text-gray-600">
				Bij agenda-item:
				<a
					href={resolve('/agenda/[id]', { id: album.agendaItemId })}
					class="font-medium text-primary-hover hover:underline">{album.agendaItemTitle}</a
				>
			</p>
		{/if}

		{#if album.photos.length === 0}
			<p class="mt-6 text-sm text-gray-600">Dit album bevat nog geen foto's.</p>
		{:else}
			<ul class="mt-6 grid grid-cols-3 gap-2 sm:grid-cols-4 lg:grid-cols-6">
				{#each album.photos as photo (photo.id)}
					<li>
						{#if photo.status === PhotoStatus.Ready}
							<a href={resolve('/gallery/photo/[id]', { id: photo.id })} class="group block">
								<PhotoImage
									id={photo.id}
									version={photo.thumbnailVersion}
									class="aspect-square w-full rounded-md object-cover group-hover:opacity-90"
								/>
								{#if photo.approvedTitle}
									<span class="mt-1 block truncate text-xs text-gray-700"
										>{photo.approvedTitle}</span
									>
								{/if}
								<span class="mt-1 flex items-center gap-1 text-xs text-gray-500">
									<Eye class="size-3" aria-hidden="true" />
									<span class="sr-only">Bekeken:</span>
									{photo.viewCount}
								</span>
							</a>
						{:else}
							<PhotoImage
								id={photo.id}
								processing={photo.status === PhotoStatus.Processing}
								class="aspect-square w-full rounded-md"
							/>
						{/if}
					</li>
				{/each}
			</ul>
		{/if}
	{/if}
</div>
