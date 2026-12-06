<script lang="ts">
	/* eslint-disable svelte/no-navigation-without-resolve -- page paths are data-driven strings */
	import { onMount } from 'svelte';
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { page } from '$app/state';
	import { Button, ConfirmDialog, Spinner, breadcrumbs } from '#lib';
	import ContentRenderer from '#lib/components/content/ContentRenderer.svelte';
	import type {
		PageDraftDto,
		PageRevisionDto,
		PageRevisionSummaryDto
	} from '#lib/api/apiClient.ts';
	import { apiClient } from '#lib/api/client.ts';
	import { extractApiError } from '#lib/forms/apiError.ts';

	const pageId = $derived(page.params.id ?? '');

	let draft = $state<PageDraftDto | null>(null);
	let revisions = $state<PageRevisionSummaryDto[]>([]);
	let loading = $state(true);
	let loadError = $state(false);

	let selected = $state<PageRevisionDto | null>(null);
	let previewLoading = $state(false);
	let previewError = $state(false);

	let restoreDialog = $state<HTMLDialogElement>();
	let restoreError = $state<string | null>(null);
	let restoring = $state(false);

	const dateFormat = new Intl.DateTimeFormat('nl-NL', { dateStyle: 'medium', timeStyle: 'short' });

	$effect(() => {
		breadcrumbs.set([
			{ label: "Pagina's", href: resolve('/tools/pages') },
			{ label: draft?.title ?? 'Pagina' },
			{ label: 'Revisies' }
		]);
		return () => breadcrumbs.clear();
	});

	onMount(async () => {
		try {
			[draft, revisions] = await Promise.all([
				apiClient.getPageDraft(pageId),
				apiClient.listPageRevisions(pageId)
			]);
			const current = revisions.find((r) => r.isCurrent) ?? revisions[0];
			if (current) await select(current);
		} catch {
			loadError = true;
		} finally {
			loading = false;
		}
	});

	async function select(revision: PageRevisionSummaryDto) {
		previewLoading = true;
		previewError = false;
		try {
			selected = await apiClient.getPageRevision(pageId, revision.id);
		} catch {
			previewError = true;
		} finally {
			previewLoading = false;
		}
	}

	async function restore() {
		const revision = selected;
		if (!revision) return;
		restoreError = null;
		restoring = true;
		try {
			const result = await apiClient.restorePageRevision(pageId, revision.id);
			await goto(`${result.path}?edit=1`);
		} catch (e) {
			restoreError = extractApiError(e).formError ?? 'Herstellen is mislukt.';
		} finally {
			restoring = false;
		}
	}
</script>

<div class="flex flex-wrap items-center justify-between gap-3">
	<h1 class="text-2xl font-bold text-gray-900">
		Revisies{#if draft}: {draft.title}{/if}
	</h1>
	<div class="flex gap-2">
		{#if draft}
			<Button variant="secondary" size="sm" href={draft.path}>Bekijken</Button>
			<Button variant="secondary" size="sm" href="{draft.path}?edit=1">Bewerken</Button>
		{/if}
	</div>
</div>
{#if draft?.hasDraft}
	<p class="mt-2 rounded-md bg-yellow-50 px-3 py-2 text-sm text-yellow-800">
		Deze pagina heeft een niet-gepubliceerd concept. Een revisie herstellen overschrijft dat
		concept.
	</p>
{/if}

{#if loading}
	<div class="flex justify-center p-8"><Spinner /></div>
{:else if loadError}
	<p class="mt-4 text-sm text-red-600">De revisies konden niet worden geladen.</p>
{:else if revisions.length === 0}
	<p class="mt-4 text-sm text-gray-500">Deze pagina is nog nooit gepubliceerd.</p>
{:else}
	<div class="mt-4 grid gap-6 md:grid-cols-[18rem_1fr]">
		<ul class="divide-y divide-gray-100 self-start rounded-md border border-gray-200 bg-white">
			{#each revisions as revision (revision.id)}
				<li>
					<button
						type="button"
						class="flex w-full flex-col items-start gap-0.5 px-3 py-2 text-left text-sm hover:bg-gray-50 {selected?.id ===
						revision.id
							? 'bg-gray-50'
							: ''}"
						onclick={() => select(revision)}
					>
						<span class="flex items-center gap-2 font-medium text-gray-900">
							#{revision.number}
							{#if revision.isCurrent}
								<span class="rounded bg-green-50 px-1.5 py-0.5 text-xs font-normal text-green-700">
									Huidig
								</span>
							{/if}
						</span>
						<span class="truncate text-gray-700">{revision.title}</span>
						<span class="text-xs text-gray-400">
							{dateFormat.format(revision.publishedAt)}{#if revision.publishedByName}
								· {revision.publishedByName}{/if}
						</span>
					</button>
				</li>
			{/each}
		</ul>

		<section class="min-w-0 rounded-md border border-gray-200 bg-white p-6">
			{#if previewLoading}
				<div class="flex justify-center p-8"><Spinner /></div>
			{:else if previewError}
				<p class="text-sm text-red-600">Deze revisie kon niet worden geladen.</p>
			{:else if selected}
				<div
					class="mb-4 flex flex-wrap items-center justify-between gap-3 border-b border-gray-100 pb-4"
				>
					<div>
						<p class="text-xs text-gray-400">Revisie #{selected.number}</p>
						<h2 class="text-xl font-semibold text-gray-900">{selected.title}</h2>
					</div>
					<Button
						variant="primary"
						size="sm"
						loading={restoring}
						onclick={() => restoreDialog?.showModal()}
					>
						Als concept herstellen
					</Button>
				</div>
				{#if restoreError}
					<p class="mb-4 text-sm text-red-600">{restoreError}</p>
				{/if}
				{#key selected.id}
					<ContentRenderer
						content={selected.content}
						componentData={selected.componentData}
						{pageId}
						canEdit
					/>
				{/key}
			{/if}
		</section>
	</div>
{/if}

<ConfirmDialog
	bind:dialog={restoreDialog}
	message="Revisie #{selected?.number} als concept herstellen? Het huidige concept wordt overschreven; de gepubliceerde versie blijft ongewijzigd tot je publiceert."
	confirmLabel="Herstellen"
	onConfirm={restore}
/>
