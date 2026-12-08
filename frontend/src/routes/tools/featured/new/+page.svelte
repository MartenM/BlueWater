<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { breadcrumbs } from '#lib';
	import type { UpsertFeaturedPinRequest } from '#lib/api/apiClient.ts';
	import { apiClient } from '#lib/api/client.ts';
	import FeaturedPinForm from '#lib/components/FeaturedPinForm.svelte';

	$effect(() => {
		breadcrumbs.set([{ label: 'Uitgelicht', href: '/tools/featured' }, { label: 'Nieuw' }]);
		return () => breadcrumbs.clear();
	});

	async function handleCreate(request: UpsertFeaturedPinRequest) {
		const created = await apiClient.createFeaturedPin(request);
		goto(resolve('/tools/featured/[id]', { id: created.id }));
	}
</script>

<div class="max-w-2xl">
	<h1 class="text-2xl font-bold text-gray-900">Nieuw uitgelicht item</h1>
	<div class="mt-6">
		<FeaturedPinForm submitLabel="Aanmaken" onSubmit={handleCreate} />
	</div>
</div>
