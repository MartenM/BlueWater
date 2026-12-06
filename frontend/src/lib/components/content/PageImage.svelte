<script lang="ts">
	import { pageAssetUrl } from '#lib/content/assets.ts';
	import { attr, type ContentNode } from '#lib/content/document.ts';

	let { node }: { node: ContentNode } = $props();

	const assetId = $derived(attr<string>(node, 'assetId'));
	const caption = $derived(attr<string>(node, 'caption'));
	const align = $derived(attr<string>(node, 'align') ?? 'center');

	const alignClass: Record<string, string> = {
		left: 'sm:float-left sm:mr-6 sm:w-1/2',
		right: 'sm:float-right sm:ml-6 sm:w-1/2',
		center: 'mx-auto max-w-2xl',
		full: 'w-full'
	};
</script>

{#if assetId}
	<figure class="{alignClass[align] ?? alignClass.center} my-4">
		<img
			src={pageAssetUrl(assetId, 'display')}
			alt={caption ?? ''}
			loading="lazy"
			class="m-0 w-full rounded-md"
		/>
		{#if caption}
			<figcaption class="text-center">{caption}</figcaption>
		{/if}
	</figure>
{/if}
