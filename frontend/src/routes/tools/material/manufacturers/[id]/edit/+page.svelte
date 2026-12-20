<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { apiClient } from '#lib/api/client.ts';
	import { PageHeader, ManufacturerForm, breadcrumbs, AsyncContent, resource } from '#lib';
	import type { UpsertManufacturerRequest } from '#lib/api/apiClient.ts';
	import type { PageProps } from './$types';

	let { params }: PageProps = $props();

	const manufacturer = resource(() => apiClient.manufacturersGET(params.id));

	$effect(() => {
		breadcrumbs.set([
			{ label: 'Materiaal', href: '/tools/material' },
			{ label: 'Fabrikanten', href: '/tools/material/manufacturers' },
			{ label: 'Fabrikant bewerken' }
		]);
		return () => breadcrumbs.clear();
	});

	async function handleUpdate(request: UpsertManufacturerRequest) {
		await apiClient.manufacturersPUT(params.id, request);
		goto(resolve('/tools/material/manufacturers/[id]', { id: params.id }));
	}
</script>

<PageHeader title="Fabrikant bewerken" />

<AsyncContent resource={manufacturer} errorMessage="Fabrikant kon niet worden geladen.">
	{#snippet children(manufacturer)}
		<ManufacturerForm {manufacturer} submitLabel="Opslaan" onSubmit={handleUpdate} />
	{/snippet}
</AsyncContent>
