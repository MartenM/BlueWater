<script lang="ts">
	import ArrowDown from '@lucide/svelte/icons/arrow-down';
	import ArrowUp from '@lucide/svelte/icons/arrow-up';
	import Plus from '@lucide/svelte/icons/plus';
	import Trash2 from '@lucide/svelte/icons/trash-2';
	import { PageAssetKind } from '#lib/api/apiClient.ts';
	import Button from '#lib/components/common/Button.svelte';
	import Modal from '#lib/components/common/Modal.svelte';
	import FormField from '#lib/components/FormField.svelte';
	import { pageAssetUrl } from '#lib/content/assets.ts';
	import type { Discount } from '#lib/content/document.ts';
	import { FormState } from '#lib/forms/formState.svelte.ts';
	import AssetPickerModal from './AssetPickerModal.svelte';

	let { pageId }: { pageId: string } = $props();

	// Limits match the backend's PageContentValidator.
	const MAX_ITEMS = 100;

	type Row = Discount & { key: number };

	let dialog = $state<HTMLDialogElement>();
	let picker = $state<AssetPickerModal>();
	let rows = $state<Row[]>([]);
	let pickingFor: number | null = null;
	let apply: (items: Discount[]) => void = () => {};
	let nextKey = 0;
	const form = new FormState();

	export function open(items: Discount[], onApply: (items: Discount[]) => void) {
		rows = items.map((item) => ({ ...item, key: nextKey++ }));
		if (!rows.length) add();
		apply = onApply;
		form.fieldErrors = {};
		dialog?.showModal();
	}

	function add() {
		rows.push({ key: nextKey++, title: '', description: '', assetId: '' });
	}

	function move(index: number, direction: -1 | 1) {
		const [row] = rows.splice(index, 1);
		rows.splice(index + direction, 0, row);
	}

	// Checked here because the page's autosave rejects the whole document over one invalid discount.
	function submit(event: SubmitEvent) {
		event.preventDefault();
		const errors: Record<string, string[]> = {};
		for (const row of rows) {
			if (!row.title.trim()) errors[`${row.key}.title`] = ['Vul een titel in.'];
			if (!row.description.trim()) errors[`${row.key}.description`] = ['Vul een beschrijving in.'];
			if (!row.assetId) errors[`${row.key}.assetId`] = ['Kies een banner.'];
		}
		form.fieldErrors = errors;
		if (Object.keys(errors).length) return;

		dialog?.close();
		apply(
			rows.map((row) => ({
				title: row.title.trim(),
				description: row.description.trim(),
				assetId: row.assetId
			}))
		);
	}
</script>

<Modal bind:dialog maxWidth="max-w-2xl">
	<form class="flex max-h-[85vh] flex-col gap-4 p-6" onsubmit={submit}>
		<div>
			<h2 class="text-lg font-semibold text-gray-900">Kortingen</h2>
			<p class="mt-1 text-sm text-gray-500">
				Iedereen die deze pagina kan bekijken, ziet de kortingen. Zet de pagina op 'Leden' als ze
				alleen voor leden bedoeld zijn.
			</p>
		</div>

		<div class="flex min-h-0 flex-col gap-4 overflow-y-auto p-1">
			{#each rows as row, index (row.key)}
				{@const bannerErrors = form.errorsFor(`${row.key}.assetId`)}
				<div
					role="group"
					aria-label="Korting {index + 1}"
					class="flex flex-col gap-3 rounded-md border border-gray-200 p-4"
				>
					<div class="flex items-center justify-between">
						<span class="text-sm font-medium text-gray-900">Korting {index + 1}</span>
						<div class="flex gap-1">
							<button
								type="button"
								aria-label="Omhoog"
								class="rounded p-1.5 text-gray-600 hover:bg-gray-100 disabled:opacity-40"
								disabled={index === 0}
								onclick={() => move(index, -1)}
							>
								<ArrowUp class="size-4" />
							</button>
							<button
								type="button"
								aria-label="Omlaag"
								class="rounded p-1.5 text-gray-600 hover:bg-gray-100 disabled:opacity-40"
								disabled={index === rows.length - 1}
								onclick={() => move(index, 1)}
							>
								<ArrowDown class="size-4" />
							</button>
							<button
								type="button"
								aria-label="Korting verwijderen"
								class="rounded p-1.5 text-gray-600 hover:bg-gray-100 hover:text-red-600"
								onclick={() => rows.splice(index, 1)}
							>
								<Trash2 class="size-4" />
							</button>
						</div>
					</div>

					<FormField label="Titel" errors={form.errorsFor(`${row.key}.title`)}>
						{#snippet children(invalid)}
							<input
								type="text"
								bind:value={row.title}
								maxlength="200"
								class="rounded-md {invalid ? 'border-red-500' : 'border-gray-300'}"
							/>
						{/snippet}
					</FormField>

					<FormField label="Beschrijving" errors={form.errorsFor(`${row.key}.description`)}>
						{#snippet children(invalid)}
							<textarea
								bind:value={row.description}
								maxlength="2000"
								rows="3"
								class="rounded-md {invalid ? 'border-red-500' : 'border-gray-300'}"></textarea>
						{/snippet}
					</FormField>

					<div class="flex flex-col gap-1">
						<span class="text-sm font-medium text-gray-700">Banner</span>
						{#if row.assetId}
							<img
								src={pageAssetUrl(row.assetId, 'original')}
								alt="Gekozen banner"
								class="aspect-[3/1] w-full rounded-md bg-gray-50 object-cover"
							/>
						{/if}
						<div class="flex items-center gap-3">
							<Button
								variant="secondary"
								size="sm"
								onclick={() => {
									pickingFor = row.key;
									picker?.open();
								}}
							>
								{row.assetId ? 'Andere banner kiezen' : 'Banner kiezen'}
							</Button>
							<span class="text-xs text-gray-500">Bij voorkeur 1200×400 pixels (3:1).</span>
						</div>
						{#each bannerErrors as message (message)}
							<span class="text-sm text-red-600">{message}</span>
						{/each}
					</div>
				</div>
			{:else}
				<p class="text-sm text-gray-500">Deze lijst is leeg.</p>
			{/each}
			<div>
				<Button variant="secondary" size="sm" disabled={rows.length >= MAX_ITEMS} onclick={add}>
					<Plus class="size-4" /> Korting toevoegen
				</Button>
			</div>
		</div>

		<div class="flex justify-end gap-3">
			<Button variant="secondary" size="sm" onclick={() => dialog?.close()}>Annuleren</Button>
			<Button type="submit" size="sm">Toepassen</Button>
		</div>
	</form>
</Modal>

<AssetPickerModal
	bind:this={picker}
	{pageId}
	kind={PageAssetKind.Image}
	onPick={(asset) => {
		const row = rows.find((r) => r.key === pickingFor);
		if (row) row.assetId = asset.id;
	}}
/>
