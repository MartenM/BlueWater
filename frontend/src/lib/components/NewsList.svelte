<script lang="ts">
	import { ChevronRight } from '@lucide/svelte';
	import { resolve } from '$app/paths';
	import { apiClient } from '#lib/api/client.ts';
	import NewsItemShort from './NewsItemShort.svelte';
	import { resource } from '#lib/resource/resource.svelte.ts';
	import AsyncContent from '#lib/resource/AsyncContent.svelte';

	let { limit = 2 }: { limit?: number } = $props();

	const news = resource(() => apiClient.newsGET(1, limit));
</script>

<section>
	<h2 class="text-lg font-semibold text-gray-900">Nieuws</h2>
	<div class="mt-4">
		<AsyncContent resource={news} errorMessage="Nieuws kon niet worden geladen.">
			{#snippet children({ items, totalCount })}
				<div class="divide-y divide-gray-200 border-t border-gray-200">
					{#each items as item (item.id)}
						<NewsItemShort {item} />
					{/each}
				</div>
				{#if totalCount > limit}
					<a
						href={resolve('/news')}
						class="mt-4 inline-flex items-center gap-1 text-sm font-medium text-primary-hover hover:underline"
					>
						Lees meer nieuws
						<ChevronRight class="size-4" />
					</a>
				{/if}
			{/snippet}
		</AsyncContent>
	</div>
</section>
