<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { apiClient } from '#lib/api/client.ts';
	import { AgendaForm, breadcrumbs, Page } from '#lib';
	import type { UpsertAgendaItemRequest } from '#lib/api/apiClient.ts';

	async function handleCreate(request: UpsertAgendaItemRequest) {
		const result = await apiClient.agendaPOST(request);
		goto(resolve('/agenda/[id]', { id: result.id }));
	}

	$effect(() => {
		breadcrumbs.set([{ label: 'Agenda', href: '/agenda' }, { label: 'Nieuw agendapunt' }]);
		return () => breadcrumbs.clear();
	});
</script>

<Page title="Nieuw agendapunt" width="narrow">
	<AgendaForm submitLabel="Plaatsen" onSubmit={handleCreate} />
</Page>
