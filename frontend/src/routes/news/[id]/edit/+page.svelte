<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { apiClient } from '#lib/api/client.ts';
	import { NewsForm, AsyncContent, resource, breadcrumbs, Page } from '#lib';
	import type { UpsertNewsPostRequest } from '#lib/api/apiClient.ts';
	import type { PageProps } from './$types';

	let { params }: PageProps = $props();

	const post = resource(() => apiClient.newsGET2(params.id));

	async function handleEdit(request: UpsertNewsPostRequest) {
		await apiClient.newsPUT(params.id, request);
		goto(resolve('/news/[id]', { id: params.id }));
	}

	$effect(() => {
		breadcrumbs.set([{ label: 'Nieuws', href: '/news' }, { label: 'Bericht bewerken' }]);
		return () => breadcrumbs.clear();
	});
</script>

<Page title="Bericht bewerken" width="narrow">
	<AsyncContent resource={post} errorMessage="Nieuws kon niet worden geladen.">
		{#snippet children(post)}
			<NewsForm {post} submitLabel="Opslaan" onSubmit={handleEdit} />
		{/snippet}
	</AsyncContent>
</Page>
