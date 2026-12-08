<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { AsyncContent, BlueAlert, Button, ConfirmDialog, breadcrumbs, resource } from '#lib';
	import { AlertLevel } from '#lib/alert.ts';
	import type { UpsertFeaturedPinRequest } from '#lib/api/apiClient.ts';
	import { apiClient } from '#lib/api/client.ts';
	import FeaturedPinForm from '#lib/components/FeaturedPinForm.svelte';
	import { featuredImageUrl, featuredStatusLabels } from '#lib/featured.ts';
	import { FormState } from '#lib/forms/formState.svelte.ts';
	import type { PageProps } from './$types';

	let { params }: PageProps = $props();

	const id = $derived(params.id);
	const pin = resource(() => apiClient.getFeaturedPin(id));

	// Writable derived: follows the loaded pin, overwritten locally after an upload/clear.
	let thumbnailUrl = $derived<string | undefined>(pin.data?.thumbnailUrl);

	let uploadFile = $state<File | null>(null);
	let fileInput = $state<HTMLInputElement>();
	let deleteDialog = $state<HTMLDialogElement>();
	const uploadForm = new FormState();
	const clearForm = new FormState();
	const deleteForm = new FormState();

	$effect(() => {
		breadcrumbs.set([{ label: 'Uitgelicht', href: '/tools/featured' }, { label: 'Bewerken' }]);
		return () => breadcrumbs.clear();
	});

	async function handleUpdate(request: UpsertFeaturedPinRequest) {
		await apiClient.updateFeaturedPin(id, request);
		goto(resolve('/tools/featured'));
	}

	function handleFileChange(event: Event) {
		uploadFile = (event.currentTarget as HTMLInputElement).files?.[0] ?? null;
	}

	function handleUpload(event: SubmitEvent) {
		event.preventDefault();
		if (!uploadFile) return;
		uploadForm.submit(async () => {
			const result = await apiClient.setFeaturedPinThumbnail(id, {
				data: uploadFile!,
				fileName: uploadFile!.name
			});
			thumbnailUrl = result.thumbnailUrl;
			uploadFile = null;
			if (fileInput) fileInput.value = '';
		});
	}

	function handleClear() {
		clearForm.submit(async () => {
			const result = await apiClient.clearFeaturedPinThumbnail(id);
			thumbnailUrl = result.thumbnailUrl;
		});
	}

	function handleDelete() {
		deleteForm.submit(async () => {
			await apiClient.deleteFeaturedPin(id);
			goto(resolve('/tools/featured'));
		});
	}
</script>

<AsyncContent resource={pin} errorMessage="Item kon niet worden geladen.">
	{#snippet children(current)}
		<div class="max-w-2xl">
			<div class="flex items-start justify-between gap-4">
				<div>
					<h1 class="text-2xl font-bold text-gray-900">
						{current.contentTitle ?? 'Uitgelicht item'}
					</h1>
					<p class="mt-1 text-sm text-gray-500">{featuredStatusLabels[current.status]}</p>
				</div>
				<Button
					variant="danger"
					size="sm"
					loading={deleteForm.submitting}
					onclick={() => deleteDialog?.showModal()}
				>
					Verwijderen
				</Button>
			</div>
			{#if deleteForm.formError}
				<div class="mt-2">
					<BlueAlert level={AlertLevel.Danger}>{deleteForm.formError}</BlueAlert>
				</div>
			{/if}
			{#if !current.contentTitle}
				<div class="mt-4">
					<BlueAlert level={AlertLevel.Warning}>
						De gekoppelde inhoud is verwijderd. Dit item wordt niet meer getoond; kies nieuwe inhoud
						of verwijder het item.
					</BlueAlert>
				</div>
			{/if}

			<div class="mt-6">
				<FeaturedPinForm pin={current} submitLabel="Opslaan" onSubmit={handleUpdate} />
			</div>

			<section class="mt-10 border-t border-gray-200 pt-6">
				<h2 class="text-lg font-semibold text-gray-900">Eigen afbeelding</h2>
				<p class="mt-1 text-sm text-gray-600">
					Optioneel. Vervangt de standaardafbeelding (bijvoorbeeld de albumomslag) in het blok
					"Uitgelicht". JPEG, PNG of WebP, maximaal 10 MB.
				</p>

				{#if thumbnailUrl}
					<img
						src={featuredImageUrl(thumbnailUrl)}
						alt="Eigen afbeelding"
						class="mt-4 h-40 rounded-md border border-gray-200 object-cover"
					/>
					<div class="mt-2">
						<Button variant="danger" size="sm" loading={clearForm.submitting} onclick={handleClear}>
							Afbeelding verwijderen
						</Button>
					</div>
					{#if clearForm.formError}
						<div class="mt-2">
							<BlueAlert level={AlertLevel.Danger}>{clearForm.formError}</BlueAlert>
						</div>
					{/if}
				{/if}

				<form class="mt-4 flex flex-wrap items-end gap-2" onsubmit={handleUpload}>
					<label class="flex flex-col gap-1">
						<span class="text-sm font-medium text-gray-700">Nieuwe afbeelding</span>
						<input
							bind:this={fileInput}
							type="file"
							accept="image/jpeg,image/png,image/webp"
							required
							onchange={handleFileChange}
							class="text-sm"
						/>
					</label>
					<Button type="submit" loading={uploadForm.submitting} disabled={!uploadFile}>
						Uploaden
					</Button>
				</form>
				{#if uploadForm.formError}
					<div class="mt-2">
						<BlueAlert level={AlertLevel.Danger}>{uploadForm.formError}</BlueAlert>
					</div>
				{/if}
			</section>
		</div>
	{/snippet}
</AsyncContent>

<ConfirmDialog
	bind:dialog={deleteDialog}
	message="Weet je zeker dat je dit uitgelichte item wilt verwijderen?"
	onConfirm={handleDelete}
/>
