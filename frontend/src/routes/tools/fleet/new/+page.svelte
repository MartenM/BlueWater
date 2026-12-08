<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { apiClient } from '#lib/api/client.ts';
	import { PageHeader, EquipmentForm, breadcrumbs } from '#lib';
	import type { UpsertEquipmentRequest } from '#lib/api/apiClient.ts';

	$effect(() => {
		breadcrumbs.set([{ label: 'Vloot', href: '/tools/fleet' }, { label: 'Nieuw materiaal' }]);
		return () => breadcrumbs.clear();
	});

	async function handleCreate(request: UpsertEquipmentRequest) {
		const created = await apiClient.fleetPOST(request);
		goto(resolve('/tools/fleet/[id]', { id: created.id }));
	}
</script>

<PageHeader title="Nieuw materiaal" />

<EquipmentForm submitLabel="Aanmaken" onSubmit={handleCreate} />
