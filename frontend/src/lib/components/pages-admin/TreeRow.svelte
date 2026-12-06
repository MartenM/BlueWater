<script lang="ts">
	/* eslint-disable svelte/no-navigation-without-resolve -- page paths are data-driven strings */
	import ChevronRight from '@lucide/svelte/icons/chevron-right';
	import Folder from '@lucide/svelte/icons/folder';
	import FileText from '@lucide/svelte/icons/file-text';
	import LayoutGrid from '@lucide/svelte/icons/layout-grid';
	import ExternalLink from '@lucide/svelte/icons/external-link';
	import ArrowUp from '@lucide/svelte/icons/arrow-up';
	import ArrowDown from '@lucide/svelte/icons/arrow-down';
	import { resolve } from '$app/paths';
	import { ContentNodeType, ContentVisibility } from '#lib/api/apiClient.ts';
	import type { ContentNodeAdminDto } from '#lib/api/apiClient.ts';
	import Self from './TreeRow.svelte';
	import { canHaveChildren, typeLabels, visibilityLabels, type TreeRowActions } from './tree';

	let {
		node,
		depth = 0,
		index,
		siblingCount,
		collapsed,
		ontoggle,
		actions,
		busy = false
	}: {
		node: ContentNodeAdminDto;
		depth?: number;
		index: number;
		siblingCount: number;
		/** Ids of collapsed nodes (everything is expanded by default). */
		collapsed: Set<string>;
		ontoggle: (id: string) => void;
		actions: TreeRowActions;
		busy?: boolean;
	} = $props();

	const isCollapsed = $derived(collapsed.has(node.id));
	const hasChildren = $derived(node.children.length > 0);

	const icons = {
		[ContentNodeType.Group]: Folder,
		[ContentNodeType.Page]: FileText,
		[ContentNodeType.BuiltIn]: LayoutGrid,
		[ContentNodeType.External]: ExternalLink
	};
	const Icon = $derived(icons[node.type]);

	const visibilityBadge: Record<ContentVisibility, string> = {
		[ContentVisibility.Public]: 'bg-green-50 text-green-700',
		[ContentVisibility.Members]: 'bg-blue-50 text-blue-700',
		[ContentVisibility.Restricted]: 'bg-amber-50 text-amber-700'
	};

	const actionClass =
		'rounded px-2 py-1 text-xs text-gray-600 hover:bg-gray-100 hover:text-gray-900 disabled:cursor-not-allowed disabled:opacity-40';
</script>

<li>
	<div
		class="group flex flex-wrap items-center gap-x-3 gap-y-1 border-b border-gray-100 py-2 pr-2 hover:bg-gray-50"
		style="padding-left: {0.5 + depth * 1.5}rem"
	>
		<button
			type="button"
			class="flex h-5 w-5 items-center justify-center rounded text-gray-400 hover:text-gray-700 {hasChildren
				? ''
				: 'invisible'}"
			aria-label={isCollapsed ? 'Uitklappen' : 'Inklappen'}
			aria-expanded={!isCollapsed}
			onclick={() => ontoggle(node.id)}
		>
			<ChevronRight class="h-4 w-4 transition-transform {isCollapsed ? '' : 'rotate-90'}" />
		</button>

		<Icon class="h-4 w-4 shrink-0 text-gray-500" aria-label={typeLabels[node.type]} />

		<div class="flex min-w-0 flex-1 flex-col">
			<span class="truncate font-medium text-gray-900">{node.menuLabel}</span>
			{#if node.path}
				<span class="truncate font-mono text-xs text-gray-400">{node.path}</span>
			{/if}
		</div>

		<div class="flex flex-wrap items-center gap-1.5">
			<span class="rounded px-1.5 py-0.5 text-xs {visibilityBadge[node.visibility]}">
				{visibilityLabels[node.visibility]}
			</span>
			{#if !node.showInMenu}
				<span class="rounded bg-gray-100 px-1.5 py-0.5 text-xs text-gray-600">Niet in menu</span>
			{/if}
			{#if node.type === ContentNodeType.Page}
				{#if !node.isPublished}
					<span class="rounded bg-red-50 px-1.5 py-0.5 text-xs text-red-700">
						Niet gepubliceerd
					</span>
				{/if}
				{#if node.hasDraft}
					<span class="rounded bg-yellow-50 px-1.5 py-0.5 text-xs text-yellow-800">Concept</span>
				{/if}
			{/if}
		</div>

		<div class="flex flex-wrap items-center gap-0.5">
			<button
				type="button"
				class={actionClass}
				disabled={busy || index === 0}
				aria-label="Omhoog"
				title="Omhoog"
				onclick={() => actions.reorder(node, -1)}
			>
				<ArrowUp class="h-3.5 w-3.5" />
			</button>
			<button
				type="button"
				class={actionClass}
				disabled={busy || index === siblingCount - 1}
				aria-label="Omlaag"
				title="Omlaag"
				onclick={() => actions.reorder(node, 1)}
			>
				<ArrowDown class="h-3.5 w-3.5" />
			</button>
			{#if node.type === ContentNodeType.Page && node.path}
				<a class={actionClass} href={node.path}>Bekijken</a>
				<a class={actionClass} href="{node.path}?edit=1">Bewerken</a>
				<a class={actionClass} href={resolve('/tools/pages/[id]/revisions', { id: node.id })}>
					Revisies
				</a>
			{/if}
			{#if canHaveChildren(node.type)}
				<button type="button" class={actionClass} onclick={() => actions.addChild(node)}>
					Toevoegen
				</button>
			{/if}
			<button type="button" class={actionClass} onclick={() => actions.settings(node)}>
				Instellingen
			</button>
			<button type="button" class={actionClass} onclick={() => actions.move(node)}>
				Verplaatsen…
			</button>
			<button
				type="button"
				class="{actionClass} text-red-600 hover:bg-red-50 hover:text-red-700"
				onclick={() => actions.archive(node)}
			>
				Archiveren
			</button>
		</div>
	</div>

	{#if hasChildren && !isCollapsed}
		<ul>
			{#each node.children as child, i (child.id)}
				<Self
					node={child}
					depth={depth + 1}
					index={i}
					siblingCount={node.children.length}
					{collapsed}
					{ontoggle}
					{actions}
					{busy}
				/>
			{/each}
		</ul>
	{/if}
</li>
