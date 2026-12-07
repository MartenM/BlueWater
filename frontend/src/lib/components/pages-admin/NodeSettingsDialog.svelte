<script lang="ts">
	import { onMount, untrack } from 'svelte';
	import { Icon, type LucideIconData } from '@lucide/svelte';
	import { loadLucideIcon } from '#lib/lucideIcons.ts';
	import { Button, ClusterPicker, FormField, Modal } from '#lib';
	import {
		ContentNodeType,
		ContentVisibility,
		CreateContentNodeRequest,
		UpdateContentNodeSettingsRequest
	} from '#lib/api/apiClient.ts';
	import type { BuiltInRouteDto, ContentNodeAdminDto } from '#lib/api/apiClient.ts';
	import { apiClient } from '#lib/api/client.ts';
	import { FormState } from '#lib/forms/formState.svelte.ts';
	import {
		canHaveChildren,
		containsPages,
		effectiveRank,
		findNode,
		slugify,
		typeLabels,
		visibilityLabels,
		visibilityRank
	} from './tree';

	// Create/edit dialog for a content node. Mounted fresh per use: it opens itself on mount
	// and calls `onclose` when the dialog closes, so the parent just toggles its {#if}.
	let {
		tree,
		node,
		parentId = null,
		clusters,
		builtInRoutes,
		onsaved,
		onclose
	}: {
		tree: ContentNodeAdminDto[];
		/** Set when editing; omitted when creating. */
		node?: ContentNodeAdminDto;
		/** Parent for a new node (null = root). Ignored when editing. */
		parentId?: string | null;
		clusters: Array<{ id: string; name: string }>;
		builtInRoutes: BuiltInRouteDto[];
		onsaved: () => void;
		onclose: () => void;
	} = $props();

	let dialog = $state<HTMLDialogElement>();
	const form = new FormState();

	// Form fields are seeded once from the props (the dialog is mounted fresh per use), then edited.
	const initial = untrack(() => node);
	const editing = initial !== undefined;
	let type = $state(initial?.type ?? ContentNodeType.Page);
	let menuLabel = $state(initial?.menuLabel ?? '');
	let slug = $state(initial?.slug ?? '');
	let slugTouched = $state(editing);
	let builtInRouteKey = $state(initial?.builtInRouteKey ?? '');
	let externalUrl = $state(initial?.externalUrl ?? '');
	let icon = $state(initial?.icon ?? '');
	// Live preview of the typed icon name: undefined while empty, null when the name is unknown.
	let iconPreview = $state<LucideIconData | null>();

	$effect(() => {
		const name = icon.trim();
		if (!name) {
			iconPreview = undefined;
			return;
		}
		let stale = false;
		loadLucideIcon(name).then((data) => {
			if (!stale) iconPreview = data ?? null;
		});
		return () => {
			stale = true;
		};
	});
	let visibility = $state(
		initial?.visibility ??
			untrack(() => inheritedDefault(effectiveRank(tree, parentId))) ??
			ContentVisibility.Public
	);
	let viewClusterIds = $state<string[]>([...(initial?.viewClusterIds ?? [])]);
	let editorClusterIds = $state<string[]>([...(initial?.editorClusterIds ?? [])]);
	let showInMenu = $state(initial?.showInMenu ?? true);
	let createRedirect = $state(false);

	function inheritedDefault(rank: number): ContentVisibility | undefined {
		// Default a new child to its parent's effective strictness (more open isn't allowed).
		if (rank >= visibilityRank[ContentVisibility.Restricted]) return ContentVisibility.Restricted;
		if (rank >= visibilityRank[ContentVisibility.Members]) return ContentVisibility.Members;
		return undefined;
	}

	const effectiveParentId = $derived(editing ? (node?.parentId ?? null) : parentId);
	const parentLabel = $derived(findNode(tree, effectiveParentId)?.menuLabel);
	const parentRank = $derived(effectiveRank(tree, effectiveParentId));
	const hasSlug = $derived(type === ContentNodeType.Group || type === ContentNodeType.Page);
	const slugChanged = $derived(editing && (node?.slug ?? '') !== slug);
	const showRedirectOption = $derived(slugChanged && node !== undefined && containsPages(node));
	const selectedRoute = $derived(builtInRoutes.find((r) => r.key === builtInRouteKey));

	$effect(() => {
		if (!slugTouched) slug = slugify(menuLabel);
	});

	$effect(() => {
		// Pre-select the built-in route's default label when the label is still empty.
		if (selectedRoute && !menuLabel) menuLabel = selectedRoute.defaultLabel;
	});

	onMount(() => {
		dialog?.showModal();
		const handleClose = () => onclose();
		dialog?.addEventListener('close', handleClose);
		return () => dialog?.removeEventListener('close', handleClose);
	});

	async function handleSubmit() {
		await form.submit(async () => {
			const common = {
				menuLabel,
				slug: hasSlug ? slug : undefined,
				showInMenu,
				visibility,
				builtInRouteKey: type === ContentNodeType.BuiltIn ? builtInRouteKey : undefined,
				externalUrl: type === ContentNodeType.External ? externalUrl : undefined,
				icon: icon.trim() || undefined,
				viewClusterIds: visibility === ContentVisibility.Restricted ? viewClusterIds : [],
				editorClusterIds: canHaveChildren(type) ? editorClusterIds : []
			};
			if (editing && node) {
				await apiClient.updateContentNode(
					node.id,
					new UpdateContentNodeSettingsRequest({
						...common,
						createRedirect: showRedirectOption && createRedirect
					})
				);
			} else {
				await apiClient.createContentNode(
					new CreateContentNodeRequest({ ...common, parentId: parentId ?? undefined, type })
				);
			}
			onsaved();
			dialog?.close();
		});
	}

	const inputClass = (invalid: boolean) =>
		`w-full rounded-md focus:border-primary focus:ring-primary ${invalid ? 'border-red-400' : 'border-gray-300'}`;
