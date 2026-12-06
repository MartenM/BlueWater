<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { apiClient } from '#lib/api/client.ts';
	import { EquipmentTypeForm, breadcrumbs, AsyncContent, resource } from '#lib';
	import type { UpsertEquipmentTypeRequest } from '#lib/api/apiClient.ts';
	import type { PageProps } from './$types';

	let { params }: PageProps = $props();

	const equipmentType = resource(() => apiClient.typesGET2(params.id));

	$effect(() => {
		breadcrumbs.set([
			{ label: 'Vloot', href: '/tools/fleet' },
			{ label: 'Materiaaltypen', href: '/tools/fleet/types' },
			{ label: 'Type bewerken' }
		]);
		return () => breadcrumbs.clear();
	});

	async function handleUpdate(request: UpsertEquipmentTypeRequest) {
		await apiClient.typesPUT2(params.id, request);
		goto(resolve('/tools/fleet/types/[id]', { id: params.id }));
	}
</script>

<h1 class="text-2xl font-bold text-gray-900">Materiaaltype bewerken</h1>
<div class="mt-6">
	<AsyncContent resource={equipmentType} errorMessage="Materiaaltype kon niet worden geladen.">
		{#snippet children(equipmentType)}
			<EquipmentTypeForm {equipmentType} submitLabel="Opslaan" onSubmit={handleUpdate} />
		{/snippet}
	</AsyncContent>
</div>
