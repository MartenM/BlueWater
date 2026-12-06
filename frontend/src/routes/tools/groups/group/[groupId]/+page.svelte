<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { apiClient } from '#lib/api/client.ts';
	import {
		HasPermission,
		BlueAlert,
		ConfirmDialog,
		GroupPermissionManager,
		breadcrumbs,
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

	const groupResource = resource(async () => {
		const [group, allInstances] = await Promise.all([
			apiClient.userGroupsGET(params.groupId),
			apiClient.userGroupInstancesAll()
		]);
		const instances = allInstances
			.filter((i) => i.userGroupId === params.groupId)
			.map((i) => ({
				id: i.id,
				seasonName: i.seasonName,
				memberCount: i.members.length,
				permissionCount: i.permissions.length
			}));
		return { group, instances };
	});

	$effect(() => {
		const group = groupResource.data?.group;
		if (!group) return;
		breadcrumbs.set([{ label: 'Groepen', href: '/tools/groups' }, { label: group.name }]);
		return () => breadcrumbs.clear();
	});

	async function handleDelete() {
		const group = groupResource.data?.group;
		if (!group) return;
		deleting = true;
		deleteError = null;
		try {
			await apiClient.userGroupsDELETE(group.id);
			goto(resolve('/tools/groups'));
		} catch {
			deleteError = 'Verwijderen is mislukt. Probeer het later opnieuw.';
			deleting = false;
		}
	}
</script>

<AsyncContent resource={groupResource} errorMessage="Groep kon niet worden geladen.">
	{#snippet children({ group, instances })}
		<div class="flex items-center justify-between">
			<div>
				<h1 class="text-2xl font-bold text-gray-900">{group.name}</h1>
				<p class="text-sm text-gray-500">
					{group.userGroupCategoryName} &middot; {group.description}
				</p>
			</div>
			<HasPermission permission={BluePermission.AdminModifyGroups}>
				<div class="flex gap-3">
					<a
						href={resolve('/tools/groups/group/[groupId]/edit', { groupId: group.id })}
						class="text-sm font-medium text-primary-hover hover:underline"
					>
						Bewerken
					</a>
					<button
						type="button"
						onclick={() => deleteDialog?.showModal()}
						disabled={deleting}
						class="text-sm font-medium text-red-600 hover:underline disabled:opacity-60"
					>
						Verwijderen
					</button>
				</div>
			</HasPermission>
		</div>

		{#if deleteError}
			<div class="mt-4">
				<BlueAlert level={AlertLevel.Danger}>{deleteError}</BlueAlert>
			</div>
		{/if}

		<ConfirmDialog
			bind:dialog={deleteDialog}
			message={`Groep "${group.name}" verwijderen?`}
			onConfirm={handleDelete}
		/>

		<div class="mt-8">
			<HasPermission permission={BluePermission.AdminModifyGroups}>
				<GroupPermissionManager
					groupId={group.id}
					categoryId={group.userGroupCategoryId}
					permissions={group.permissions}
				/>
			</HasPermission>
		</div>

		<div class="mt-8 flex items-center justify-between">
			<h2 class="text-sm font-semibold text-gray-700">Instanties per seizoen</h2>
			<HasPermission permission={BluePermission.AdminModifyGroups}>
				<!-- eslint-disable svelte/no-navigation-without-resolve -- resolve() result with an appended query string, not a static route literal -->
				<a
					href={resolve('/tools/groups/instances/new') + `?groupId=${group.id}`}
					class="text-sm font-medium text-primary-hover hover:underline"
				>
					<!-- eslint-enable svelte/no-navigation-without-resolve -->
					Nieuwe instantie
				</a>
			</HasPermission>
		</div>

		<div class="mt-2 divide-y divide-gray-200 border-t border-gray-200">
			{#each instances as instance (instance.id)}
				<a
					href={resolve('/tools/groups/instance/[instanceId]', { instanceId: instance.id })}
					class="flex items-center justify-between py-2 hover:bg-gray-50"
				>
					<span class="font-medium text-gray-900">{instance.seasonName}</span>
					<span class="text-sm text-gray-500">
						{instance.memberCount} leden &middot; {instance.permissionCount} permissies
					</span>
				</a>
			{:else}
				<p class="py-6 text-sm text-gray-500">Geen instanties voor deze groep.</p>
			{/each}
		</div>
	{/snippet}
</AsyncContent>
