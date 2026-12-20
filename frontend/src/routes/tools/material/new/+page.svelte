<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { apiClient } from '#lib/api/client.ts';
	import { PageHeader, EquipmentForm, breadcrumbs } from '#lib';
	import type { UpsertEquipmentRequest } from '#lib/api/apiClient.ts';

	$effect(() => {
		breadcrumbs.set([
			{ label: 'Materiaal', href: '/tools/material' },
			{ label: 'Nieuw materiaal' }
		]);
		return () => breadcrumbs.clear();
	});

	async function handleCreate(request: UpsertEquipmentRequest) {
		const created = await apiClient.materialPOST(request);
		goto(resolve('/tools/material/[id]', { id: created.id }));
	}
</script>

<PageHeader title="Nieuw materiaal" />

<EquipmentForm submitLabel="Aanmaken" onSubmit={handleCreate} />
