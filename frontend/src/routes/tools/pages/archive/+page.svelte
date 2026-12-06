<script lang="ts">
	import { onMount } from 'svelte';
	import { resolve } from '$app/paths';
	import { Button, DataTable, Modal, breadcrumbs } from '#lib';
	import { RestoreContentBatchRequest } from '#lib/api/apiClient.ts';
	import type { ArchivedContentBatchDto, ContentNodeAdminDto } from '#lib/api/apiClient.ts';
	import { apiClient } from '#lib/api/client.ts';
	import { FormState } from '#lib/forms/formState.svelte.ts';
	import ParentPicker from '#lib/components/pages-admin/ParentPicker.svelte';
	import { typeLabels } from '#lib/components/pages-admin/tree.ts';

	let items = $state<ArchivedContentBatchDto[]>([]);
	let tree = $state<ContentNodeAdminDto[]>([]);
	let loading = $state(true);
	let error = $state(false);

	let restoreDialog = $state<HTMLDialogElement>();
	let target = $state<ArchivedContentBatchDto | null>(null);
	let toOriginal = $state(true);
	let newParentId = $state<string | null>(null);
	const form = new FormState();

	const dateFormat = new Intl.DateTimeFormat('nl-NL', { dateStyle: 'medium', timeStyle: 'short' });

	$effect(() => {
		breadcrumbs.set([{ label: "Pagina's", href: resolve('/tools/pages') }, { label: 'Archief' }]);
		return () => breadcrumbs.clear();
	});

	async function load() {
		[items, tree] = await Promise.all([apiClient.listArchivedContent(), apiClient.getPageTree()]);
	}

	onMount(async () => {
		try {
			await load();
		} catch {
			error = true;
		} finally {
			loading = false;
		}
	});

	function openRestore(item: ArchivedContentBatchDto) {
		target = item;
		toOriginal = item.originalParentAvailable;
		newParentId = null;
		form.formError = null;
		form.fieldErrors = {};
		restoreDialog?.showModal();
	}

	async function handleRestore() {
		const batch = target;
		if (!batch) return;
		await form.submit(async () => {
			await apiClient.restoreArchivedContent(
				batch.batchId,
				new RestoreContentBatchRequest({
					restoreToOriginalParent: toOriginal,
					newParentId: toOriginal ? undefined : (newParentId ?? undefined)
				})
			);
			restoreDialog?.close();
			await load();
		});
	}
</script>

<div class="flex items-center justify-between">
	<h1 class="text-2xl font-bold text-gray-900">Archief</h1>
	<Button variant="secondary" size="sm" href={resolve('/tools/pages')}>Terug naar pagina's</Button>
</div>
<p class="mt-1 text-sm text-gray-500">
	Gearchiveerde items en alles wat eronder hing. Herstellen zet het hele item terug.
</p>

{#snippet labelCell(item: ArchivedContentBatchDto)}
	<span class="font-medium text-gray-900">{item.rootLabel}</span>
	<span class="ml-1 text-xs text-gray-400">{typeLabels[item.rootType]}</span>
{/snippet}

{#snippet countCell(item: ArchivedContentBatchDto)}
	<span class="text-gray-600">{item.nodeCount}</span>
{/snippet}

{#snippet archivedCell(item: ArchivedContentBatchDto)}
	<span class="text-gray-600">{dateFormat.format(item.archivedAt)}</span>
	{#if item.archivedByName}
		<span class="block text-xs text-gray-400">door {item.archivedByName}</span>
	{/if}
{/snippet}

{#snippet parentCell(item: ArchivedContentBatchDto)}
	{#if item.originalParentId}
		<span class={item.originalParentAvailable ? 'text-gray-600' : 'text-gray-400 line-through'}>
			{item.originalParentLabel ?? 'Onbekend'}
		</span>
	{:else}
		<span class="text-gray-600">Hoofdmenu</span>
	{/if}
{/snippet}

{#snippet actionCell(item: ArchivedContentBatchDto)}
	<Button variant="secondary" size="sm" onclick={() => openRestore(item)}>Herstellen</Button>
{/snippet}

<div class="mt-4">
	<DataTable
		columns={[
			{ header: 'Item', cell: labelCell },
			{ header: 'Aantal items', cell: countCell },
			{ header: 'Gearchiveerd', cell: archivedCell },
			{ header: 'Oorspronkelijke plek', cell: parentCell },
			{ header: '', cell: actionCell }
		]}
		{items}
		{loading}
		error={error ? 'Het archief kon niet worden geladen.' : undefined}
		emptyMessage="Het archief is leeg."
	/>
</div>

<Modal bind:dialog={restoreDialog} maxWidth="max-w-lg">
	<div class="p-6">
		<h2 class="text-lg font-semibold text-gray-900">Herstellen: {target?.rootLabel}</h2>
		<form
			onsubmit={(e) => {
				e.preventDefault();
				handleRestore();
			}}
			class="mt-4 flex flex-col gap-4"
		>
			<label
				class="flex items-start gap-2 text-sm {target?.originalParentAvailable
					? 'text-gray-700'
					: 'text-gray-400'}"
			>
				<input
					type="radio"
					name="restore-mode"
					value={true}
					bind:group={toOriginal}
					disabled={!target?.originalParentAvailable}
					class="mt-0.5 text-primary focus:ring-primary"
				/>
				<span>
					Terugzetten op de oorspronkelijke plek
					{#if target?.originalParentId}
						({target.originalParentLabel ?? 'onbekend'})
					{:else}
						(hoofdmenu)
					{/if}
					{#if target && !target.originalParentAvailable}
						<span class="block text-xs">
							Niet mogelijk: het oorspronkelijke bovenliggende item bestaat niet meer of is
							gearchiveerd.
						</span>
					{/if}
				</span>
			</label>
			<label class="flex items-center gap-2 text-sm text-gray-700">
				<input
					type="radio"
					name="restore-mode"
					value={false}
					bind:group={toOriginal}
					class="text-primary focus:ring-primary"
				/>
				Op een andere plek terugzetten
			</label>
			{#if !toOriginal}
				<ParentPicker {tree} bind:value={newParentId} name="restore-parent" />
			{/if}

			{#if form.formError}
				<p class="text-sm text-red-600">{form.formError}</p>
			{/if}
			{#each Object.values(form.fieldErrors).flat() as message (message)}
				<p class="text-sm text-red-600">{message}</p>
			{/each}

			<div class="flex justify-end gap-3">
				<Button variant="secondary" size="sm" type="button" onclick={() => restoreDialog?.close()}>
					Annuleren
				</Button>
				<Button variant="primary" size="sm" type="submit" loading={form.submitting}>
					Herstellen
				</Button>
			</div>
		</form>
	</div>
</Modal>
