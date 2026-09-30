<script lang="ts">
	import { goto, invalidateAll } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { ChevronLeft, ChevronRight, Eye } from '@lucide/svelte';
	import { apiClient } from '$lib/api/client';
	import { HasPermission, BlueAlert, ConfirmDialog, breadcrumbs } from '$lib';
	import { AlertLevel } from '$lib/alert';
	import { BluePermission } from '$lib/api/apiClient';
	import PhotoImage from '$lib/components/gallery/PhotoImage.svelte';
	import GalleryNotFound from '$lib/components/gallery/GalleryNotFound.svelte';
	import PhotoTagPanel from '$lib/components/gallery/PhotoTagPanel.svelte';
	import { galleryDateTimeFormatter } from '$lib/gallery';
	import type { PageProps } from './$types';

	let { data }: PageProps = $props();

	const photo = $derived(data.photo);

	let deleteError = $state<string | null>(null);
	let deleting = $state(false);
	let deleteDialog = $state<HTMLDialogElement>();

	$effect(() => {
		if (!photo) return;
		breadcrumbs.set([
			{ label: "Foto's", href: '/gallery' },
			{ label: photo.albumTitle, href: `/gallery/${photo.albumId}` },
			{ label: 'Foto' }
		]);
		return () => breadcrumbs.clear();
	});

	function handleKeydown(event: KeyboardEvent) {
		if (!photo || event.defaultPrevented || event.altKey || event.ctrlKey || event.metaKey) return;
		const target = event.target as HTMLElement | null;
		if (target?.closest('input, textarea, select, [contenteditable="true"], dialog[open]')) return;

		if (event.key === 'ArrowLeft' && photo.prevId) {
			goto(resolve('/gallery/photo/[id]', { id: photo.prevId }));
		} else if (event.key === 'ArrowRight' && photo.nextId) {
			goto(resolve('/gallery/photo/[id]', { id: photo.nextId }));
		}
	}

	async function handleDelete() {
		if (!photo) return;
		deleting = true;
		deleteError = null;
		try {
			await apiClient.photosDELETE(photo.id);
			goto(resolve('/gallery/[id]', { id: photo.albumId }));
		} catch {
			deleteError = 'Verwijderen is mislukt. Probeer het later opnieuw.';
			deleting = false;
		}
	}
</script>

<svelte:window onkeydown={handleKeydown} />

<div class="mx-auto max-w-5xl px-4 py-12 sm:px-6 lg:px-8">
	{#if data.notFound}
		<GalleryNotFound message="Foto niet gevonden of je moet inloggen." />
	{:else if data.error || !photo}
		<p class="text-sm text-gray-600">Foto kon niet worden geladen.</p>
	{:else}
		<div class="flex items-center justify-between gap-4">
			<a
				href={resolve('/gallery/[id]', { id: photo.albumId })}
				class="truncate text-sm font-medium text-primary-hover hover:underline"
			>
				{photo.albumTitle}
			</a>
			<nav aria-label="Foto navigatie" class="flex gap-2">
				{#if photo.prevId}
					<a
						href={resolve('/gallery/photo/[id]', { id: photo.prevId })}
						class="inline-flex items-center gap-1 rounded-md border border-gray-300 px-3 py-1.5 text-sm text-gray-700 hover:bg-gray-50"
					>
						<ChevronLeft class="size-4" aria-hidden="true" /> Vorige
					</a>
				{/if}
				{#if photo.nextId}
					<a
						href={resolve('/gallery/photo/[id]', { id: photo.nextId })}
						class="inline-flex items-center gap-1 rounded-md border border-gray-300 px-3 py-1.5 text-sm text-gray-700 hover:bg-gray-50"
					>
						Volgende <ChevronRight class="size-4" aria-hidden="true" />
					</a>
				{/if}
			</nav>
		</div>

		<div class="mt-4 flex justify-center rounded-md bg-gray-100">
			{#key photo.id}
				<PhotoImage
					id={photo.id}
					variant="display"
					version={photo.displayVersion}
					alt="Foto uit {photo.albumTitle}"
					class="max-h-[75vh] w-auto max-w-full object-contain"
				/>
			{/key}
		</div>

		{#if photo.approvedTitle}
			<h1 class="mt-3 text-lg font-semibold text-gray-900">{photo.approvedTitle}</h1>
		{/if}

		<div class="mt-2 flex items-center gap-3 text-xs text-gray-500">
			{#if photo.takenAt}
				<time datetime={photo.takenAt.toISOString()}>
					{galleryDateTimeFormatter.format(photo.takenAt)}
				</time>
			{/if}
			<span class="flex items-center gap-1">
				<Eye class="size-3" aria-hidden="true" />
				{photo.viewCount} keer bekeken
			</span>
		</div>

		<!-- Keyed so feedback and form state reset when navigating to another photo. -->
		{#key photo.id}
			<PhotoTagPanel
				photoId={photo.id}
				tags={photo.tags}
				myTagStatus={photo.myTagStatus}
				onChanged={invalidateAll}
			/>
		{/key}

		<HasPermission permission={BluePermission.GalleryModerate}>
			<div class="mt-8 border-t border-gray-200 pt-6">
				<button
					type="button"
					onclick={() => deleteDialog?.showModal()}
					disabled={deleting}
					class="text-sm font-medium text-red-600 hover:underline disabled:opacity-60"
				>
					Foto verwijderen
				</button>
			</div>
			{#if deleteError}
				<div class="mt-4">
					<BlueAlert level={AlertLevel.Danger}>{deleteError}</BlueAlert>
				</div>
			{/if}
			<ConfirmDialog
				bind:dialog={deleteDialog}
				message="Weet je zeker dat je deze foto wilt verwijderen?"
				onConfirm={handleDelete}
			/>
		</HasPermission>
	{/if}
</div>
