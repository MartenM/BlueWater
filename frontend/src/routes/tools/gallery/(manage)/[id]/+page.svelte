<script lang="ts">
	import { onDestroy } from 'svelte';
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { page } from '$app/state';
	import { Trash2 } from '@lucide/svelte';
	import {
		AlbumForm,
		BlueAlert,
		Button,
		ConfirmDialog,
		HasPermission,
		PhotoImage,
		PhotoUploader,
		breadcrumbs,
		AsyncContent,
		resource
	} from '#lib';
	import { AlertLevel } from '#lib/alert.ts';
	import { BluePermission, PhotoStatus } from '#lib/api/apiClient.ts';
	import type { AlbumPhotoDto, UpsertAlbumRequest } from '#lib/api/apiClient.ts';
	import { apiClient } from '#lib/api/client.ts';

	const POLL_INTERVAL_MS = 3000;

	const id = $derived(page.params.id!);

	const albumResource = resource(() => apiClient.albumsGET2(id));
	let saved = $state(false);
	let actionError = $state<string | null>(null);
	let busy = $state(false);

	let deleteAlbumDialog = $state<HTMLDialogElement>();
	let deletePhotoDialog = $state<HTMLDialogElement>();
	let photoToDelete = $state<AlbumPhotoDto | null>(null);

	let pollTimer: ReturnType<typeof setTimeout> | undefined;

	const hasProcessing = $derived(
		albumResource.data?.photos.some((p) => p.status === PhotoStatus.Processing) ?? false
	);

	const load = () => albumResource.reload();

	// Poll while any photo is still being processed by the background job. Each reload replaces
	// `album`, which re-runs this effect and schedules the next poll.
	$effect(() => {
		void albumResource.data;
		if (!hasProcessing) return;
		pollTimer = setTimeout(load, POLL_INTERVAL_MS);
		return () => clearTimeout(pollTimer);
	});

	onDestroy(() => clearTimeout(pollTimer));

	$effect(() => {
		breadcrumbs.set([
			{ label: 'Fotoalbums', href: '/tools/gallery' },
			{ label: albumResource.data?.title ?? 'Album' }
		]);
		return () => breadcrumbs.clear();
	});

	async function handleSave(request: UpsertAlbumRequest) {
		saved = false;
		albumResource.data = await apiClient.albumsPUT(id, request);
		saved = true;
	}

	async function runAction(action: () => Promise<void>) {
		actionError = null;
		busy = true;
		try {
			await action();
			await load();
		} catch {
			actionError = 'Actie mislukt. Probeer het later opnieuw.';
		} finally {
			busy = false;
		}
	}

	// AlbumDto is a class instance, which $state doesn't deeply proxy — reload instead of mutating.
	function handleUploaded() {
		load();
	}

	async function handleDeleteAlbum() {
		actionError = null;
		try {
			await apiClient.albumsDELETE(id);
			goto(resolve('/tools/gallery/(manage)'));
		} catch {
			actionError = 'Album kon niet worden verwijderd.';
		}
	}

	function confirmDeletePhoto(photo: AlbumPhotoDto) {
		photoToDelete = photo;
		deletePhotoDialog?.showModal();
	}

	async function handleDeletePhoto() {
		if (!photoToDelete) return;
		await runAction(() => apiClient.photosDELETE(photoToDelete!.id));
		photoToDelete = null;
	}
</script>

<AsyncContent resource={albumResource} errorMessage="Album kon niet worden geladen.">
	{#snippet children(album)}
		<div class="flex flex-wrap items-center justify-between gap-4">
			<div class="flex items-center gap-2">
				<h1 class="text-2xl font-bold text-gray-900">{album.title}</h1>
				{#if !album.isPublished}
					<span
						class="inline-flex items-center rounded-full bg-gray-100 px-2 py-0.5 text-xs font-medium text-gray-700"
					>
						Concept
					</span>
				{/if}
			</div>
			<div class="flex flex-wrap gap-2">
				{#if album.isPublished}
					<Button
						variant="secondary"
						loading={busy}
						onclick={() => runAction(() => apiClient.unpublish(id))}
					>
						Depubliceren
					</Button>
				{:else}
					<Button loading={busy} onclick={() => runAction(() => apiClient.publish(id))}>
						Publiceren
					</Button>
				{/if}
				<Button
					variant="secondary"
					loading={busy}
					onclick={() => runAction(() => apiClient.reprocess(id))}
				>
					Opnieuw verwerken
				</Button>
				<Button variant="danger" onclick={() => deleteAlbumDialog?.showModal()}>
					Album verwijderen
				</Button>
			</div>
		</div>

		{#if album.isPublished}
			<p class="mt-1 text-sm text-gray-500">
				<a href={resolve('/gallery/[id]', { id })} class="hover:underline">Bekijk in de galerij</a>
			</p>
		{/if}

		{#if actionError}
			<div class="mt-4">
				<BlueAlert level={AlertLevel.Danger}>{actionError}</BlueAlert>
			</div>
		{/if}

		<div class="mt-6 grid gap-8 lg:grid-cols-[minmax(0,1fr)_minmax(0,2fr)]">
			<section>
				<h2 class="text-lg font-semibold text-gray-900">Gegevens</h2>
				<div class="mt-4">
					{#key album.id}
						<AlbumForm {album} submitLabel="Opslaan" onSubmit={handleSave} />
					{/key}
					{#if saved}
						<div class="mt-4">
							<BlueAlert level={AlertLevel.Success}>Album opgeslagen.</BlueAlert>
						</div>
					{/if}
				</div>
			</section>

			<section>
				<h2 class="text-lg font-semibold text-gray-900">Foto's ({album.photos.length})</h2>
				<div class="mt-4">
					<PhotoUploader albumId={id} onUploaded={handleUploaded} />
				</div>

				{#if album.photos.length > 0}
					<ul class="mt-6 grid grid-cols-3 gap-2 sm:grid-cols-4">
						{#each album.photos as photo (photo.id)}
							<li class="relative">
								<PhotoImage
									id={photo.id}
									version={photo.status === PhotoStatus.Ready ? photo.thumbnailVersion : undefined}
									processing={photo.status === PhotoStatus.Processing}
									class="aspect-square w-full rounded-md object-cover"
								/>
								{#if photo.status === PhotoStatus.Failed}
									<p class="mt-1 text-xs text-red-600">
										Verwerken mislukt{photo.failureReason ? `: ${photo.failureReason}` : ''}
									</p>
								{/if}
								<HasPermission permission={BluePermission.GalleryModerate}>
									<button
										type="button"
										class="absolute top-1 right-1 rounded-md bg-white/90 p-1 text-red-600 hover:bg-white"
										aria-label="Foto verwijderen"
										onclick={() => confirmDeletePhoto(photo)}
									>
										<Trash2 class="size-4" />
									</button>
								</HasPermission>
							</li>
						{/each}
					</ul>
				{/if}
			</section>
		</div>
	{/snippet}
</AsyncContent>

<ConfirmDialog
	bind:dialog={deleteAlbumDialog}
	message="Weet je zeker dat je dit album wilt verwijderen?"
	onConfirm={handleDeleteAlbum}
/>
<ConfirmDialog
	bind:dialog={deletePhotoDialog}
	message="Weet je zeker dat je deze foto wilt verwijderen?"
	onConfirm={handleDeletePhoto}
/>
