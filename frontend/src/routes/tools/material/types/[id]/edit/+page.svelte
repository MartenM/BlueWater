<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { apiClient } from '#lib/api/client.ts';
	import { PageHeader, EquipmentTypeForm, breadcrumbs, AsyncContent, resource } from '#lib';
	import type { UpsertEquipmentTypeRequest } from '#lib/api/apiClient.ts';
	import type { PageProps } from './$types';

	let { params }: PageProps = $props();

	const equipmentType = resource(() => apiClient.typesGET2(params.id));

	$effect(() => {
		breadcrumbs.set([
			{ label: 'Materiaal', href: '/tools/material' },
			{ label: 'Materiaaltypen', href: '/tools/material/types' },
			{ label: 'Type bewerken' }
		]);
		return () => breadcrumbs.clear();
	});

	async function handleUpdate(request: UpsertEquipmentTypeRequest) {
		await apiClient.typesPUT2(params.id, request);
		goto(resolve('/tools/material/types/[id]', { id: params.id }));
	}
</script>

<PageHeader title="Materiaaltype bewerken" />

<AsyncContent resource={equipmentType} errorMessage="Materiaaltype kon niet worden geladen.">
	{#snippet children(equipmentType)}
		<EquipmentTypeForm {equipmentType} submitLabel="Opslaan" onSubmit={handleUpdate} />
	{/snippet}
</AsyncContent>
