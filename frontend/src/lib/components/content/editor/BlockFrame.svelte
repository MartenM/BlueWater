<script lang="ts">
	import ArrowDown from '@lucide/svelte/icons/arrow-down';
	import ArrowUp from '@lucide/svelte/icons/arrow-up';
	import Trash2 from '@lucide/svelte/icons/trash-2';
	import type { Snippet } from 'svelte';
	import type { BlockNodeViewProps } from '#lib/content/editor/nodeView.svelte.ts';

	let {
		view,
		label,
		actions,
		children
	}: {
		view: BlockNodeViewProps;
		label: string;
		actions?: Snippet;
		children: Snippet;
	} = $props();

	const buttonClass =
		'inline-flex items-center gap-1 rounded px-1.5 py-1 text-xs text-gray-600 hover:bg-gray-100 hover:text-gray-900';
</script>

<!-- Shared chrome for editor block node views: label, extra actions, move up/down and delete. -->
<div
	class="group rounded-md border bg-white {view.selected
		? 'border-primary ring-2 ring-primary/30'
		: 'border-gray-200'}"
>
	<div class="flex items-center justify-between gap-2 border-b border-gray-100 px-2 py-1">
		<span class="text-xs font-medium tracking-wide text-gray-500 uppercase">{label}</span>
		<div class="flex items-center gap-0.5">
			{@render actions?.()}
			<button type="button" class={buttonClass} title="Omhoog" onclick={() => view.move(-1)}>
				<ArrowUp class="size-3.5" />
			</button>
			<button type="button" class={buttonClass} title="Omlaag" onclick={() => view.move(1)}>
				<ArrowDown class="size-3.5" />
			</button>
			<button
				type="button"
				class="{buttonClass} hover:text-red-600"
				title="Verwijderen"
				onclick={() => view.remove()}
			>
				<Trash2 class="size-3.5" />
			</button>
		</div>
	</div>
	<div class="p-3">
		{@render children()}
	</div>
</div>
