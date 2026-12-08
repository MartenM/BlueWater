<script lang="ts">
	import { untrack } from 'svelte';
	import { SvelteSet } from 'svelte/reactivity';
	import { page } from '$app/state';
	import { resolve } from '$app/paths';
	import Check from '@lucide/svelte/icons/check';
	import X from '@lucide/svelte/icons/x';
	import {
		AsyncContent,
		BlueAlert,
		Button,
		DataTable,
		PageHeader,
		Tabs,
		breadcrumbs,
		resource
	} from '#lib';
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
	type Row<T> = T & { submitterName: string };

	const queue = resource(() => apiClient.getGalleryModerationQueue());

	let activeTab = $state<Kind>(
		untrack(() => (page.url.searchParams.get('tab') === 'titles' ? 'titles' : 'tags'))
	);
	let actionError = $state<string | null>(null);
	// Ids currently being reviewed: disables just those rows (or the bulk bar) while in flight.
	const pending = new SvelteSet<string>();
	const selected: Record<Kind, SvelteSet<string>> = {
		tags: new SvelteSet<string>(),
		titles: new SvelteSet<string>()
	};

	// Flatten the per-submitter groups; the backend's group order keeps each submitter's rows together.
	function flatten<T>(groups: { submitterName: string; items: T[] }[]): Row<T>[] {
		return groups.flatMap((g) =>
			g.items.map((item) => ({ ...item, submitterName: g.submitterName }))
		);
	}

	function rowsFor(data: ModerationQueueDto) {
		return { tags: flatten(data.tags), titles: flatten(data.titles) };
	}

	async function review(kind: Kind, ids: string[], approve: boolean) {
		if (ids.length === 0) return;
		actionError = null;
		for (const id of ids) pending.add(id);
		try {
			const request = new ReviewRequest({ ids, approve });
			if (kind === 'tags') await apiClient.reviewPhotoTags(request);
			else await apiClient.reviewPhotoTitles(request);
			for (const id of ids) selected[kind].delete(id);
			await queue.reload();
		} catch {
			actionError = 'Beoordelen is mislukt. Probeer het later opnieuw.';
		} finally {
			for (const id of ids) pending.delete(id);
		}
	}

	function toggle(kind: Kind, id: string, checked: boolean) {
		if (checked) selected[kind].add(id);
		else selected[kind].delete(id);
	}

	function toggleAll(kind: Kind, items: { id: string }[], checked: boolean) {
		if (checked) for (const item of items) selected[kind].add(item.id);
		else selected[kind].clear();
	}

	$effect(() => {
		breadcrumbs.set([{ label: 'Foto moderatie' }]);
		return () => breadcrumbs.clear();
	});
</script>

<PageHeader title="Foto moderatie" />

