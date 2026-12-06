<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { apiClient } from '#lib/api/client.ts';
	import { AgendaForm, AsyncContent, resource, breadcrumbs, Page } from '#lib';
	import type { UpsertAgendaItemRequest } from '#lib/api/apiClient.ts';
	import type { PageProps } from './$types';

	let { params }: PageProps = $props();

	const item = resource(() => apiClient.agendaGET2(params.id));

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
	<AsyncContent resource={item} errorMessage="Agenda kon niet worden geladen.">
		{#snippet children(item)}
			<AgendaForm {item} submitLabel="Opslaan" onSubmit={handleEdit} />
		{/snippet}
	</AsyncContent>
</Page>
