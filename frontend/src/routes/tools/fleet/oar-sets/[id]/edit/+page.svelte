<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { apiClient } from '#lib/api/client.ts';
	import { OarSetForm, breadcrumbs, AsyncContent, resource } from '#lib';
	import type { UpsertOarSetRequest } from '#lib/api/apiClient.ts';
	import type { PageProps } from './$types';

	let { params }: PageProps = $props();

	const oarSet = resource(() => apiClient.oarSetsGET(params.id));

	$effect(() => {
		breadcrumbs.set([
			{ label: 'Vloot', href: '/tools/fleet' },
			{ label: 'Riemstellen', href: '/tools/fleet/oar-sets' },
			{ label: 'Riemstel bewerken' }
		]);
		return () => breadcrumbs.clear();
	});

	async function handleUpdate(request: UpsertOarSetRequest) {
		await apiClient.oarSetsPUT(params.id, request);
		goto(resolve('/tools/fleet/oar-sets/[id]', { id: params.id }));
	}
</script>

<h1 class="text-2xl font-bold text-gray-900">Riemstel bewerken</h1>
<div class="mt-6">
	<AsyncContent resource={oarSet} errorMessage="Riemstel kon niet worden geladen.">
		{#snippet children(oarSet)}
			<OarSetForm {oarSet} submitLabel="Opslaan" onSubmit={handleUpdate} />
		{/snippet}
	</AsyncContent>
</div>
