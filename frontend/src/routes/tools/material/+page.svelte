<script lang="ts">
	import { resolve } from '$app/paths';
	import { page } from '$app/state';
	import {
		PageHeader,
		DataTable,
		HasPermission,
		Pagination,
		AsyncContent,
		resource,
		breadcrumbs
	} from '#lib';
	import { BluePermission } from '#lib/api/apiClient.ts';
	import type { EquipmentDto } from '#lib/api/apiClient.ts';
	import { apiClient } from '#lib/api/client.ts';

	const PAGE_SIZE = 25;
	// Value of ?type= for material that has no type.
	const WITHOUT_TYPE = 'none';

	// Without ?type= the page shows the types to browse; with it, the material of that type.
	const typeParam = $derived(page.url.searchParams.get('type'));

	let search = $state('');
	let appliedSearch = $state('');
	let currentPage = $state(1);

	// Declared before the list resource, so switching type resets these before the list is fetched.
	$effect(() => {
		void typeParam;
		search = '';
		appliedSearch = '';
		currentPage = 1;
	});

	$effect(() => {
		const value = search.trim();
		const timer = setTimeout(() => {
			if (value === appliedSearch) return;
			appliedSearch = value;
			currentPage = 1;
		}, 300);
		return () => clearTimeout(timer);
	});

	const typeOverview = resource(async () => {
		const [types, equipment] = await Promise.all([
			apiClient.typesAll2(),
			apiClient.lookup(undefined)
		]);
		const overview = types.map((t) => ({
			param: t.id,
			name: t.name,
			count: equipment.filter((e) => e.equipmentTypeId === t.id).length
		}));
		const untypedCount = equipment.filter((e) => !e.equipmentTypeId).length;
		if (untypedCount > 0) {
			overview.push({ param: WITHOUT_TYPE, name: 'Zonder type', count: untypedCount });
		}
		return overview;
	});
	const typeName = $derived(typeOverview.data?.find((t) => t.param === typeParam)?.name);

	const showList = $derived(typeParam !== null || appliedSearch !== '');
	const list = resource(async () =>
		showList
			? apiClient.materialGET(
					currentPage,
					PAGE_SIZE,
					appliedSearch || undefined,
					typeParam && typeParam !== WITHOUT_TYPE ? typeParam : undefined,
					typeParam === WITHOUT_TYPE
				)
			: undefined
	);
	const totalPages = $derived(Math.ceil((list.data?.totalCount ?? 0) / PAGE_SIZE));

	$effect(() => {
		if (typeName)
			breadcrumbs.set([{ label: 'Materiaal', href: '/tools/material' }, { label: typeName }]);
		return () => breadcrumbs.clear();
	});
</script>

<PageHeader title={typeName ?? 'Materiaal'}>
	{#snippet actions()}
		<HasPermission permission={BluePermission.MaterialModify}>
			<a
				href={resolve('/tools/material/new')}
				class="text-sm font-medium text-primary-hover hover:underline"
			>
				Nieuw materiaal
			</a>
		</HasPermission>
	{/snippet}
</PageHeader>

<div class="flex items-center justify-between gap-4">
	<input
		type="search"
		placeholder={typeParam ? 'Zoeken binnen dit type...' : 'Zoeken in al het materiaal...'}
		bind:value={search}
		class="w-64 rounded-md border-gray-300 text-sm focus:border-primary focus:ring-primary"
	/>
	<div class="flex gap-4 text-sm text-gray-500">
		<a href={resolve('/tools/material/types')} class="hover:underline">Types</a>
		<a href={resolve('/tools/material/manufacturers')} class="hover:underline">Fabrikanten</a>
	</div>
</div>

{#snippet nameCell(item: EquipmentDto)}
	<a
		href={resolve('/tools/material/[id]', { id: item.id })}
		class="font-medium text-primary hover:underline"
	>
		{item.name}
	</a>
{/snippet}
{#snippet typeCell(item: EquipmentDto)}
	<span class="text-gray-600">{item.equipmentTypeName ?? '—'}</span>
{/snippet}
{#snippet manufacturerCell(item: EquipmentDto)}
	<span class="text-gray-600">{item.manufacturerName ?? '—'}</span>
{/snippet}
{#snippet parentCell(item: EquipmentDto)}
	{#if item.parentEquipmentId}
		<a
			href={resolve('/tools/material/[id]', { id: item.parentEquipmentId })}
			class="text-primary hover:underline"
		>
			{item.parentEquipmentName}
		</a>
	{:else}
		<span class="text-gray-600">—</span>
	{/if}
{/snippet}
{#snippet freelyBookableCell(item: EquipmentDto)}
	{#if item.freelyBookable}
		<span
			class="inline-flex items-center rounded-full bg-green-100 px-2 py-0.5 text-xs font-medium text-green-800"
		>
			Ja
		</span>
	{:else}
		<span class="text-gray-400">Nee</span>
	{/if}
{/snippet}
{#snippet outOfOrderCell(item: EquipmentDto)}
	{#if item.outOfOrder}
		<span
			class="inline-flex items-center rounded-full bg-red-100 px-2 py-0.5 text-xs font-medium text-red-800"
		>
			Ja
		</span>
	{:else}
		<span class="text-gray-400">Nee</span>
	{/if}
{/snippet}

{#if showList}
	<DataTable
		columns={[
			{ header: 'Naam', cell: nameCell },
			...(typeParam ? [] : [{ header: 'Type', cell: typeCell }]),
			{ header: 'Fabrikant', cell: manufacturerCell },
			{ header: 'Gekoppeld aan', cell: parentCell },
			{ header: 'Vrij te boeken', cell: freelyBookableCell },
			{ header: 'Buiten gebruik', cell: outOfOrderCell }
		]}
		items={list.data?.items ?? []}
		loading={list.loading}
		error={list.error ? 'Materiaal kon niet worden geladen.' : undefined}
		emptyMessage="Geen materiaal gevonden."
	/>

	{#if totalPages > 1}
		<div class="mt-4">
			<Pagination page={currentPage} {totalPages} onPageChange={(p) => (currentPage = p)} />
		</div>
	{/if}
{:else}
	<div class="mt-4">
		<AsyncContent resource={typeOverview} errorMessage="Materiaal kon niet worden geladen.">
			{#snippet children(types)}
				<ul class="grid grid-cols-2 gap-4 sm:grid-cols-3 lg:grid-cols-4">
					{#each types as type (type.param)}
						<li>
							<a
								href={resolve(`/tools/material?type=${type.param}`)}
								class="group block rounded-md border border-gray-200 bg-white p-4 shadow-sm hover:border-primary"
							>
								<h2 class="text-sm font-semibold text-gray-900 group-hover:underline">
									{type.name}
								</h2>
								<p class="mt-0.5 text-xs text-gray-500">
									{type.count}
									{type.count === 1 ? 'stuk' : 'stuks'}
								</p>
							</a>
						</li>
					{:else}
						<li class="col-span-full text-sm text-gray-500">Geen materiaal gevonden.</li>
					{/each}
				</ul>
			{/snippet}
		</AsyncContent>
	</div>
{/if}
