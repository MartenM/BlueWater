<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { apiClient } from '#lib/api/client.ts';
	import { PageHeader, EquipmentForm, AsyncContent, resource, breadcrumbs } from '#lib';
	import type { UpsertEquipmentRequest } from '#lib/api/apiClient.ts';
	import type { PageProps } from './$types';

	let { params }: PageProps = $props();

	const equipment = resource(() => apiClient.materialGET2(params.id));

	$effect(() => {
		breadcrumbs.set([
			{ label: 'Materiaal', href: '/tools/material' },
			{ label: 'Materiaal bewerken' }
		]);
		return () => breadcrumbs.clear();
	});

	async function handleUpdate(request: UpsertEquipmentRequest) {
		await apiClient.materialPUT(params.id, request);
		goto(resolve('/tools/material/[id]', { id: params.id }));
	}
</script>

<PageHeader title="Materiaal bewerken" />

<AsyncContent resource={equipment} errorMessage="Materiaal kon niet worden geladen.">
	{#snippet children(equipment)}
		<EquipmentForm {equipment} submitLabel="Opslaan" onSubmit={handleUpdate} />
	{/snippet}
</AsyncContent>
