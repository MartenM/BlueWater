<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { apiClient } from '#lib/api/client.ts';
	import { ManufacturerForm, breadcrumbs, AsyncContent, resource } from '#lib';
	import type { UpsertManufacturerRequest } from '#lib/api/apiClient.ts';
	import type { PageProps } from './$types';

	let { params }: PageProps = $props();

	const manufacturer = resource(() => apiClient.manufacturersGET(params.id));

	$effect(() => {
		breadcrumbs.set([
			{ label: 'Vloot', href: '/tools/fleet' },
			{ label: 'Fabrikanten', href: '/tools/fleet/manufacturers' },
			{ label: 'Fabrikant bewerken' }
		]);
		return () => breadcrumbs.clear();
	});

	async function handleUpdate(request: UpsertManufacturerRequest) {
		await apiClient.manufacturersPUT(params.id, request);
		goto(resolve('/tools/fleet/manufacturers/[id]', { id: params.id }));
	}
</script>

<h1 class="text-2xl font-bold text-gray-900">Fabrikant bewerken</h1>
<div class="mt-6">
	<AsyncContent resource={manufacturer} errorMessage="Fabrikant kon niet worden geladen.">
		{#snippet children(manufacturer)}
			<ManufacturerForm {manufacturer} submitLabel="Opslaan" onSubmit={handleUpdate} />
		{/snippet}
	</AsyncContent>
</div>
