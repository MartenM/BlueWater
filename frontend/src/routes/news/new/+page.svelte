<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { apiClient } from '#lib/api/client.ts';
	import { NewsForm, breadcrumbs, Page } from '#lib';
	import type { UpsertNewsPostRequest } from '#lib/api/apiClient.ts';

	async function handleCreate(request: UpsertNewsPostRequest) {
		const result = await apiClient.newsPOST(request);
		goto(resolve('/news/[id]', { id: result.id }));
	}

	$effect(() => {
		breadcrumbs.set([{ label: 'Nieuws', href: '/news' }, { label: 'Nieuw bericht' }]);
		return () => breadcrumbs.clear();
	});
</script>

<Page title="Nieuw bericht" width="narrow">
	<NewsForm submitLabel="Plaatsen" onSubmit={handleCreate} />
</Page>
