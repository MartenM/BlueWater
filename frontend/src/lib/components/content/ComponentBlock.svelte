<script lang="ts">
	import { attr, type ContentNode } from '#lib/content/document.ts';
	import { pageComponents } from '#lib/content/components/registry.ts';
	import { getContentRenderContext } from './context';

	let { node }: { node: ContentNode } = $props();

	const getCtx = getContentRenderContext();
	const ctx = $derived(getCtx());
	const name = $derived(attr<string>(node, 'name') ?? '');
	const Component = $derived(pageComponents[name]?.view);
	const data = $derived(ctx.componentData[ctx.componentKeys.get(node) ?? '']);
</script>

{#if Component}
	<div class="not-prose my-6">
		<Component {data} pageId={ctx.pageId} />
	</div>
{:else if ctx.canEdit}
	<p
		class="not-prose my-4 rounded-md border border-amber-300 bg-amber-50 px-3 py-2 text-sm text-amber-800"
	>
		Onbekend component “{name}” — dit blok wordt niet getoond aan bezoekers.
	</p>
{/if}