</script>

<Modal bind:dialog maxWidth="max-w-xl">
	<div class="p-6">
		<h2 class="text-lg font-semibold text-gray-900">
			{editing ? `Instellingen: ${node?.menuLabel}` : 'Nieuw menu-item'}
		</h2>
		<p class="mt-1 text-sm text-gray-500">
			{#if editing}
				{typeLabels[type]}
			{:else}
				Onder: {parentLabel ?? 'Hoofdmenu'}
			{/if}
		</p>

		<form
			onsubmit={(e) => {
				e.preventDefault();
				handleSubmit();
			}}
			class="mt-4 flex flex-col gap-4"
		>
			{#if !editing}
				<fieldset class="flex flex-col gap-1">
					<legend class="mb-1 text-sm font-medium text-gray-700">Type</legend>
					<div class="grid grid-cols-2 gap-2">
						{#each Object.values(ContentNodeType) as t (t)}
							<label
								class="flex cursor-pointer items-center gap-2 rounded-md border px-3 py-2 text-sm {type ===
								t
									? 'border-primary bg-primary/5'
									: 'border-gray-300'}"
							>
								<input
									type="radio"
									name="type"
									value={t}
									bind:group={type}
									class="text-primary focus:ring-primary"
								/>
								{typeLabels[t]}
							</label>
						{/each}
					</div>
				</fieldset>
			{/if}

			<FormField label="Label in menu" errors={form.errorsFor('menuLabel')}>
				{#snippet children(invalid)}
					<input type="text" required bind:value={menuLabel} class={inputClass(invalid)} />
				{/snippet}
			</FormField>

			<FormField label="Icoon (optioneel)" errors={form.errorsFor('icon')}>
				{#snippet children(invalid)}
					<div class="flex items-center gap-3">
						<input
							type="text"
							pattern="[a-z0-9\-]*"
							placeholder="bijv. ship"
							bind:value={icon}
							class="{inputClass(invalid)} font-mono text-sm"
						/>
						<span
							class="flex size-10 shrink-0 items-center justify-center rounded-md border border-gray-200 text-gray-700"
							title={iconPreview === null ? 'Onbekend icoon' : undefined}
						>
							{#if iconPreview}
								<Icon icon={iconPreview} class="size-5" aria-hidden="true" />
							{/if}
						</span>
					</div>
				{/snippet}
			</FormField>
			<p class="-mt-2 text-xs text-gray-500">
				{#if iconPreview === null}
					<span class="text-red-600">Onbekend icoon.</span>
				{/if}
				Naam van een Lucide-icoon, bijv. <code>ship</code>. Bekijk alle iconen op
				<a
					href="https://lucide.dev/icons/"
					target="_blank"
					rel="noopener noreferrer"
					class="text-primary-hover underline"
				>
					lucide.dev/icons
				</a>.
			</p>

			{#if hasSlug}
				<FormField label="URL-deel (slug)" errors={form.errorsFor('slug')}>
					{#snippet children(invalid)}
						<input
							type="text"
							required
							pattern="[a-z0-9\-]+"
							bind:value={slug}
							oninput={() => (slugTouched = true)}
							class="{inputClass(invalid)} font-mono text-sm"
						/>
					{/snippet}
				</FormField>
				{#if showRedirectOption}
					<label class="flex items-start gap-2 text-sm text-gray-700">
						<input
							type="checkbox"
							bind:checked={createRedirect}
							class="mt-0.5 rounded border-gray-300 text-primary focus:ring-primary"
						/>
						<span>Redirect aanmaken van oude URL (1 maand geldig)</span>
					</label>
				{/if}
			{/if}

			{#if type === ContentNodeType.BuiltIn}
				<FormField label="Ingebouwde pagina" errors={form.errorsFor('builtInRouteKey')}>
					{#snippet children(invalid)}
						<select required bind:value={builtInRouteKey} class={inputClass(invalid)}>
							<option value="" disabled>Kies een pagina…</option>
							{#each builtInRoutes as route (route.key)}
								<option value={route.key}>{route.defaultLabel} — {route.path}</option>
							{/each}
						</select>
					{/snippet}
				</FormField>
				{#if selectedRoute}
					<p class="-mt-2 text-xs text-gray-500">
						{#if selectedRoute.anyOfPermissions.length}
							Alleen zichtbaar met een van: {selectedRoute.anyOfPermissions.join(', ')}
						{:else if selectedRoute.requiresLogin}
							Alleen zichtbaar voor ingelogde leden.
						{:else}
							Voor iedereen zichtbaar.
						{/if}
					</p>
				{/if}
			{/if}

			{#if type === ContentNodeType.External}
				<FormField label="URL" errors={form.errorsFor('externalUrl')}>
					{#snippet children(invalid)}
						<input
							type="url"
							required
							placeholder="https://"
							bind:value={externalUrl}
							class={inputClass(invalid)}
						/>
					{/snippet}
				</FormField>
			{/if}

			<fieldset class="flex flex-col gap-1">
				<legend class="mb-1 text-sm font-medium text-gray-700">Zichtbaarheid</legend>
				<div class="flex flex-wrap gap-4">
					{#each Object.values(ContentVisibility) as v (v)}
						{@const disabled = visibilityRank[v] < parentRank}
						<label
							class="flex items-center gap-2 text-sm {disabled
								? 'cursor-not-allowed text-gray-400'
								: 'cursor-pointer text-gray-700'}"
						>
							<input
								type="radio"
								name="visibility"
								value={v}
								{disabled}
								bind:group={visibility}
								class="text-primary focus:ring-primary"
							/>
							{visibilityLabels[v]}
						</label>
					{/each}
				</div>
				{#if parentRank > 0}
					<p class="text-xs text-gray-500">
						Een onderliggend item kan niet opener zijn dan het bovenliggende item.
					</p>
				{/if}
				{#each form.errorsFor('visibility') as message (message)}
					<span class="text-sm text-red-600">{message}</span>
				{/each}
			</fieldset>

			{#if visibility === ContentVisibility.Restricted}
				<div class="flex flex-col gap-1">
					<span class="text-sm font-medium text-gray-700">Zichtbaar voor clusters</span>
					<ClusterPicker
						{clusters}
						bind:selectedIds={viewClusterIds}
						invalid={form.errorsFor('viewClusterIds').length > 0}
					/>
					{#each form.errorsFor('viewClusterIds') as message (message)}
						<span class="text-sm text-red-600">{message}</span>
					{/each}
				</div>
			{/if}

			{#if canHaveChildren(type)}
				<div class="flex flex-col gap-1">
					<span class="text-sm font-medium text-gray-700">Redacteuren (clusters)</span>
					<ClusterPicker {clusters} bind:selectedIds={editorClusterIds} />
					<p class="text-xs text-gray-500">
						Leden van deze clusters mogen de inhoud van dit item en alles eronder bewerken en
						publiceren.
					</p>
				</div>
			{/if}

			<label class="flex items-center gap-2 text-sm text-gray-700">
				<input
					type="checkbox"
					bind:checked={showInMenu}
					class="rounded border-gray-300 text-primary focus:ring-primary"
				/>
				Tonen in menu
			</label>

			{#if form.formError}
				<p class="text-sm text-red-600">{form.formError}</p>
			{/if}

			<div class="flex justify-end gap-3">
				<Button variant="secondary" size="sm" type="button" onclick={() => dialog?.close()}>
					Annuleren
				</Button>
				<Button variant="primary" size="sm" type="submit" loading={form.submitting}>
					{editing ? 'Opslaan' : 'Aanmaken'}
				</Button>
			</div>
		</form>
	</div>
</Modal>
