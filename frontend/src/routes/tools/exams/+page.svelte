<script lang="ts">
	import { resolve } from '$app/paths';
	import { HasPermission, AsyncContent, resource } from '#lib';
	import { BluePermission } from '#lib/api/apiClient.ts';
	import { apiClient } from '#lib/api/client.ts';

	const examTypes = resource(() => apiClient.typesAll());
</script>

<div class="flex items-center justify-between">
	<h1 class="text-2xl font-bold text-gray-900">Examentypes</h1>
	<HasPermission permission={BluePermission.ExamsModify}>
		<a
			href={resolve('/tools/exams/new')}
			class="text-sm font-medium text-primary-hover hover:underline"
		>
			Nieuw examentype
		</a>
	</HasPermission>
</div>

<div class="mt-4">
	<AsyncContent resource={examTypes} errorMessage="Examentypes konden niet worden geladen.">
		{#snippet children(items)}
			<div class="mt-2 divide-y divide-gray-200 border-t border-gray-200">
				{#each items as item (item.id)}
					<a
						href={resolve('/tools/exams/[id]', { id: item.id })}
						class="flex items-center justify-between py-3 hover:bg-gray-50"
					>
						<div>
							<p class="font-medium text-gray-900">{item.name}</p>
							{#if item.description}
								<p class="text-sm text-gray-500">{item.description}</p>
							{/if}
						</div>
					</a>
				{:else}
					<p class="py-6 text-sm text-gray-500">Geen examentypes gevonden.</p>
				{/each}
			</div>
		{/snippet}
	</AsyncContent>
</div>
