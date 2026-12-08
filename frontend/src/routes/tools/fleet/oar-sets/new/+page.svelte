<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { apiClient } from '#lib/api/client.ts';
	import { PageHeader, OarSetForm, breadcrumbs } from '#lib';
	import type { UpsertOarSetRequest } from '#lib/api/apiClient.ts';

	$effect(() => {
		breadcrumbs.set([
			{ label: 'Vloot', href: '/tools/fleet' },
			{ label: 'Riemstellen', href: '/tools/fleet/oar-sets' },
			{ label: 'Nieuw riemstel' }
		]);
		return () => breadcrumbs.clear();
	});

	async function handleCreate(request: UpsertOarSetRequest) {
		const created = await apiClient.oarSetsPOST(request);
		goto(resolve('/tools/fleet/oar-sets/[id]', { id: created.id }));
	}
</script>

<PageHeader title="Nieuw riemstel" />

<OarSetForm submitLabel="Aanmaken" onSubmit={handleCreate} />
