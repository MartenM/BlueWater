<script lang="ts">
	import { ArrowRight, CalendarDays, ClipboardPen, Images, Newspaper } from '@lucide/svelte';
	import { FeaturedContentType, type IFeaturedItemDto } from '#lib/api/apiClient.ts';
	import {
		featuredCtaLabels,
		featuredDateLabel,
		featuredImageUrl,
		featuredTypeLabels,
		type FeaturedBlock
	} from '#lib/featured.ts';
	import Carousel from './common/Carousel.svelte';

	let { block }: { block: FeaturedBlock | undefined } = $props();

	const items = $derived(block?.items ?? []);

	const typeIcons = {
		[FeaturedContentType.NewsPost]: Newspaper,
		[FeaturedContentType.AgendaItem]: CalendarDays,
		[FeaturedContentType.PhotoAlbum]: Images,
		[FeaturedContentType.Signup]: ClipboardPen
	};
</script>

{#snippet card(item: IFeaturedItemDto)}
	{@const imageUrl = featuredImageUrl(item.imageUrl)}
	{@const dateLabel = featuredDateLabel(item.type, item.date)}
	{@const TypeIcon = typeIcons[item.type]}
	<!-- eslint-disable svelte/no-navigation-without-resolve -- href is data-driven (from the API), not a static route literal resolve() can check -->
	<a
		href={item.href}
		class="group relative isolate flex aspect-[4/3] flex-col overflow-hidden rounded-md bg-gray-900 shadow-sm transition-shadow duration-300 hover:shadow-xl focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary sm:aspect-video lg:aspect-[4/3]"
	>
		<!-- eslint-enable svelte/no-navigation-without-resolve -->
		{#if imageUrl}
			<img
				src={imageUrl}
				alt=""
				class="absolute inset-0 -z-10 size-full object-cover transition-transform duration-500 ease-out group-hover:scale-105"
			/>
		{:else}
			<div
				class="absolute inset-0 -z-10 bg-gradient-to-br from-primary/40 via-gray-800 to-gray-950"
			></div>
			<TypeIcon
				aria-hidden="true"
				strokeWidth={1.25}
				class="absolute -right-6 -bottom-6 -z-10 size-48 text-white/15 transition-transform duration-500 ease-out group-hover:scale-110"
			/>
		{/if}
		<div
			class="absolute inset-0 -z-10 bg-gradient-to-t from-gray-950/95 via-gray-900/50 to-gray-900/10"
		></div>

		<div class="flex items-start justify-between gap-2 p-5">
			<span
				class="inline-flex items-center gap-1.5 rounded-md bg-primary px-2 py-1 text-xs font-semibold tracking-wide text-primary-content uppercase shadow-sm"
			>
				<TypeIcon aria-hidden="true" class="size-3.5" />
				{featuredTypeLabels[item.type]}
			</span>
			{#if dateLabel}
				<span
					class="inline-flex items-center gap-1.5 rounded-md bg-white/95 px-2 py-1 text-xs font-semibold text-gray-900 shadow-sm"
				>
					<CalendarDays aria-hidden="true" class="size-3.5" />
					{dateLabel}
				</span>
			{/if}
		</div>

		<div class="mt-auto p-5 pr-24">
			<h3 class="line-clamp-2 text-xl font-bold text-white sm:text-2xl lg:text-xl">{item.title}</h3>
			{#if item.summary}
				<p class="mt-2 line-clamp-2 text-sm text-gray-200">{item.summary}</p>
			{/if}
			<span class="mt-4 inline-flex items-center gap-1.5 text-sm font-semibold text-white">
				{featuredCtaLabels[item.type]}
				<ArrowRight
					aria-hidden="true"
					class="size-4 transition-transform duration-300 group-hover:translate-x-1"
				/>
			</span>
		</div>
	</a>
{/snippet}

{#if items.length > 0}
	<section data-testid="featured">
		<h2 class="text-lg font-semibold text-gray-900">Uitgelicht</h2>
		<div class="mt-4">
			{#if items.length === 1}
				{@render card(items[0])}
			{:else}
				<Carousel {items} label="Uitgelicht">
					{#snippet slide(item)}
						{@render card(item)}
					{/snippet}
				</Carousel>
			{/if}
		</div>
	</section>
{/if}
