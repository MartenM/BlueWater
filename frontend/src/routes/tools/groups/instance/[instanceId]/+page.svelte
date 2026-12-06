<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { apiClient } from '#lib/api/client.ts';
	import {
		HasPermission,
		BlueAlert,
		ConfirmDialog,
		InstanceMemberManager,
		InstancePermissionManager,
		breadcrumbs,
		session,
		AsyncContent,
		resource
	} from '#lib';
	import { AlertLevel } from '#lib/alert.ts';
	import { BluePermission } from '#lib/api/apiClient.ts';
	import type { PageProps } from './$types';

	let { params }: PageProps = $props();

	let deleteError = $state<string | null>(null);
	let deleting = $state(false);
	let deleteDialog = $state<HTMLDialogElement>();

	const canModify = $derived(session.hasPermission(BluePermission.AdminModifyGroups));

	const instanceResource = resource(() => apiClient.userGroupInstancesGET(params.instanceId));

	$effect(() => {
		const instance = instanceResource.data;
		if (!instance) return;
		breadcrumbs.set([
			{ label: 'Groepen', href: '/tools/groups' },
			{ label: instance.userGroupName, href: `/tools/groups/group/${instance.userGroupId}` },
			{ label: instance.seasonName }
		]);
		return () => breadcrumbs.clear();
	});

	async function handleDelete() {
		const instance = instanceResource.data;
		if (!instance) return;
		deleting = true;
		deleteError = null;
		try {
			await apiClient.userGroupInstancesDELETE(instance.id);
			goto(resolve('/tools/groups/group/[groupId]', { groupId: instance.userGroupId }));
		} catch {
			deleteError = 'Verwijderen is mislukt. Probeer het later opnieuw.';
			deleting = false;
		}
	}
</script>

<AsyncContent resource={instanceResource} errorMessage="Instantie kon niet worden geladen.">
	{#snippet children(instance)}
		<div class="flex items-center justify-between">
			<div>
				<h1 class="text-2xl font-bold text-gray-900">{instance.userGroupName}</h1>
				<p class="text-sm text-gray-500">{instance.seasonName}</p>
			</div>
			<HasPermission permission={BluePermission.AdminModifyGroups}>
				<button
					type="button"
					onclick={() => deleteDialog?.showModal()}
					disabled={deleting}
					class="text-sm font-medium text-red-600 hover:underline disabled:opacity-60"
				>
					Instantie verwijderen
				</button>
			</HasPermission>
		</div>

		{#if deleteError}
			<div class="mt-4">
				<BlueAlert level={AlertLevel.Danger}>{deleteError}</BlueAlert>
			</div>
		{/if}

		<ConfirmDialog
			bind:dialog={deleteDialog}
			message={`Instantie voor ${instance.seasonName} verwijderen?`}
			onConfirm={handleDelete}
		/>

		<div class="mt-6 grid grid-cols-2 gap-8">
			<InstanceMemberManager
				instanceId={instance.id}
				categoryId={instance.userGroupCategoryId}
				members={instance.members}
				readonly={!canModify}
			/>
			<InstancePermissionManager
				userGroupId={instance.userGroupId}
				permissions={instance.permissions}
			/>
		</div>
	{/snippet}
</AsyncContent>
