<script lang="ts">
	import { resolve } from '$app/paths';
	import { goto } from '$app/navigation';
	import { AsyncContent, resource, breadcrumbs, OutingForm } from '#lib';
	import type { UpsertOutingRequest } from '#lib/api/apiClient.ts';
	import { apiClient } from '#lib/api/client.ts';
	import type { PageProps } from './$types';

	let { params }: PageProps = $props();

	const outingResource = resource(async () => {
		const outing = await apiClient.outingsGET(params.id);
		if (outing.confirmed) {
			goto(resolve('/tools/outing-planner/[id]', { id: params.id }));
		}
		return outing;
	});

	$effect(() => {
		const outing = outingResource.data;
		if (outing) {
			breadcrumbs.set([
				{ label: 'Outing Planner', href: '/tools/outing-planner' },
				{
					label: outing.outingDate.toLocaleDateString('nl-NL'),
					href: `/tools/outing-planner/${params.id}`
				},
				{ label: 'Bewerken' }
			]);
		}
		return () => breadcrumbs.clear();
	});

	async function handleSubmit(request: UpsertOutingRequest) {
		await apiClient.outingsPUT(params.id, request);
		goto(resolve('/tools/outing-planner/[id]', { id: params.id }));
	}
</script>

<AsyncContent resource={outingResource} errorMessage="Outing kon niet worden geladen.">
	{#snippet children(outing)}
		<h1 class="text-2xl font-bold text-gray-900">Outing bewerken</h1>

		<div class="mt-6">
			<OutingForm {outing} submitLabel="Opslaan" onSubmit={handleSubmit} />
		</div>
	{/snippet}
</AsyncContent>
