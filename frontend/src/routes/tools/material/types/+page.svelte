<script lang="ts">
	import { onMount } from 'svelte';
	import { resolve } from '$app/paths';
	import { PageHeader, DataTable, HasPermission, breadcrumbs } from '#lib';
	import { BluePermission } from '#lib/api/apiClient.ts';
	import type { EquipmentTypeDto } from '#lib/api/apiClient.ts';
	import { apiClient } from '#lib/api/client.ts';

	let items = $state<EquipmentTypeDto[]>([]);
	let error = $state(false);
	let loading = $state(true);

	$effect(() => {
		breadcrumbs.set([{ label: 'Materiaal', href: '/tools/material' }, { label: 'Materiaaltypen' }]);
		return () => breadcrumbs.clear();
	});

	onMount(async () => {
		try {
			items = await apiClient.typesAll2();
		} catch {
			error = true;
		} finally {
			loading = false;
		}
	});
</script>

<PageHeader title="Materiaaltypen">
	{#snippet actions()}
		<HasPermission permission={BluePermission.MaterialModify}>
			<a
				href={resolve('/tools/material/types/new')}
				class="text-sm font-medium text-primary-hover hover:underline"
			>
				Nieuw type
			</a>
		</HasPermission>
	{/snippet}
</PageHeader>

{#snippet nameCell(item: EquipmentTypeDto)}
	<span class="font-medium text-gray-900">{item.name}</span>
{/snippet}
{#snippet codeCell(item: EquipmentTypeDto)}
	<span class="text-gray-600">{item.code}</span>
{/snippet}
{#snippet rowersCell(item: EquipmentTypeDto)}
	<span class="text-gray-600">{item.rowersCount}</span>
{/snippet}
{#snippet scullCell(item: EquipmentTypeDto)}
	{#if item.scull}
		<span
			class="inline-flex items-center rounded-full bg-blue-100 px-2 py-0.5 text-xs font-medium text-blue-800"
		>
			Ja
		</span>
	{:else}
		<span class="text-gray-400">Nee</span>
	{/if}
{/snippet}
{#snippet coxedCell(item: EquipmentTypeDto)}
	{#if item.coxed}
		<span
			class="inline-flex items-center rounded-full bg-blue-100 px-2 py-0.5 text-xs font-medium text-blue-800"
		>
			Ja
		</span>
	{:else}
		<span class="text-gray-400">Nee</span>
	{/if}
{/snippet}
{#snippet materialPlannerCell(item: EquipmentTypeDto)}
	{#if item.showInMaterialPlanner}
		<span
			class="inline-flex items-center rounded-full bg-green-100 px-2 py-0.5 text-xs font-medium text-green-800"
		>
			Ja
		</span>
	{:else}
		<span class="text-gray-400">Nee</span>
	{/if}
{/snippet}
{#snippet outingPlannerCell(item: EquipmentTypeDto)}
	{#if item.showInOutingPlanner}
		<span
			class="inline-flex items-center rounded-full bg-green-100 px-2 py-0.5 text-xs font-medium text-green-800"
		>
			Ja
		</span>
	{:else}
		<span class="text-gray-400">Nee</span>
	{/if}
{/snippet}

<DataTable
	columns={[
		{ header: 'Naam', cell: nameCell },
		{ header: 'Code', cell: codeCell },
		{ header: 'Roeiers', cell: rowersCell },
		{ header: 'Scull', cell: scullCell },
		{ header: 'Stuurman', cell: coxedCell },
		{ header: 'Materiaalplanner', cell: materialPlannerCell },
		{ header: 'Outing Planner', cell: outingPlannerCell }
	]}
	{items}
	{loading}
	error={error ? 'Materiaaltypen konden niet worden geladen.' : undefined}
	emptyMessage="Geen materiaaltypen gevonden."
	rowHref={(item) => resolve('/tools/material/types/[id]', { id: item.id })}
/>
