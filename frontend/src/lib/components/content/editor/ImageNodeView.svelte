<script lang="ts">
	import ImageOff from '@lucide/svelte/icons/image-off';
	import { pageAssetUrl } from '#lib/content/assets.ts';
	import type { BlockNodeViewProps } from '#lib/content/editor/nodeView.svelte.ts';
	import BlockFrame from './BlockFrame.svelte';

	let view: BlockNodeViewProps = $props();

	const assetId = $derived(view.attrs.assetId as string | null);
	const align = $derived((view.attrs.align as string | null) ?? 'center');

	const aligns = [
		{ value: 'left', label: 'Links' },
		{ value: 'center', label: 'Midden' },
		{ value: 'right', label: 'Rechts' },
		{ value: 'full', label: 'Volledig' }
	];

	// Freshly uploaded images are still being resized: the display variant 404s until the background
	// job finishes, so retry for a while with a cache-busting query parameter.
	const MAX_RETRIES = 40;
	let attempt = $state(0);
	let failed = $state(false);
	let loaded = $state(false);
	const src = $derived(
		assetId ? `${pageAssetUrl(assetId, 'display')}${attempt ? `?r=${attempt}` : ''}` : ''
	);

	function handleError() {
		loaded = false;
		if (attempt >= MAX_RETRIES) {
			failed = true;
			return;
		}
		setTimeout(() => attempt++, 3000);
	}
</script>

<BlockFrame {view} label="Afbeelding">
	{#snippet actions()}
		<div class="mr-1 flex rounded border border-gray-200">
			{#each aligns as option (option.value)}
				<button
					type="button"
					class="px-1.5 py-0.5 text-xs {align === option.value
						? 'bg-primary text-primary-content'
						: 'text-gray-600 hover:bg-gray-100'}"
					onclick={() => view.updateAttributes({ align: option.value })}
				>
					{option.label}
				</button>
			{/each}
		</div>
	{/snippet}

	{#if assetId && !failed}
		<div class="relative flex min-h-24 items-center justify-center rounded bg-gray-50">
			<img
				{src}
				alt={(view.attrs.caption as string | null) ?? ''}
				class="max-h-80 rounded {loaded ? '' : 'invisible absolute'}"
				onload={() => (loaded = true)}
				onerror={handleError}
			/>
			{#if !loaded}
				<span class="text-sm text-gray-500">Afbeelding wordt verwerkt…</span>
			{/if}
		</div>
	{:else}
		<div class="flex items-center gap-2 rounded bg-gray-50 p-4 text-sm text-gray-500">
			<ImageOff class="size-4" /> Afbeelding niet beschikbaar
		</div>
	{/if}
	<input
		type="text"
		value={(view.attrs.caption as string | null) ?? ''}
		maxlength="500"
		placeholder="Bijschrift (optioneel)"
		class="mt-2 w-full rounded-md border-gray-300 text-sm"
		onchange={(e) => view.updateAttributes({ caption: e.currentTarget.value.trim() || null })}
	/>
</BlockFrame>
