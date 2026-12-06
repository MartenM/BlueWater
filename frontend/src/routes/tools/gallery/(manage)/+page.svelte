<script lang="ts">
	import { onMount } from 'svelte';
	import { resolve } from '$app/paths';
	import { Button, DataTable, Pagination, breadcrumbs, galleryDateFormatter } from '#lib';
	import type { AlbumSummaryDto } from '#lib/api/apiClient.ts';
	import { apiClient } from '#lib/api/client.ts';

	let items = $state<AlbumSummaryDto[]>([]);
	let totalCount = $state(0);
	let page = $state(1);
	const pageSize = 25;
	let error = $state(false);
	let loading = $state(true);

	const totalPages = $derived(Math.ceil(totalCount / pageSize));

	async function load() {
		loading = true;
		try {
			const result = await apiClient.albumsGET(page, pageSize, undefined);
			items = result.items ?? [];
			totalCount = result.totalCount;
			error = false;
		} catch {
			error = true;
		} finally {
			loading = false;
		}
	}

	function goToPage(p: number) {
		page = p;
		load();
	}

	onMount(load);

	$effect(() => {
		breadcrumbs.set([{ label: 'Fotoalbums' }]);
		return () => breadcrumbs.clear();
	});
</script>

<div class="flex items-center justify-between">
	<h1 class="text-2xl font-bold text-gray-900">Fotoalbums</h1>
	<div class="flex items-center gap-4">
		<a
			href={resolve('/tools/gallery/(manage)/settings')}
			class="text-sm font-medium text-primary-hover hover:underline"
		>
			Instellingen
		</a>
		<Button href={resolve('/tools/gallery/(manage)/new')}>Nieuw album</Button>
	</div>
</div>

{#snippet titleCell(item: AlbumSummaryDto)}
	<a
		href={resolve('/tools/gallery/(manage)/[id]', { id: item.id })}
		class="font-medium text-primary hover:underline"
	>
		{item.title}
	</a>
{/snippet}
{#snippet dateCell(item: AlbumSummaryDto)}
	<span class="text-gray-600">{item.date ? galleryDateFormatter.format(item.date) : '—'}</span>
{/snippet}
{#snippet countCell(item: AlbumSummaryDto)}
	<span class="text-gray-600">{item.photoCount}</span>
{/snippet}
{#snippet statusCell(item: AlbumSummaryDto)}
	<div class="flex gap-1">
		{#if !item.isPublished}
			<span
				class="inline-flex items-center rounded-full bg-gray-100 px-2 py-0.5 text-xs font-medium text-gray-700"
			>
				Concept
			</span>
		{/if}
		{#if item.isPublic}
			<span
				class="inline-flex items-center rounded-full bg-amber-100 px-2 py-0.5 text-xs font-medium text-amber-800"
			>
				Openbaar
			</span>
		{/if}
	</div>
{/snippet}

<DataTable
	columns={[
		{ header: 'Titel', cell: titleCell },
		{ header: 'Datum', cell: dateCell },
		{ header: "Foto's", cell: countCell },
		{ header: 'Status', cell: statusCell }
	]}
	{items}
	{loading}
	error={error ? 'Albums konden niet worden geladen.' : undefined}
	emptyMessage="Nog geen albums."
/>

{#if totalPages > 1}
	<div class="mt-4">
		<Pagination {page} {totalPages} onPageChange={goToPage} />
	</div>
{/if}
