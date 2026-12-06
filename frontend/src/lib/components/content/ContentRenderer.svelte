<script lang="ts">
	import type { PageComponentDataDto } from '#lib/api/apiClient.ts';
	import { componentKeys, type ContentNode } from '#lib/content/document.ts';
	import ContentNodes from './ContentNodes.svelte';
	import { setContentRenderContext } from './context';

	// Renders stored TipTap JSON with Svelte components only — never {@html} — so content can't
	// inject markup. The backend validates the same node whitelist on save.
	let {
		content,
		componentData = {},
		pageId,
		canEdit = false
	}: {
		content: unknown;
		componentData?: Record<string, PageComponentDataDto>;
		pageId: string;
		canEdit?: boolean;
	} = $props();

	const doc = $derived(content as ContentNode | null | undefined);
	const keys = $derived(componentKeys(doc));

	setContentRenderContext(() => ({ pageId, canEdit, componentKeys: keys, componentData }));
</script>

<div class="prose max-w-none prose-a:text-primary-hover">
	{#if doc?.content?.length}
		<ContentNodes nodes={doc.content} />
	{/if}
</div>
