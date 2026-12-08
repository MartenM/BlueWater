<!--
@component
A horizontal, scroll-snapping carousel with prev/next buttons (overlaid on the slide's bottom-right
corner, so leave that space free) and dots. Auto-advances every
`interval` ms, pauses while hovered or focused, and never auto-advances when the visitor prefers
reduced motion.

```svelte
<Carousel items={slides} label="Uitgelicht">
	{#snippet slide(item)}<Card {item} />{/snippet}
</Carousel>
```
-->
<script lang="ts" generics="T">
	import { ChevronLeft, ChevronRight } from '@lucide/svelte';
	import type { Snippet } from 'svelte';

	let {
		items,
		label,
		interval = 6000,
		slide
	}: {
		items: T[];
		/** Accessible name for the carousel region. */
		label: string;
		interval?: number;
		slide: Snippet<[T, number]>;
	} = $props();

	let track = $state<HTMLDivElement>();
	let current = $state(0);
	let paused = $state(false);

	function goTo(index: number) {
		if (!track || items.length === 0) return;
		const next = (index + items.length) % items.length;
		track.scrollTo({ left: next * track.clientWidth, behavior: 'smooth' });
		current = next;
	}

	function handleScroll() {
		if (!track || track.clientWidth === 0) return;
		current = Math.round(track.scrollLeft / track.clientWidth);
	}

	$effect(() => {
		if (paused || items.length < 2) return;
		if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) return;
		const timer = setInterval(() => goTo(current + 1), interval);
		return () => clearInterval(timer);
	});
</script>

<div
	role="region"
	aria-roledescription="carousel"
	aria-label={label}
	class="group/carousel contain-inline-size"
	onmouseenter={() => (paused = true)}
	onmouseleave={() => (paused = false)}
	onfocusin={() => (paused = true)}
	onfocusout={() => (paused = false)}
>
	<div class="relative">
		<div
			bind:this={track}
			onscroll={handleScroll}
			class="flex snap-x snap-mandatory [scrollbar-width:none] overflow-x-auto [&::-webkit-scrollbar]:hidden"
		>
			{#each items as item, index (index)}
				<div
					class="w-full shrink-0 snap-start"
					role="group"
					aria-roledescription="slide"
					aria-label="{index + 1} van {items.length}"
					aria-hidden={index !== current}
					inert={index !== current}
				>
					{@render slide(item, index)}
				</div>
			{/each}
		</div>
		<div class="absolute right-5 bottom-5 flex gap-2">
			<button
				type="button"
				aria-label="Vorige"
				onclick={() => goTo(current - 1)}
				class="flex size-8 items-center justify-center rounded-full bg-white/90 text-gray-900 shadow-md transition hover:bg-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary"
			>
				<ChevronLeft aria-hidden="true" class="size-4" />
			</button>
			<button
				type="button"
				aria-label="Volgende"
				onclick={() => goTo(current + 1)}
				class="flex size-8 items-center justify-center rounded-full bg-white/90 text-gray-900 shadow-md transition hover:bg-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary"
			>
				<ChevronRight aria-hidden="true" class="size-4" />
			</button>
		</div>
	</div>

	<div class="mt-3 flex justify-center gap-1.5">
		{#each items, index (index)}
			<button
				type="button"
				aria-label="Ga naar {index + 1}"
				aria-current={index === current}
				onclick={() => goTo(index)}
				class="h-2 rounded-full transition-all duration-300 {index === current
					? 'w-6 bg-primary'
					: 'w-2 bg-gray-300 hover:bg-gray-400'}"
			></button>
		{/each}
	</div>
</div>
