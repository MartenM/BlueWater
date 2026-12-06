<script lang="ts">
	import { onDestroy } from 'svelte';
	import { apiClient } from '#lib/api/client.ts';
	import { session } from '#lib/auth/session.svelte.ts';
	import { BluePermission } from '#lib/api/apiClient.ts';
	import type { NewsIconDto } from '#lib/api/apiClient.ts';
	import { AlertLevel } from '#lib/alert.ts';
	import { FormState } from '#lib/forms/formState.svelte.ts';
	import BlueAlert from './BlueAlert.svelte';
	import { resource } from '#lib/resource/resource.svelte.ts';
	import AsyncContent from '#lib/resource/AsyncContent.svelte';

	let { iconId = $bindable() }: { iconId: string | undefined } = $props();

	let iconUrls = $state<Record<string, string>>({});
	const icons = resource(async () => {
		const list = await apiClient.newsIconsAll();
		await Promise.all(list.map(loadThumbnail));
		return list;
	});

	let uploadName = $state('');
	let uploadFile = $state<File | null>(null);
	const uploadForm = new FormState();

	const canUpload = $derived(session.hasPermission(BluePermission.NewsIconCreate));

	onDestroy(() => {
		for (const url of Object.values(iconUrls)) URL.revokeObjectURL(url);
	});

	async function loadThumbnail(icon: NewsIconDto) {
		try {
			const content = await apiClient.content(icon.id);
			iconUrls[icon.id] = URL.createObjectURL(content.data);
		} catch {
			// Thumbnail failed to load; the icon stays selectable without a preview.
		}
	}

	function handleFileChange(event: Event) {
		uploadFile = (event.currentTarget as HTMLInputElement).files?.[0] ?? null;
	}

	function handleUpload(event: SubmitEvent) {
		event.preventDefault();
		if (!uploadFile) return;
		uploadForm.submit(async () => {
			const icon = await apiClient.newsIconsPOST(uploadName, {
				data: uploadFile!,
				fileName: uploadFile!.name
			});
			icons.data = [...(icons.data ?? []), icon];
			await loadThumbnail(icon);
			iconId = icon.id;
			uploadName = '';
			uploadFile = null;
		});
	}
</script>

<div class="flex flex-col gap-3">
	<span class="text-sm font-medium text-gray-700">Icoon</span>

	<AsyncContent resource={icons} errorMessage="Icoonlijst kon niet worden geladen.">
		{#snippet children(icons)}
			<div class="flex flex-wrap gap-3">
				<button
					type="button"
					onclick={() => (iconId = undefined)}
					class="flex h-16 w-16 items-center justify-center rounded-md border-2 text-xs text-gray-500 {iconId ===
					undefined
						? 'border-primary'
						: 'border-gray-200'}"
				>
					Geen
				</button>
				{#each icons as icon (icon.id)}
					<button
						type="button"
						onclick={() => (iconId = icon.id)}
						title={icon.name}
						class="h-16 w-16 overflow-hidden rounded-md border-2 {iconId === icon.id
							? 'border-primary'
							: 'border-gray-200'}"
					>
						{#if iconUrls[icon.id]}
							<img src={iconUrls[icon.id]} alt={icon.name} class="h-full w-full object-cover" />
						{/if}
					</button>
				{/each}
			</div>
		{/snippet}
	</AsyncContent>

	{#if canUpload}
		<form
			class="flex flex-wrap items-end gap-2 border-t border-gray-200 pt-3"
			onsubmit={handleUpload}
		>
			<label class="flex flex-col gap-1">
				<span class="text-xs font-medium text-gray-700">Naam</span>
				<input
					type="text"
					required
					bind:value={uploadName}
					class="rounded-md border-gray-300 text-sm focus:border-primary focus:ring-primary"
				/>
			</label>
			<label class="flex flex-col gap-1">
				<span class="text-xs font-medium text-gray-700">Nieuw icoon (PNG, 100x100)</span>
				<input
					type="file"
					accept="image/png"
					required
					onchange={handleFileChange}
					class="text-sm"
				/>
			</label>
			<button
				type="submit"
				disabled={uploadForm.submitting || !uploadFile}
				class="rounded-md bg-primary px-3 py-1.5 text-sm font-medium text-primary-content hover:bg-primary-hover disabled:opacity-60"
			>
				Uploaden
			</button>
		</form>
		{#if uploadForm.formError}
			<BlueAlert level={AlertLevel.Danger}>{uploadForm.formError}</BlueAlert>
		{/if}
	{/if}
</div>
