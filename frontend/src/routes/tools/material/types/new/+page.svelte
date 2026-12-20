<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { apiClient } from '#lib/api/client.ts';
	import { PageHeader, EquipmentTypeForm, breadcrumbs } from '#lib';
	import type { UpsertEquipmentTypeRequest } from '#lib/api/apiClient.ts';

	$effect(() => {
		breadcrumbs.set([
			{ label: 'Materiaal', href: '/tools/material' },
			{ label: 'Materiaaltypen', href: '/tools/material/types' },
			{ label: 'Nieuw type' }
		]);
		return () => breadcrumbs.clear();
	});

	async function handleCreate(request: UpsertEquipmentTypeRequest) {
		const created = await apiClient.typesPOST2(request);
		goto(resolve('/tools/material/types/[id]', { id: created.id }));
	}
</script>

<PageHeader title="Nieuw materiaaltype" />

<EquipmentTypeForm submitLabel="Aanmaken" onSubmit={handleCreate} />
