<script lang="ts">
	import { untrack } from 'svelte';
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { apiClient } from '#lib/api/client.ts';
	import { HasPermission, NewsItemShort, Pagination, Page } from '#lib';
	import { BluePermission } from '#lib/api/apiClient.ts';
	import type { PageProps } from './$types';

	const NEWS_PAGE_SIZE = 5;

	let { data }: PageProps = $props();

	let currentPage = $state(untrack(() => data.page));
	let items = $state(untrack(() => data.items));
	let totalCount = $state(untrack(() => data.totalCount));
	let error = $state(untrack(() => data.error));

	const totalPages = $derived(Math.max(1, Math.ceil(totalCount / NEWS_PAGE_SIZE)));

	function handlePageChange(next: number) {
		currentPage = next;
		// eslint-disable-next-line svelte/no-navigation-without-resolve -- query string on the current route, not a literal resolve() can check
		void goto(`?page=${next}`, { shallow: true });
		apiClient
			.newsGET(next, NEWS_PAGE_SIZE)
			.then((result) => {
				items = result.items;
				totalCount = result.totalCount;
				error = false;
			})
			.catch(() => {
				error = true;
			});
	}
</script>

<Page title="Nieuws">
	{#snippet actions()}
		<HasPermission permission={BluePermission.NewsModify}>
			<a href={resolve('/news/new')} class="text-sm font-medium text-primary-hover hover:underline">
				Nieuw bericht
			</a>
		</HasPermission>
	{/snippet}
	{#if error}
		<p class="text-sm text-gray-600">Nieuws kon niet worden geladen.</p>
	{:else}
		<div class="divide-y divide-gray-200 border-t border-gray-200">
			{#each items as item (item.id)}
				<NewsItemShort {item} />
			{/each}
		</div>
		<Pagination page={currentPage} {totalPages} onPageChange={handlePageChange} />
	{/if}
</Page>
