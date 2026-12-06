<script lang="ts">
	import { onMount } from 'svelte';
	import { SvelteSet } from 'svelte/reactivity';
	import { resolve } from '$app/paths';
	import { BlueAlert, Button, DataTable, breadcrumbs } from '#lib';
	import { AlertLevel } from '#lib/alert.ts';
	import {
		ReviewRequest,
		type ModerationQueueDto,
		type PendingTagDto,
		type PendingTitleDto
	} from '#lib/api/apiClient.ts';
	import { apiClient } from '#lib/api/client.ts';
	import PhotoImage from '#lib/components/gallery/PhotoImage.svelte';

	type Kind = 'tags' | 'titles';

	let queue = $state<ModerationQueueDto | null>(null);
	let loading = $state(true);
	let loadError = $state(false);
	let actionError = $state<string | null>(null);
	let busy = $state(false);

	const selected: Record<Kind, SvelteSet<string>> = {
		tags: new SvelteSet<string>(),
		titles: new SvelteSet<string>()
	};

	async function load() {
		try {
			queue = await apiClient.getGalleryModerationQueue();
			loadError = false;
		} catch {
			loadError = true;
		} finally {
			loading = false;
		}
	}

	async function review(kind: Kind, ids: string[], approve: boolean) {
		if (ids.length === 0) return;
		busy = true;
		actionError = null;
		try {
			const request = new ReviewRequest({ ids, approve });
			if (kind === 'tags') await apiClient.reviewPhotoTags(request);
			else await apiClient.reviewPhotoTitles(request);
			for (const id of ids) selected[kind].delete(id);
			await load();
		} catch {
			actionError = 'Beoordelen is mislukt. Probeer het later opnieuw.';
		} finally {
			busy = false;
		}
	}

	function toggle(kind: Kind, id: string, checked: boolean) {
		if (checked) selected[kind].add(id);
		else selected[kind].delete(id);
	}

	function allSelected(kind: Kind, items: { id: string }[]) {
		return items.every((item) => selected[kind].has(item.id));
	}

	function toggleAll(kind: Kind, items: { id: string }[], checked: boolean) {
		for (const item of items) toggle(kind, item.id, checked);
	}

	onMount(load);

	$effect(() => {
		breadcrumbs.set([{ label: 'Foto moderatie' }]);
		return () => breadcrumbs.clear();
	});
</script>

<h1 class="text-2xl font-bold text-gray-900">Foto moderatie</h1>

