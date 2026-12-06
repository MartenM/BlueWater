<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { apiClient } from '#lib/api/client.ts';
	import { EquipmentForm, AsyncContent, resource, breadcrumbs } from '#lib';
	import type { UpsertEquipmentRequest } from '#lib/api/apiClient.ts';
	import type { PageProps } from './$types';

	let { params }: PageProps = $props();

	const equipment = resource(() => apiClient.fleetGET2(params.id));

	$effect(() => {
		breadcrumbs.set([{ label: 'Vloot', href: '/tools/fleet' }, { label: 'Materiaal bewerken' }]);
		return () => breadcrumbs.clear();
	});

	async function handleUpdate(request: UpsertEquipmentRequest) {
		await apiClient.fleetPUT(params.id, request);
		goto(resolve('/tools/fleet/[id]', { id: params.id }));
	}
</script>

<h1 class="text-2xl font-bold text-gray-900">Materiaal bewerken</h1>
<div class="mt-6">
	<AsyncContent resource={equipment} errorMessage="Materiaal kon niet worden geladen.">
		{#snippet children(equipment)}
			<EquipmentForm {equipment} submitLabel="Opslaan" onSubmit={handleUpdate} />
		{/snippet}
	</AsyncContent>
</div>
