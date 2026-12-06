<script lang="ts">
	import { PUBLIC_API_BASE_URL } from '$app/env/public';
	import { BlueAlert, Button, ConfirmDialog, breadcrumbs, AsyncContent, resource } from '#lib';
	import { AlertLevel } from '#lib/alert.ts';
	import { apiClient } from '#lib/api/client.ts';
	import { FormState } from '#lib/forms/formState.svelte.ts';

	// Plain object (not the DTO class instance) so `watermarkVersion` stays deeply reactive.
	const settings = resource(async () => ({
		watermarkVersion: (await apiClient.settings()).watermarkVersion as string | undefined
	}));
	let uploadFile = $state<File | null>(null);
	let removeDialog = $state<HTMLDialogElement>();
	let fileInput = $state<HTMLInputElement>();
	const uploadForm = new FormState();
	const removeForm = new FormState();

	$effect(() => {
		breadcrumbs.set([{ label: 'Fotoalbums', href: '/tools/gallery' }, { label: 'Instellingen' }]);
		return () => breadcrumbs.clear();
	});

	function handleFileChange(event: Event) {
		uploadFile = (event.currentTarget as HTMLInputElement).files?.[0] ?? null;
	}

	function handleUpload(event: SubmitEvent) {
		event.preventDefault();
		if (!uploadFile) return;
		uploadForm.submit(async () => {
			const result = await apiClient.watermarkPUT({
				data: uploadFile!,
				fileName: uploadFile!.name
			});
			if (settings.data) settings.data.watermarkVersion = result.watermarkVersion;
			uploadFile = null;
			if (fileInput) fileInput.value = '';
		});
	}

	function handleRemove() {
		removeForm.submit(async () => {
			await apiClient.watermarkDELETE();
			if (settings.data) settings.data.watermarkVersion = undefined;
		});
	}
</script>

<div class="max-w-2xl">
	<h1 class="text-2xl font-bold text-gray-900">Instellingen fotoalbums</h1>

	<section class="mt-6">
		<h2 class="text-lg font-semibold text-gray-900">Watermerk</h2>
		<p class="mt-1 text-sm text-gray-600">
			Het watermerk (PNG) wordt rechtsonder op elke foto geplaatst. Bestaande foto's krijgen een
			nieuw watermerk pas na "Opnieuw verwerken" op het album.
		</p>

		<AsyncContent resource={settings} errorMessage="Instellingen konden niet worden geladen.">
			{#snippet children({ watermarkVersion })}
				<div class="mt-4">
					{#if watermarkVersion}
						<div
							class="inline-block rounded-md border border-gray-200 bg-[repeating-conic-gradient(#e5e7eb_0_25%,#fff_0_50%)] bg-[length:16px_16px] p-4"
						>
							<img
								src="{PUBLIC_API_BASE_URL}/api/gallery/settings/watermark?v={watermarkVersion}"
								alt="Watermerk"
								class="max-h-32"
							/>
						</div>
						<div class="mt-2">
							<Button
								variant="danger"
								size="sm"
								loading={removeForm.submitting}
								onclick={() => removeDialog?.showModal()}
							>
								Verwijderen
							</Button>
						</div>
						{#if removeForm.formError}
							<div class="mt-2">
								<BlueAlert level={AlertLevel.Danger}>{removeForm.formError}</BlueAlert>
							</div>
						{/if}
					{:else}
						<p class="text-sm text-gray-500">Er is nog geen watermerk ingesteld.</p>
					{/if}
				</div>

				<form class="mt-6 flex flex-wrap items-end gap-2" onsubmit={handleUpload}>
					<label class="flex flex-col gap-1">
						<span class="text-sm font-medium text-gray-700">Nieuw watermerk (PNG)</span>
						<input
							bind:this={fileInput}
							type="file"
							accept="image/png"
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
			{/snippet}
		</AsyncContent>
	</section>
</div>

<ConfirmDialog
	bind:dialog={removeDialog}
	message="Weet je zeker dat je het watermerk wilt verwijderen?"
	onConfirm={handleRemove}
/>
