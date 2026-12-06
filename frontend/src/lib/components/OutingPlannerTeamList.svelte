<script lang="ts">
	import { onMount } from 'svelte';
	import { apiClient } from '#lib/api/client.ts';
	import type { OutingHistorySeasonGroupDto } from '#lib/api/apiClient.ts';
	import Spinner from './Spinner.svelte';

	let { basePath = '/tools/outing-planner' }: { basePath?: string } = $props();

	let history = $state<OutingHistorySeasonGroupDto[]>([]);
	let error = $state(false);
	let loading = $state(true);

	onMount(async () => {
		try {
			history = await apiClient.instanceHistory();
			error = false;
		} catch {
			error = true;
		} finally {
			loading = false;
		}
	});
</script>

<!-- eslint-disable svelte/no-navigation-without-resolve -- basePath is data-driven, not a static route literal resolve() can check -->
<h2 class="text-lg font-semibold text-gray-900">Mijn teams</h2>

{#if loading}
	<Spinner />
{:else if error}
	<p class="mt-2 text-sm text-gray-600">Teams konden niet worden geladen.</p>
{:else if history.length === 0}
	<p class="mt-2 text-sm text-gray-500">Geen teams gevonden.</p>
{:else}
	<div class="mt-4 space-y-6">
		{#each history as season (season.seasonId)}
			<div>
				<h3 class="text-sm font-semibold text-gray-500">{season.seasonName}</h3>
				<ul class="mt-2 divide-y divide-gray-200 rounded-md border border-gray-200">
					{#each season.instances as instance (instance.id)}
						<li>
							<a
								href="{basePath}/instance/{instance.id}"
								class="block px-3 py-2 text-sm text-primary-hover hover:bg-gray-50 hover:underline"
							>
								{instance.name}
							</a>
						</li>
					{/each}
				</ul>
			</div>
		{/each}
	</div>
{/if}
