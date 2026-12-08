<script lang="ts">
	import { resolve } from '$app/paths';
	import { DataTable, breadcrumbs, resource } from '#lib';
	import { FeaturedPinStatus } from '#lib/api/apiClient.ts';
	import type { FeaturedPinDto } from '#lib/api/apiClient.ts';
	import { apiClient } from '#lib/api/client.ts';
	import { featuredStatusLabels, featuredTypeLabels } from '#lib/featured.ts';

	const pins = resource(() => apiClient.listFeaturedPins());

	$effect(() => {
		breadcrumbs.set([{ label: 'Uitgelicht' }]);
		return () => breadcrumbs.clear();
	});

	const statusBadge: Record<FeaturedPinStatus, string> = {
		[FeaturedPinStatus.Scheduled]: 'bg-blue-100 text-blue-800',
		[FeaturedPinStatus.Active]: 'bg-green-100 text-green-800',
		[FeaturedPinStatus.Expired]: 'bg-gray-100 text-gray-600'
	};

	const dateTimeFormatter = new Intl.DateTimeFormat('nl-NL', {
		day: 'numeric',
		month: 'short',
		year: 'numeric',
		hour: '2-digit',
		minute: '2-digit'
	});

	function period(pin: FeaturedPinDto): string {
		const from = pin.startsAt ? dateTimeFormatter.format(pin.startsAt) : 'direct';
		const until = pin.expiresAt ? dateTimeFormatter.format(pin.expiresAt) : 'geen einde';
		return `${from} – ${until}`;
	}
</script>

<div class="flex items-center justify-between">
	<h1 class="text-2xl font-bold text-gray-900">Uitgelicht</h1>
	<a
		href={resolve('/tools/featured/new')}
		class="text-sm font-medium text-primary-hover hover:underline"
	>
		Nieuw item
	</a>
</div>
<p class="mt-2 max-w-2xl text-sm text-gray-600">
	Vastgezette items verschijnen in het blok "Uitgelicht" op de homepage. Zonder actief item toont
	het blok automatisch een carrousel met de nieuwste fotoalbums, inschrijvingen en activiteiten.
</p>

{#snippet titleCell(pin: FeaturedPinDto)}
	{#if pin.contentTitle}
		<span class="font-medium text-gray-900">{pin.contentTitle}</span>
	{:else}
		<span class="font-medium text-red-700">Inhoud verwijderd</span>
	{/if}
{/snippet}

{#snippet typeCell(pin: FeaturedPinDto)}
	{featuredTypeLabels[pin.contentType]}
{/snippet}

{#snippet periodCell(pin: FeaturedPinDto)}
	<span class="text-gray-600">{period(pin)}</span>
{/snippet}

{#snippet orderCell(pin: FeaturedPinDto)}
	{pin.sortOrder}
{/snippet}

{#snippet statusCell(pin: FeaturedPinDto)}
	<span class="rounded px-1.5 py-0.5 text-xs {statusBadge[pin.status]}">
		{featuredStatusLabels[pin.status]}
	</span>
{/snippet}

<DataTable
	columns={[
		{ header: 'Titel', cell: titleCell },
		{ header: 'Soort', cell: typeCell },
		{ header: 'Periode', cell: periodCell },
		{ header: 'Volgorde', cell: orderCell },
		{ header: 'Status', cell: statusCell }
	]}
	items={pins.data ?? []}
	loading={pins.loading}
	error={pins.error ? 'Uitgelichte items konden niet worden geladen.' : undefined}
	emptyMessage="Er zijn geen vastgezette items. De homepage toont de nieuwste items."
	rowHref={(pin) => resolve('/tools/featured/[id]', { id: pin.id })}
/>
