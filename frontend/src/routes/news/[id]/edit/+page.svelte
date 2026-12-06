<script lang="ts">
	import { onMount } from 'svelte';
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { apiClient } from '$lib/api/client';
	import { NewsForm, breadcrumbs, Page } from '$lib';
	import type { NewsPostDto, UpsertNewsPostRequest } from '$lib/api/apiClient';
	import type { PageProps } from './$types';

	let { params }: PageProps = $props();

	let post = $state<NewsPostDto | null>(null);
	let error = $state(false);

	onMount(async () => {
		try {
			post = await apiClient.newsGET2(params.id);
		} catch {
			error = true;
		}
	});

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
	{#if error}
		<p class="text-sm text-gray-600">Nieuws kon niet worden geladen.</p>
	{:else if post}
		<NewsForm {post} submitLabel="Opslaan" onSubmit={handleEdit} />
	{/if}
</Page>
