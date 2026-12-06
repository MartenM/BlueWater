<script lang="ts">
	import FileText from '@lucide/svelte/icons/file-text';
	import Download from '@lucide/svelte/icons/download';
	import { pageAssetUrl } from '#lib/content/assets.ts';
	import { attr, type ContentNode } from '#lib/content/document.ts';

	let { node }: { node: ContentNode } = $props();

	const assetId = $derived(attr<string>(node, 'assetId'));
	const label = $derived(attr<string>(node, 'label') || 'Download bestand');
</script>

<!-- eslint-disable svelte/no-navigation-without-resolve -- API download URL, not an app route -->
{#if assetId}
	<a
		href={pageAssetUrl(assetId, 'original')}
		class="not-prose my-4 flex max-w-md items-center gap-3 rounded-md border border-gray-200 px-4 py-3 text-gray-900 no-underline hover:border-primary hover:bg-gray-50"
	>
		<FileText class="size-6 shrink-0 text-gray-500" />
		<span class="flex-1 font-medium">{label}</span>
		<Download class="size-4 text-gray-500" />
	</a>
{/if}
