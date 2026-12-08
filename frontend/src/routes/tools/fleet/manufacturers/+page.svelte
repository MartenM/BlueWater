<script lang="ts">
	import { onMount } from 'svelte';
	import { resolve } from '$app/paths';
	import { PageHeader, DataTable, HasPermission, breadcrumbs } from '#lib';
	import { BluePermission } from '#lib/api/apiClient.ts';
	import type { ManufacturerDto } from '#lib/api/apiClient.ts';
	import { apiClient } from '#lib/api/client.ts';

	let items = $state<ManufacturerDto[]>([]);
	let error = $state(false);
	let loading = $state(true);

	$effect(() => {
		breadcrumbs.set([{ label: 'Vloot', href: '/tools/fleet' }, { label: 'Fabrikanten' }]);
		return () => breadcrumbs.clear();
	});

	onMount(async () => {
		try {
			items = await apiClient.manufacturersAll();
		} catch {
			error = true;
		} finally {
			loading = false;
		}
	});
</script>

<PageHeader title="Fabrikanten">
	{#snippet actions()}
		<HasPermission permission={BluePermission.FleetModify}>
			<a
				href={resolve('/tools/fleet/manufacturers/new')}
				class="text-sm font-medium text-primary-hover hover:underline"
			>
				Nieuwe fabrikant
			</a>
		</HasPermission>
	{/snippet}
</PageHeader>

{#snippet nameCell(item: ManufacturerDto)}
	<span class="font-medium text-gray-900">{item.name}</span>
{/snippet}

<DataTable
	columns={[{ header: 'Naam', cell: nameCell }]}
	{items}
	{loading}
	error={error ? 'Fabrikanten konden niet worden geladen.' : undefined}
	emptyMessage="Geen fabrikanten gevonden."
	rowHref={(item) => resolve('/tools/fleet/manufacturers/[id]', { id: item.id })}
/>
