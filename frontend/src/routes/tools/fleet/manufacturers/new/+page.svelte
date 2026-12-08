<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { apiClient } from '#lib/api/client.ts';
	import { PageHeader, ManufacturerForm, breadcrumbs } from '#lib';
	import type { UpsertManufacturerRequest } from '#lib/api/apiClient.ts';

	$effect(() => {
		breadcrumbs.set([
			{ label: 'Vloot', href: '/tools/fleet' },
			{ label: 'Fabrikanten', href: '/tools/fleet/manufacturers' },
			{ label: 'Nieuwe fabrikant' }
		]);
		return () => breadcrumbs.clear();
	});

	async function handleCreate(request: UpsertManufacturerRequest) {
		const created = await apiClient.manufacturersPOST(request);
		goto(resolve('/tools/fleet/manufacturers/[id]', { id: created.id }));
	}
</script>

<PageHeader title="Nieuwe fabrikant" />

<ManufacturerForm submitLabel="Aanmaken" onSubmit={handleCreate} />
