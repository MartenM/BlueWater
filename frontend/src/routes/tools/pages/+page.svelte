<script lang="ts">
	import { SvelteSet } from 'svelte/reactivity';
	import { resolve } from '$app/paths';
	import { Button, ConfirmDialog, breadcrumbs, AsyncContent, resource } from '#lib';
	import { MoveContentNodeRequest } from '#lib/api/apiClient.ts';
	import type { ContentNodeAdminDto } from '#lib/api/apiClient.ts';
	import { apiClient } from '#lib/api/client.ts';
	import { extractApiError } from '#lib/forms/apiError.ts';
	import TreeRow from '#lib/components/pages-admin/TreeRow.svelte';
	import NodeSettingsDialog from '#lib/components/pages-admin/NodeSettingsDialog.svelte';
	import MoveNodeDialog from '#lib/components/pages-admin/MoveNodeDialog.svelte';
	import { countDescendants, siblingsOf } from '#lib/components/pages-admin/tree.ts';
	import type { TreeRowActions } from '#lib/components/pages-admin/tree.ts';

	const pageTree = resource(async () => {
		const [tree, clusters, builtInRoutes] = await Promise.all([
			apiClient.getPageTree(),
			apiClient.memberClustersAll(),
			apiClient.listBuiltInRoutes()
		]);
		return { tree, clusters, builtInRoutes };
	});
	const tree = $derived(pageTree.data?.tree ?? []);
	const clusters = $derived(pageTree.data?.clusters ?? []);
	const builtInRoutes = $derived(pageTree.data?.builtInRoutes ?? []);
	let actionError = $state<string | null>(null);
	let busy = $state(false);
	const collapsed = new SvelteSet<string>();

	// Dialog targets: each dialog is mounted only while its target is set.
	let settingsTarget = $state<{ node?: ContentNodeAdminDto; parentId: string | null } | null>(null);
	let moveTarget = $state<ContentNodeAdminDto | null>(null);
	let archiveTarget = $state<ContentNodeAdminDto | null>(null);
	let archiveDialog = $state<HTMLDialogElement>();

	$effect(() => {
		breadcrumbs.set([{ label: "Pagina's" }]);
		return () => breadcrumbs.clear();
	});

	async function loadTree() {
		const tree = await apiClient.getPageTree();
		if (pageTree.data) pageTree.data.tree = tree;
	}

	async function runAction(fn: () => Promise<unknown>) {
		actionError = null;
		busy = true;
		try {
			await fn();
			await loadTree();
		} catch (e) {
			actionError = extractApiError(e).formError ?? 'De actie is mislukt.';
		} finally {
			busy = false;
		}
	}

	function toggle(id: string) {
		if (collapsed.has(id)) collapsed.delete(id);
		else collapsed.add(id);
	}

	const actions: TreeRowActions = {
		addChild: (parent) => (settingsTarget = { parentId: parent.id }),
		settings: (node) => (settingsTarget = { node, parentId: node.parentId ?? null }),
		move: (node) => (moveTarget = node),
		archive: (node) => {
			archiveTarget = node;
			archiveDialog?.showModal();
		},
		reorder: (node, delta) => {
			const index = siblingsOf(tree, node).findIndex((n) => n.id === node.id);
			runAction(() =>
				apiClient.moveContentNode(
					node.id,
					new MoveContentNodeRequest({
						newParentId: node.parentId,
						index: index + delta,
						createRedirect: false
					})
				)
			);
		}
	};

	const archiveMessage = $derived.by(() => {
		if (!archiveTarget) return '';
		const count = countDescendants(archiveTarget);
		const extra =
			count > 0
				? ` Ook ${count} onderliggend${count === 1 ? ' item wordt' : 'e items worden'} gearchiveerd.`
				: '';
		return `"${archiveTarget.menuLabel}" archiveren?${extra} Je kunt dit later herstellen vanuit het archief.`;
	});
</script>

<div class="flex flex-wrap items-center justify-between gap-3">
	<h1 class="text-2xl font-bold text-gray-900">Pagina's &amp; menu</h1>
	<div class="flex gap-2">
		<Button variant="secondary" size="sm" href={resolve('/tools/pages/archive')}>Archief</Button>
		<Button variant="primary" size="sm" onclick={() => (settingsTarget = { parentId: null })}>
			Nieuw hoofdmenu-item
		</Button>
	</div>
</div>
<p class="mt-1 text-sm text-gray-500">
	De structuur hieronder bepaalt het menu. Bezoekers zien alleen items waar ze toegang toe hebben.
</p>

{#if actionError}
	<p class="mt-4 rounded-md bg-red-50 px-3 py-2 text-sm text-red-700">{actionError}</p>
{/if}

<div class="mt-4">
	<AsyncContent resource={pageTree} errorMessage="De paginastructuur kon niet worden geladen.">
		{#snippet children({ tree })}
			<div class="rounded-md border border-gray-200 bg-white">
				{#if tree.length === 0}
					<p class="p-6 text-sm text-gray-500">Nog geen menu-items. Maak een hoofdmenu-item aan.</p>
				{:else}
					<ul>
						{#each tree as node, i (node.id)}
							<TreeRow
								{node}
								index={i}
								siblingCount={tree.length}
								{collapsed}
								ontoggle={toggle}
								{actions}
								{busy}
							/>
						{/each}
					</ul>
				{/if}
			</div>
		{/snippet}
	</AsyncContent>
</div>

{#if settingsTarget}
	<NodeSettingsDialog
		{tree}
		node={settingsTarget.node}
		parentId={settingsTarget.parentId}
		{clusters}
		{builtInRoutes}
		onsaved={loadTree}
		onclose={() => (settingsTarget = null)}
	/>
{/if}

{#if moveTarget}
	<MoveNodeDialog {tree} node={moveTarget} onsaved={loadTree} onclose={() => (moveTarget = null)} />
{/if}

<ConfirmDialog
	bind:dialog={archiveDialog}
	message={archiveMessage}
	confirmLabel="Archiveren"
	onConfirm={() => {
		const target = archiveTarget;
		if (target) runAction(() => apiClient.archiveContentNode(target.id));
	}}
/>
