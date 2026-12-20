<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { apiClient } from '#lib/api/client.ts';
	import { PageHeader, ManufacturerForm, breadcrumbs } from '#lib';
	import type { UpsertManufacturerRequest } from '#lib/api/apiClient.ts';

	$effect(() => {
		breadcrumbs.set([
			{ label: 'Materiaal', href: '/tools/material' },
			{ label: 'Fabrikanten', href: '/tools/material/manufacturers' },
			{ label: 'Nieuwe fabrikant' }
		]);
		return () => breadcrumbs.clear();
	});

	async function handleCreate(request: UpsertManufacturerRequest) {
		const created = await apiClient.manufacturersPOST(request);
		goto(resolve('/tools/material/manufacturers/[id]', { id: created.id }));
	}
</script>

<PageHeader title="Nieuwe fabrikant" />

<ManufacturerForm submitLabel="Aanmaken" onSubmit={handleCreate} />
