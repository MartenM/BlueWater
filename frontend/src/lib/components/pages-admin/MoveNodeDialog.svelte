<script lang="ts">
	import { onMount, untrack } from 'svelte';
	import { Button, Modal } from '#lib';
	import { MoveContentNodeRequest } from '#lib/api/apiClient.ts';
	import type { ContentNodeAdminDto } from '#lib/api/apiClient.ts';
	import { apiClient } from '#lib/api/client.ts';
	import { FormState } from '#lib/forms/formState.svelte.ts';
	import ParentPicker from './ParentPicker.svelte';
	import { containsPages, descendantIds, findNode } from './tree';

	// Moves a node (with its subtree) under a new parent, appended as the last child.
	let {
		tree,
		node,
		onsaved,
		onclose
	}: {
		tree: ContentNodeAdminDto[];
		node: ContentNodeAdminDto;
		onsaved: () => void;
		onclose: () => void;
	} = $props();

	let dialog = $state<HTMLDialogElement>();
	const form = new FormState();
	let newParentId = $state<string | null>(untrack(() => node.parentId ?? null));
	let createRedirect = $state(false);

	const exclude = $derived(descendantIds(node));
	const hasPages = $derived(containsPages(node));
	const unchanged = $derived(newParentId === (node.parentId ?? null));

	onMount(() => {
		dialog?.showModal();
		const handleClose = () => onclose();
		dialog?.addEventListener('close', handleClose);
		return () => dialog?.removeEventListener('close', handleClose);
	});

	async function handleSubmit() {
		await form.submit(async () => {
			const siblings = newParentId ? (findNode(tree, newParentId)?.children ?? []) : tree;
			await apiClient.moveContentNode(
				node.id,
				new MoveContentNodeRequest({
					newParentId: newParentId ?? undefined,
					index: siblings.length,
					createRedirect: hasPages && createRedirect
				})
			);
			onsaved();
			dialog?.close();
		});
	}
</script>

<Modal bind:dialog maxWidth="max-w-lg">
	<div class="p-6">
		<h2 class="text-lg font-semibold text-gray-900">Verplaatsen: {node.menuLabel}</h2>
		<p class="mt-1 text-sm text-gray-500">Kies het nieuwe bovenliggende item.</p>
		<form
			onsubmit={(e) => {
				e.preventDefault();
				handleSubmit();
			}}
			class="mt-4 flex flex-col gap-4"
		>
			<ParentPicker {tree} {exclude} bind:value={newParentId} name="move-parent" />

			{#if hasPages}
				<label class="flex items-start gap-2 text-sm text-gray-700">
					<input
						type="checkbox"
						bind:checked={createRedirect}
						class="mt-0.5 rounded border-gray-300 text-primary focus:ring-primary"
					/>
					<span>Redirect aanmaken van oude URL's (1 maand geldig)</span>
				</label>
			{/if}

			{#if form.formError}
				<p class="text-sm text-red-600">{form.formError}</p>
			{/if}
			{#each Object.values(form.fieldErrors).flat() as message (message)}
				<p class="text-sm text-red-600">{message}</p>
			{/each}

			<div class="flex justify-end gap-3">
				<Button variant="secondary" size="sm" type="button" onclick={() => dialog?.close()}>
					Annuleren
				</Button>
				<Button
					variant="primary"
					size="sm"
					type="submit"
					disabled={unchanged}
					loading={form.submitting}
				>
					Verplaatsen
				</Button>
			</div>
		</form>
	</div>
</Modal>
