<script lang="ts">
	import { untrack } from 'svelte';
	import { pushState } from '$app/navigation';
	import { apiClient } from '$lib/api/client';
	import { Pagination } from '$lib';
	import AlbumCard from '$lib/components/gallery/AlbumCard.svelte';
	import { ALBUM_PAGE_SIZE } from '$lib/gallery';
	import type { PageProps } from './$types';

	let { data }: PageProps = $props();

	let currentPage = $state(untrack(() => data.page));
	let items = $state(untrack(() => data.items));
	let totalCount = $state(untrack(() => data.totalCount));
	let error = $state(untrack(() => data.error));

	const totalPages = $derived(Math.max(1, Math.ceil(totalCount / ALBUM_PAGE_SIZE)));

	function handlePageChange(next: number) {
		currentPage = next;
		// eslint-disable-next-line svelte/no-navigation-without-resolve -- query string on the current route, not a literal resolve() can check
		pushState(`?page=${next}`, {});
		apiClient
			.albumsGET(next, ALBUM_PAGE_SIZE, undefined)
			.then((result) => {
				items = result.items;
				totalCount = result.totalCount;
				error = false;
			})
			.catch(() => {
				error = true;
			});
	}
</script>

<div class="mx-auto max-w-6xl px-4 py-12 sm:px-6 lg:px-8">
	<h1 class="text-2xl font-bold text-gray-900">Foto's</h1>
	{#if error}
		<p class="mt-4 text-sm text-gray-600">Albums konden niet worden geladen.</p>
	{:else if items.length === 0}
		<p class="mt-4 text-sm text-gray-600">Er zijn nog geen albums.</p>
	{:else}
		<div class="mt-6 grid grid-cols-2 gap-4 sm:grid-cols-3 lg:grid-cols-4">
			{#each items as album (album.id)}
				<AlbumCard {album} />
			{/each}
		</div>
		<Pagination page={currentPage} {totalPages} onPageChange={handlePageChange} />
	{/if}
</div>
