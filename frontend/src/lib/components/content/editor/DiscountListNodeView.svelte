<script lang="ts">
	import Pencil from '@lucide/svelte/icons/pencil';
	import { pageAssetUrl } from '#lib/content/assets.ts';
	import type { Discount } from '#lib/content/document.ts';
	import { getEditorHooks } from '#lib/content/editor/hooks.ts';
	import type { BlockNodeViewProps } from '#lib/content/editor/nodeView.svelte.ts';
	import BlockFrame from './BlockFrame.svelte';

	let view: BlockNodeViewProps = $props();

	const items = $derived((view.attrs.items as Discount[] | null) ?? []);

	function edit() {
		getEditorHooks(view.editor).editDiscounts(items, (next) =>
			view.updateAttributes({ items: next })
		);
	}
</script>

<BlockFrame {view} label="Kortingen">
	{#snippet actions()}
		<button
			type="button"
			class="mr-1 inline-flex items-center gap-1 rounded px-1.5 py-1 text-xs text-gray-600 hover:bg-gray-100 hover:text-gray-900"
			onclick={edit}
		>
			<Pencil class="size-3.5" /> Bewerken
		</button>
	{/snippet}

	{#if items.length}
		<ul class="flex flex-col gap-2">
			{#each items as item, index (index)}
				<li class="flex items-center gap-3 text-sm">
					<!-- The original is available right away; resized variants only after background processing. -->
					<img
						src={pageAssetUrl(item.assetId, 'original')}
						alt=""
						class="aspect-[3/1] w-24 shrink-0 rounded bg-gray-50 object-cover"
					/>
					<span class="truncate font-medium text-gray-900">{item.title}</span>
				</li>
			{/each}
		</ul>
	{:else}
		<p class="text-sm text-gray-500">Nog geen kortingen toegevoegd.</p>
	{/if}
</BlockFrame>
