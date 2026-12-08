<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { apiClient } from '#lib/api/client.ts';
	import { PageHeader, GroupForm, breadcrumbs, AsyncContent, resource } from '#lib';
	import type { UpsertUserGroupRequest } from '#lib/api/apiClient.ts';
	import type { PageProps } from './$types';

	let { params }: PageProps = $props();

	const group = resource(() => apiClient.userGroupsGET(params.groupId));

	async function handleEdit(request: UpsertUserGroupRequest) {
		await apiClient.userGroupsPUT(params.groupId, request);
		goto(resolve('/tools/groups/group/[groupId]', { groupId: params.groupId }));
	}

	$effect(() => {
		breadcrumbs.set([{ label: 'Groepen', href: '/tools/groups' }, { label: 'Groep bewerken' }]);
		return () => breadcrumbs.clear();
	});
</script>

<PageHeader title="Groep bewerken" />
<div class="max-w-md">
	<AsyncContent resource={group} errorMessage="Groep kon niet worden geladen.">
		{#snippet children(group)}
			<GroupForm
				{group}
				categoryId={group.userGroupCategoryId}
				categoryName={group.userGroupCategoryName}
				submitLabel="Opslaan"
				onSubmit={handleEdit}
			/>
		{/snippet}
	</AsyncContent>
</div>