{#if actionError}
	<div class="mt-4">
		<BlueAlert level={AlertLevel.Danger}>{actionError}</BlueAlert>
	</div>
{/if}

{#snippet thumbnail(photoId: string, version: string | undefined)}
	<a href={resolve('/gallery/photo/[id]', { id: photoId })} class="block w-16">
		<PhotoImage id={photoId} {version} class="aspect-square w-16 rounded-md object-cover" />
	</a>
{/snippet}

{#snippet reviewButtons(kind: Kind, id: string)}
	<div class="flex gap-2">
		<Button size="sm" variant="success" disabled={busy} onclick={() => review(kind, [id], true)}>
			Goedkeuren
		</Button>
		<Button size="sm" variant="danger" disabled={busy} onclick={() => review(kind, [id], false)}>
			Afwijzen
		</Button>
	</div>
{/snippet}

{#snippet tagCheckCell(item: PendingTagDto)}
	<input
		type="checkbox"
		checked={selected.tags.has(item.id)}
		onchange={(e) => toggle('tags', item.id, e.currentTarget.checked)}
		aria-label="Selecteer {item.taggedUserName}"
		class="rounded border-gray-300"
	/>
{/snippet}
{#snippet tagPhotoCell(item: PendingTagDto)}
	{@render thumbnail(item.photoId, item.thumbnailVersion)}
{/snippet}
{#snippet tagDetailCell(item: PendingTagDto)}
	<div class="font-medium text-gray-900">{item.taggedUserName}</div>
	<div class="text-xs text-gray-500">{item.albumTitle}</div>
{/snippet}
{#snippet tagDateCell(item: PendingTagDto)}
	<span class="text-gray-600">{item.createdAt.toLocaleDateString('nl-NL')}</span>
{/snippet}
{#snippet tagActionCell(item: PendingTagDto)}
	{@render reviewButtons('tags', item.id)}
{/snippet}

{#snippet titleCheckCell(item: PendingTitleDto)}
	<input
		type="checkbox"
		checked={selected.titles.has(item.id)}
		onchange={(e) => toggle('titles', item.id, e.currentTarget.checked)}
		aria-label="Selecteer titel {item.text}"
		class="rounded border-gray-300"
	/>
{/snippet}
{#snippet titlePhotoCell(item: PendingTitleDto)}
	{@render thumbnail(item.photoId, item.thumbnailVersion)}
{/snippet}
{#snippet titleDetailCell(item: PendingTitleDto)}
	<div class="font-medium text-gray-900">{item.text}</div>
	<div class="text-xs text-gray-500">
		{item.albumTitle}
		{#if item.currentApprovedTitle}
			· huidige titel: {item.currentApprovedTitle}
		{/if}
	</div>
{/snippet}
{#snippet titleDateCell(item: PendingTitleDto)}
	<span class="text-gray-600">{item.createdAt.toLocaleDateString('nl-NL')}</span>
{/snippet}
{#snippet titleActionCell(item: PendingTitleDto)}
	{@render reviewButtons('titles', item.id)}
{/snippet}

{#snippet bulkButtons(kind: Kind)}
	<div class="flex gap-2">
		<Button
			size="sm"
			variant="success"
			disabled={busy || selected[kind].size === 0}
			onclick={() => review(kind, [...selected[kind]], true)}
		>
			Goedkeuren geselecteerd
		</Button>
		<Button
			size="sm"
			variant="danger"
			disabled={busy || selected[kind].size === 0}
			onclick={() => review(kind, [...selected[kind]], false)}
		>
			Afwijzen geselecteerd
		</Button>
	</div>
{/snippet}

{#snippet groupHeader(kind: Kind, submitterName: string, items: { id: string }[])}
	<div class="mt-6 flex items-center justify-between">
		<h3 class="text-sm font-semibold text-gray-900">Ingediend door {submitterName}</h3>
		<label class="flex items-center gap-2 text-sm text-gray-600">
			<input
				type="checkbox"
				checked={allSelected(kind, items)}
				onchange={(e) => toggleAll(kind, items, e.currentTarget.checked)}
				class="rounded border-gray-300"
			/>
			Selecteer alles
		</label>
	</div>
{/snippet}

{#if loading}
	<p class="mt-6 text-sm text-gray-600">Laden…</p>
{:else if loadError || !queue}
	<div class="mt-6">
		<BlueAlert level={AlertLevel.Danger}>De moderatielijst kon niet worden geladen.</BlueAlert>
	</div>
{:else}
	<section class="mt-8" aria-labelledby="tags-heading">
		<div class="flex items-center justify-between gap-4">
			<h2 id="tags-heading" class="text-lg font-semibold text-gray-900">Leden op de foto</h2>
			{#if queue.tags.length > 0}
				{@render bulkButtons('tags')}
			{/if}
		</div>
		{#if queue.tags.length === 0}
			<p class="mt-2 text-sm text-gray-600">Niets te beoordelen.</p>
		{/if}
		{#each queue.tags as group (group.submitterId)}
			{@render groupHeader('tags', group.submitterName, group.items)}
			<DataTable
				columns={[
					{ header: 'Selectie', cell: tagCheckCell },
					{ header: 'Foto', cell: tagPhotoCell },
					{ header: 'Lid', cell: tagDetailCell },
					{ header: 'Ingediend', cell: tagDateCell },
					{ header: 'Acties', cell: tagActionCell }
				]}
				items={group.items}
			/>
		{/each}
	</section>

	<section class="mt-12" aria-labelledby="titles-heading">
		<div class="flex items-center justify-between gap-4">
			<h2 id="titles-heading" class="text-lg font-semibold text-gray-900">Foto titels</h2>
			{#if queue.titles.length > 0}
				{@render bulkButtons('titles')}
			{/if}
		</div>
		{#if queue.titles.length === 0}
			<p class="mt-2 text-sm text-gray-600">Niets te beoordelen.</p>
		{/if}
		{#each queue.titles as group (group.submitterId)}
			{@render groupHeader('titles', group.submitterName, group.items)}
			<DataTable
				columns={[
					{ header: 'Selectie', cell: titleCheckCell },
					{ header: 'Foto', cell: titlePhotoCell },
					{ header: 'Titel', cell: titleDetailCell },
					{ header: 'Ingediend', cell: titleDateCell },
					{ header: 'Acties', cell: titleActionCell }
				]}
				items={group.items}
			/>
		{/each}
	</section>
{/if}