{#snippet thumbnail(photoId: string, version: string | undefined)}
	<a href={resolve('/gallery/photo/[id]', { id: photoId })} class="block w-12">
		<PhotoImage id={photoId} {version} class="aspect-square w-12 rounded-md object-cover" />
	</a>
{/snippet}

{#snippet checkbox(kind: Kind, id: string, label: string)}
	<input
		type="checkbox"
		checked={selected[kind].has(id)}
		onchange={(e) => toggle(kind, id, e.currentTarget.checked)}
		aria-label={label}
		class="rounded border-gray-300"
	/>
{/snippet}

{#snippet submitted(item: { submitterName: string; createdAt: Date })}
	<div class="text-gray-700">{item.submitterName}</div>
	<div class="text-xs text-gray-500">
		{item.createdAt.toLocaleDateString('nl-NL', { day: 'numeric', month: 'short' })}
	</div>
{/snippet}

{#snippet rowActions(kind: Kind, id: string)}
	<div class="flex justify-end gap-1">
		<button
			type="button"
			aria-label="Goedkeuren"
			title="Goedkeuren"
			disabled={pending.has(id)}
			onclick={() => review(kind, [id], true)}
			class="rounded-md border border-gray-300 p-1.5 text-gray-500 hover:border-green-600 hover:bg-green-50 hover:text-green-700 disabled:opacity-50"
		>
			<Check class="size-4" />
		</button>
		<button
			type="button"
			aria-label="Afwijzen"
			title="Afwijzen"
			disabled={pending.has(id)}
			onclick={() => review(kind, [id], false)}
			class="rounded-md border border-gray-300 p-1.5 text-gray-500 hover:border-red-600 hover:bg-red-50 hover:text-red-700 disabled:opacity-50"
		>
			<X class="size-4" />
		</button>
	</div>
{/snippet}

{#snippet tagCheckCell(item: Row<PendingTagDto>)}
	{@render checkbox('tags', item.id, `Selecteer ${item.taggedUserName}`)}
{/snippet}
{#snippet tagPhotoCell(item: Row<PendingTagDto>)}
	{@render thumbnail(item.photoId, item.thumbnailVersion)}
{/snippet}
{#snippet tagDetailCell(item: Row<PendingTagDto>)}
	<div class="font-medium text-gray-900">{item.taggedUserName}</div>
	<div class="text-xs text-gray-500">{item.albumTitle}</div>
{/snippet}
{#snippet tagSubmittedCell(item: Row<PendingTagDto>)}
	{@render submitted(item)}
{/snippet}
{#snippet tagActionCell(item: Row<PendingTagDto>)}
	{@render rowActions('tags', item.id)}
{/snippet}

{#snippet titleCheckCell(item: Row<PendingTitleDto>)}
	{@render checkbox('titles', item.id, `Selecteer titel ${item.text}`)}
{/snippet}
{#snippet titlePhotoCell(item: Row<PendingTitleDto>)}
	{@render thumbnail(item.photoId, item.thumbnailVersion)}
{/snippet}
{#snippet titleDetailCell(item: Row<PendingTitleDto>)}
	<div class="font-medium text-gray-900">{item.text}</div>
	<div class="text-xs text-gray-500">
		{item.albumTitle}
		{#if item.currentApprovedTitle}
			· huidige titel: {item.currentApprovedTitle}
		{/if}
	</div>
{/snippet}
{#snippet titleSubmittedCell(item: Row<PendingTitleDto>)}
	{@render submitted(item)}
{/snippet}
{#snippet titleActionCell(item: Row<PendingTitleDto>)}
	{@render rowActions('titles', item.id)}
{/snippet}

{#snippet selectionBar(kind: Kind, items: { id: string }[])}
	{@const count = selected[kind].size}
	{@const busy = [...selected[kind]].some((id) => pending.has(id))}
	<div class="mt-4 flex min-h-9 flex-wrap items-center gap-x-4 gap-y-2 text-sm">
		<label class="flex items-center gap-2 text-gray-600">
			<input
				type="checkbox"
				checked={items.length > 0 && items.every((item) => selected[kind].has(item.id))}
				onchange={(e) => toggleAll(kind, items, e.currentTarget.checked)}
				class="rounded border-gray-300"
			/>
			Selecteer alles
		</label>
		{#if count > 0}
			<span class="text-gray-500">{count} geselecteerd</span>
			<div class="flex items-center gap-2">
				<Button size="sm" disabled={busy} onclick={() => review(kind, [...selected[kind]], true)}>
					Goedkeuren
				</Button>
				<Button
					size="sm"
					variant="secondary"
					disabled={busy}
					onclick={() => review(kind, [...selected[kind]], false)}
				>
					Afwijzen
				</Button>
			</div>
			<button
				type="button"
				class="text-gray-500 hover:text-gray-700 hover:underline"
				onclick={() => selected[kind].clear()}
			>
				Selectie wissen
			</button>
		{/if}
	</div>
{/snippet}

<div class="mt-6">
	<AsyncContent resource={queue} errorMessage="De moderatielijst kon niet worden geladen.">
		{#snippet children(data)}
			{@const rows = rowsFor(data)}
			<Tabs
				tabs={[
					{ id: 'tags', label: 'Leden op de foto', count: rows.tags.length },
					{ id: 'titles', label: 'Foto titels', count: rows.titles.length }
				]}
				bind:active={activeTab}
				param="tab"
			/>

			{#if rows[activeTab].length === 0}
				<p class="mt-4 text-sm text-gray-600">Niets te beoordelen.</p>
			{:else}
				{@render selectionBar(activeTab, rows[activeTab])}
				{#if actionError}
					<div class="mt-2">
						<BlueAlert level={AlertLevel.Danger}>{actionError}</BlueAlert>
					</div>
				{/if}
				{#if activeTab === 'tags'}
					<DataTable
						columns={[
							{
								header: 'Selectie',
								cell: tagCheckCell,
								thClass: 'w-10 px-4 py-1 text-transparent select-none'
							},
							{ header: 'Foto', cell: tagPhotoCell },
							{ header: 'Lid', cell: tagDetailCell },
							{ header: 'Ingediend', cell: tagSubmittedCell },
							{
								header: 'Acties',
								cell: tagActionCell,
								thClass: 'px-4 py-1 text-right font-medium text-gray-500'
							}
						]}
						items={rows.tags}
					/>
				{:else}
					<DataTable
						columns={[
							{
								header: 'Selectie',
								cell: titleCheckCell,
								thClass: 'w-10 px-4 py-1 text-transparent select-none'
							},
							{ header: 'Foto', cell: titlePhotoCell },
							{ header: 'Titel', cell: titleDetailCell },
							{ header: 'Ingediend', cell: titleSubmittedCell },
							{
								header: 'Acties',
								cell: titleActionCell,
								thClass: 'px-4 py-1 text-right font-medium text-gray-500'
							}
						]}
						items={rows.titles}
					/>
				{/if}
			{/if}
		{/snippet}
	</AsyncContent>
</div>
