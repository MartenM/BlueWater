<script lang="ts">
	import { onMount } from 'svelte';
	import { resolve } from '$app/paths';
	import { goto } from '$app/navigation';
	import { PageHeader, breadcrumbs } from '#lib';
	import { OutingForm } from '#lib';
	import type { UpsertOutingRequest } from '#lib/api/apiClient.ts';
	import { apiClient } from '#lib/api/client.ts';

	onMount(() => {
		breadcrumbs.set([
			{ label: 'Outing Planner', href: '/tools/outing-planner' },
			{ label: 'Nieuwe outing' }
		]);
		return () => breadcrumbs.clear();
	});

	async function handleSubmit(request: UpsertOutingRequest) {
		const created = await apiClient.outingsPOST(request);
		goto(resolve('/tools/outing-planner/[id]', { id: created.id }));
	}
</script>

<PageHeader title="Nieuwe outing" />

<OutingForm submitLabel="Aanmaken" onSubmit={handleSubmit} />
