<script lang="ts">
	import { resolve } from '$app/paths';
	import { goto } from '$app/navigation';
	import {
		PageHeader,
		HasPermission,
		ConfirmDialog,
		Button,
		AsyncContent,
		resource,
		breadcrumbs
	} from '#lib';
	import { BluePermission } from '#lib/api/apiClient.ts';
	import { apiClient } from '#lib/api/client.ts';
	import type { PageProps } from './$types';

	let { params }: PageProps = $props();

	const equipmentResource = resource(() => apiClient.materialGET2(params.id));
	let deleteDialog = $state<HTMLDialogElement>();

	$effect(() => {
		const equipment = equipmentResource.data;
		if (equipment) {
			breadcrumbs.set([
				{ label: 'Materiaal', href: '/tools/material' },
				{
					label: equipment.equipmentTypeName ?? 'Zonder type',
					href: `/tools/material?type=${equipment.equipmentTypeId ?? 'none'}`
				},
				{ label: equipment.name }
			]);
		}
		return () => breadcrumbs.clear();
	});

	async function handleDelete() {
		await apiClient.materialDELETE(params.id);
		goto(resolve('/tools/material'));
	}
</script>

<AsyncContent resource={equipmentResource} errorMessage="Materiaal kon niet worden geladen.">
	{#snippet children(equipment)}
		<PageHeader title={equipment.name}>
			{#snippet actions()}
				<HasPermission permission={BluePermission.MaterialModify}>
					<div class="flex gap-3">
						<Button
							href={resolve('/tools/material/[id]/edit', { id: params.id })}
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
			{#if equipment.description}
				<div class="sm:col-span-2">
					<dt class="text-sm font-medium text-gray-500">Omschrijving</dt>
					<dd class="mt-1 text-sm text-gray-900">{equipment.description}</dd>
				</div>
			{/if}
			<div>
				<dt class="text-sm font-medium text-gray-500">Type</dt>
				<dd class="mt-1 text-sm text-gray-900">{equipment.equipmentTypeName ?? '—'}</dd>
			</div>
			<div>
				<dt class="text-sm font-medium text-gray-500">Fabrikant</dt>
				<dd class="mt-1 text-sm text-gray-900">{equipment.manufacturerName ?? '—'}</dd>
			</div>
			<div>
				<dt class="text-sm font-medium text-gray-500">Gekoppeld aan</dt>
				<dd class="mt-1 text-sm text-gray-900">
					{#if equipment.parentEquipmentId}
						<a
							href={resolve('/tools/material/[id]', { id: equipment.parentEquipmentId })}
							class="text-primary hover:underline"
						>
							{equipment.parentEquipmentName}
						</a>
					{:else}
						—
					{/if}
				</dd>
			</div>
			<div>
				<dt class="text-sm font-medium text-gray-500">Vrij te boeken</dt>
				<dd class="mt-1 text-sm text-gray-900">{equipment.freelyBookable ? 'Ja' : 'Nee'}</dd>
			</div>
			<div>
				<dt class="text-sm font-medium text-gray-500">Buiten gebruik</dt>
				<dd class="mt-1 text-sm text-gray-900">{equipment.outOfOrder ? 'Ja' : 'Nee'}</dd>
			</div>
			{#if equipment.rowersWeight}
				<div>
					<dt class="text-sm font-medium text-gray-500">Gewicht roeiers (kg)</dt>
					<dd class="mt-1 text-sm text-gray-900">{equipment.rowersWeight}</dd>
				</div>
			{/if}
			{#if equipment.rowersWeightMax}
				<div>
					<dt class="text-sm font-medium text-gray-500">Max. gewicht roeiers (kg)</dt>
					<dd class="mt-1 text-sm text-gray-900">{equipment.rowersWeightMax}</dd>
				</div>
			{/if}
			{#if equipment.dateBuild}
				<div>
					<dt class="text-sm font-medium text-gray-500">Bouwjaar</dt>
					<dd class="mt-1 text-sm text-gray-900">{equipment.dateBuild}</dd>
				</div>
			{/if}
			{#if equipment.dateBought}
				<div>
					<dt class="text-sm font-medium text-gray-500">Aanschafdatum</dt>
					<dd class="mt-1 text-sm text-gray-900">{equipment.dateBought}</dd>
				</div>
			{/if}
			{#if equipment.dateSold}
				<div>
					<dt class="text-sm font-medium text-gray-500">Verkoopdatum</dt>
					<dd class="mt-1 text-sm text-gray-900">{equipment.dateSold}</dd>
				</div>
			{/if}
			{#if equipment.children.length > 0}
				<div class="sm:col-span-2">
					<dt class="text-sm font-medium text-gray-500">Gekoppeld materiaal</dt>
					<dd class="mt-1 text-sm text-gray-900">
						<ul class="flex flex-col gap-1">
							{#each equipment.children as child (child.id)}
								<li>
									<a
										href={resolve('/tools/material/[id]', { id: child.id })}
										class="text-primary hover:underline"
									>
										{child.name}
									</a>
									{#if child.equipmentTypeName}
										<span class="text-gray-500">({child.equipmentTypeName})</span>
									{/if}
								</li>
							{/each}
						</ul>
					</dd>
				</div>
			{/if}
		</dl>

		<ConfirmDialog
			bind:dialog={deleteDialog}
			message="Weet je zeker dat je '{equipment.name}' wil verwijderen?"
			confirmLabel="Verwijderen"
			onConfirm={handleDelete}
		/>
	{/snippet}
</AsyncContent>
