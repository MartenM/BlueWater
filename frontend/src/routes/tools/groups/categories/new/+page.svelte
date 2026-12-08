<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { apiClient } from '#lib/api/client.ts';
	import { PageHeader, CategoryForm, breadcrumbs } from '#lib';
	import type { UpsertUserGroupCategoryRequest } from '#lib/api/apiClient.ts';

	async function handleCreate(request: UpsertUserGroupCategoryRequest) {
		const category = await apiClient.userGroupCategoriesPOST(request);
		goto(resolve('/tools/groups/categories/[categoryId]/edit', { categoryId: category.id }));
	}

	$effect(() => {
		breadcrumbs.set([
			{ label: 'Groepen', href: '/tools/groups' },
			{ label: 'Categorieën', href: '/tools/groups?tab=categories' },
			{ label: 'Nieuwe categorie' }
		]);
		return () => breadcrumbs.clear();
	});
</script>

<PageHeader title="Nieuwe categorie" />
<div class="max-w-md">
	<CategoryForm submitLabel="Aanmaken" onSubmit={handleCreate} />
</div>
