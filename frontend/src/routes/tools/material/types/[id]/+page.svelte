<script lang="ts">
	import { resolve } from '$app/paths';
	import { goto } from '$app/navigation';
	import {
		PageHeader,
		HasPermission,
		ConfirmDialog,
		Button,
		breadcrumbs,
		AsyncContent,
		resource
	} from '#lib';
	import { BluePermission } from '#lib/api/apiClient.ts';
	import { apiClient } from '#lib/api/client.ts';
	import type { PageProps } from './$types';

	let { params }: PageProps = $props();

	let deleteDialog = $state<HTMLDialogElement>();

	const equipmentTypeResource = resource(() => apiClient.typesGET2(params.id));

	$effect(() => {
		const equipmentType = equipmentTypeResource.data;
		if (equipmentType) {
			breadcrumbs.set([
				{ label: 'Materiaal', href: '/tools/material' },
				{ label: 'Materiaaltypen', href: '/tools/material/types' },
				{ label: equipmentType.name }
			]);
		}
		return () => breadcrumbs.clear();
	});

	async function handleDelete() {
		await apiClient.typesDELETE2(params.id);
		goto(resolve('/tools/material/types'));
	}
</script>

<AsyncContent
	resource={equipmentTypeResource}
	errorMessage="Materiaaltype kon niet worden geladen."
>
	{#snippet children(equipmentType)}
		<PageHeader title={equipmentType.name}>
			{#snippet actions()}
				<HasPermission permission={BluePermission.MaterialModify}>
					<div class="flex gap-3">
						<Button
							href={resolve('/tools/material/types/[id]/edit', { id: params.id })}
							variant="secondary"
							size="sm"
						>
							Bewerken
						</Button>
						<Button variant="danger" size="sm" onclick={() => deleteDialog?.showModal()}>
							Verwijderen
						</Button>
					</div>
				</HasPermission>
			{/snippet}
		</PageHeader>

		<dl class="grid grid-cols-1 gap-4 sm:grid-cols-2">
			<div>
				<dt class="text-sm font-medium text-gray-500">Code</dt>
				<dd class="mt-1 text-sm text-gray-900">{equipmentType.code}</dd>
			</div>
			<div>
				<dt class="text-sm font-medium text-gray-500">Aantal roeiers</dt>
				<dd class="mt-1 text-sm text-gray-900">{equipmentType.rowersCount}</dd>
			</div>
			<div>
				<dt class="text-sm font-medium text-gray-500">Tonen in Materiaalplanner</dt>
				<dd class="mt-1 text-sm text-gray-900">
					{equipmentType.showInMaterialPlanner ? 'Ja' : 'Nee'}
				</dd>
			</div>
			<div>
				<dt class="text-sm font-medium text-gray-500">Tonen in Outing Planner</dt>
				<dd class="mt-1 text-sm text-gray-900">
					{equipmentType.showInOutingPlanner ? 'Ja' : 'Nee'}
				</dd>
			</div>
			<div>
				<dt class="text-sm font-medium text-gray-500">Scull</dt>
				<dd class="mt-1 text-sm text-gray-900">{equipmentType.scull ? 'Ja' : 'Nee'}</dd>
			</div>
			<div>
				<dt class="text-sm font-medium text-gray-500">Met stuurman</dt>
				<dd class="mt-1 text-sm text-gray-900">{equipmentType.coxed ? 'Ja' : 'Nee'}</dd>
			</div>
		</dl>

		<ConfirmDialog
			bind:dialog={deleteDialog}
			message="Weet je zeker dat je '{equipmentType.name}' wil verwijderen?"
			confirmLabel="Verwijderen"
			onConfirm={handleDelete}
		/>
	{/snippet}
</AsyncContent>
