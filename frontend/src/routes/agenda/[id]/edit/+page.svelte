<script lang="ts">
	import { onMount } from 'svelte';
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { apiClient } from '$lib/api/client';
	import { AgendaForm, breadcrumbs, Page } from '$lib';
	import type { AgendaItemDto, UpsertAgendaItemRequest } from '$lib/api/apiClient';
	import type { PageProps } from './$types';

	let { params }: PageProps = $props();

	let item = $state<AgendaItemDto | null>(null);
	let error = $state(false);

	onMount(async () => {
		try {
			item = await apiClient.agendaGET2(params.id);
		} catch {
			error = true;
		}
	});

	async function handleEdit(request: UpsertAgendaItemRequest) {
		await apiClient.agendaPUT(params.id, request);
		goto(resolve('/agenda/[id]', { id: params.id }));
	}

	$effect(() => {
		breadcrumbs.set([{ label: 'Agenda', href: '/agenda' }, { label: 'Agendapunt bewerken' }]);
		return () => breadcrumbs.clear();
	});
</script>

<Page title="Agendapunt bewerken" width="narrow">
	{#if error}
		<p class="text-sm text-gray-600">Agenda kon niet worden geladen.</p>
	{:else if item}
		<AgendaForm {item} submitLabel="Opslaan" onSubmit={handleEdit} />
	{/if}
</Page>
