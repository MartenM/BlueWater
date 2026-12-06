<script lang="ts">
	import FileText from '@lucide/svelte/icons/file-text';
	import type { BlockNodeViewProps } from '#lib/content/editor/nodeView.svelte.ts';
	import BlockFrame from './BlockFrame.svelte';

	let view: BlockNodeViewProps = $props();
</script>

<BlockFrame {view} label="Bestand">
	<div class="flex items-center gap-2">
		<FileText class="size-5 shrink-0 text-gray-500" />
		<input
			type="text"
			value={(view.attrs.label as string | null) ?? ''}
			maxlength="200"
			placeholder="Linktekst"
			class="w-full rounded-md border-gray-300 text-sm"
			onchange={(e) => view.updateAttributes({ label: e.currentTarget.value.trim() || null })}
		/>
	</div>
</BlockFrame>
