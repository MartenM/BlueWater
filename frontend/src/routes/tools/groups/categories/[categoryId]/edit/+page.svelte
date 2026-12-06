<script lang="ts">
	import { goto } from '$app/navigation';
	import { apiClient } from '#lib/api/client.ts';
	import {
		CategoryForm,
		CategoryRoleManager,
		BlueAlert,
		ConfirmDialog,
		breadcrumbs,
		AsyncContent,
		resource
	} from '#lib';
	import { AlertLevel } from '#lib/alert.ts';
	import type { UpsertUserGroupCategoryRequest } from '#lib/api/apiClient.ts';
	import type { PageProps } from './$types';

	let { params }: PageProps = $props();

	let deleteError = $state<string | null>(null);
	let deleting = $state(false);
	let deleteDialog = $state<HTMLDialogElement>();

	const categoryResource = resource(() => apiClient.userGroupCategoriesGET(params.categoryId));

	async function handleEdit(request: UpsertUserGroupCategoryRequest) {
		categoryResource.data = await apiClient.userGroupCategoriesPUT(params.categoryId, request);
	}

	async function handleDelete() {
		const category = categoryResource.data;
		if (!category) return;
		deleting = true;
		deleteError = null;
		try {
			await apiClient.userGroupCategoriesDELETE(category.id);
			// eslint-disable-next-line svelte/no-navigation-without-resolve -- static route with a query string, not a literal resolve() can check
			goto('/tools/groups?tab=categories');
		} catch {
			deleteError = 'Verwijderen is mislukt. Probeer het later opnieuw.';
			deleting = false;
		}
	}

	$effect(() => {
		breadcrumbs.set([
			{ label: 'Groepen', href: '/tools/groups' },
			{ label: 'Categorieën', href: '/tools/groups?tab=categories' },
			{ label: 'Categorie bewerken' }
		]);
		return () => breadcrumbs.clear();
	});
</script>

<h1 class="text-2xl font-bold text-gray-900">Categorie bewerken</h1>

<div class="mt-4">
	<AsyncContent resource={categoryResource} errorMessage="Categorie kon niet worden geladen.">
		{#snippet children(category)}
			<div class="mt-6 max-w-md">
				<CategoryForm {category} submitLabel="Opslaan" onSubmit={handleEdit} />
			</div>

			<div class="mt-8">
				<CategoryRoleManager categoryId={category.id} />
			</div>

			<div class="mt-8 border-t border-gray-200 pt-6">
				<button
					type="button"
					onclick={() => deleteDialog?.showModal()}
					disabled={deleting}
					class="text-sm font-medium text-red-600 hover:underline disabled:opacity-60"
				>
					Categorie verwijderen
				</button>
				{#if deleteError}
					<div class="mt-3">
						<BlueAlert level={AlertLevel.Danger}>{deleteError}</BlueAlert>
					</div>
				{/if}
			</div>

			<ConfirmDialog
				bind:dialog={deleteDialog}
				message={`Categorie "${category.name}" verwijderen?`}
				onConfirm={handleDelete}
			/>
		{/snippet}
	</AsyncContent>
</div>
