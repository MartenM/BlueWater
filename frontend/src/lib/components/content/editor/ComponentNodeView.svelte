<script lang="ts">
	import Settings from '@lucide/svelte/icons/settings';
	import Puzzle from '@lucide/svelte/icons/puzzle';
	import { pageComponents, type ComponentSettings } from '#lib/content/components/registry.ts';
	import { getEditorHooks } from '#lib/content/editor/hooks.ts';
	import type { BlockNodeViewProps } from '#lib/content/editor/nodeView.svelte.ts';
	import { groupName } from '#lib/content/editor/groups.svelte.ts';
	import BlockFrame from './BlockFrame.svelte';

	let view: BlockNodeViewProps = $props();

	const name = $derived((view.attrs.name as string | null) ?? '');
	const settings = $derived((view.attrs.settings as ComponentSettings | null) ?? {});
	const entry = $derived(pageComponents[name]);

	// Short summary of the configuration, per component.
	const summary = $derived.by(() => {
		if (name === 'memberList') {
			const id = settings.groupId as string | null;
			return id ? (groupName(id) ?? 'Groep') : 'Nog geen groep gekozen';
		}
		return '';
	});

	function openSettings() {
		getEditorHooks(view.editor).editComponentSettings(name, settings, (next) =>
			view.updateAttributes({ settings: next })
		);
	}
</script>

<BlockFrame {view} label="Component">
	{#snippet actions()}
		{#if entry}
			<button
				type="button"
				class="mr-1 inline-flex items-center gap-1 rounded px-1.5 py-1 text-xs text-gray-600 hover:bg-gray-100 hover:text-gray-900"
				onclick={openSettings}
			>
				<Settings class="size-3.5" /> Instellingen
			</button>
		{/if}
	{/snippet}

	<div class="flex items-center gap-3">
		<Puzzle class="size-5 shrink-0 text-primary" />
		<div class="text-sm">
			<div class="font-medium text-gray-900">
				{entry?.label ?? `Onbekend component “${name}”`}{summary ? ` — ${summary}` : ''}
			</div>
			{#if entry}
				<div class="text-gray-500">{entry.description}</div>
			{/if}
		</div>
	</div>
</BlockFrame>
