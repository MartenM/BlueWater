<script lang="ts">
	import { pageAssetUrl } from '#lib/content/assets.ts';
	import { attr, type ContentNode, type Discount } from '#lib/content/document.ts';

	let { node }: { node: ContentNode } = $props();

	const items = $derived(attr<Discount[]>(node, 'items') ?? []);
</script>

<div class="not-prose my-6">
	{#if items.length}
		<ul class="grid gap-6 sm:grid-cols-2">
			{#each items as item, index (index)}
				<li class="overflow-hidden rounded-md border border-gray-200 bg-white shadow-sm">
					<img
						src={pageAssetUrl(item.assetId, 'display')}
						alt=""
						loading="lazy"
						class="aspect-[3/1] w-full bg-gray-50 object-cover"
					/>
					<div class="p-4">
						<h3 class="font-semibold text-gray-900">{item.title}</h3>
						<p class="mt-1 text-sm whitespace-pre-line text-gray-600">{item.description}</p>
					</div>
				</li>
			{/each}
		</ul>
	{:else}
		<p class="text-sm text-gray-500">Er zijn momenteel geen kortingen.</p>
	{/if}
</div>
