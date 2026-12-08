<!--
@component
Picks a piece of existing content of the given type for a featured pin: a search box whose matches
drop down underneath it (also on focus, to browse without typing). Click or arrow keys + Enter pick
one, which then shows as a chip that can be cleared to pick again. Agenda items are searched
server-side; the other types load the most recent 100 and filter locally.
-->
<script lang="ts">
	import { Search, X } from '@lucide/svelte';
	import { tick } from 'svelte';
	import { FeaturedContentType } from '#lib/api/apiClient.ts';
	import { apiClient } from '#lib/api/client.ts';
	import { resource } from '#lib/resource/resource.svelte.ts';

	type Option = { id: string; title: string };

	let {
		type,
		contentId = $bindable(),
		selectedTitle,
		errors = []
	}: {
		type: FeaturedContentType;
		contentId: string;
		/** Title of the currently pinned content, shown while the option list hasn't loaded it. */
		selectedTitle?: string;
		errors?: string[];
	} = $props();

	const listId = $props.id();

	let search = $state('');
	let term = $state('');
	let open = $state(false);
	let active = $state(0);
	let container = $state<HTMLDivElement>();
	let input = $state<HTMLInputElement>();

	$effect(() => {
		const value = search;
		const timer = setTimeout(() => (term = value.trim()), 300);
		return () => clearTimeout(timer);
	});

	const options = resource(async (): Promise<Option[]> => {
		switch (type) {
			case FeaturedContentType.NewsPost:
				return (await apiClient.newsGET(1, 100)).items;
			case FeaturedContentType.PhotoAlbum:
				return (await apiClient.albumsGET(1, 100, undefined)).items;
			case FeaturedContentType.Signup:
				return await apiClient.signupsAll();
			case FeaturedContentType.AgendaItem:
				return await apiClient.searchAgendaItems(term || undefined, 50);
		}
	});

	const visible = $derived.by(() => {
		const lowered = term.toLowerCase();
		const all = (options.data ?? []).map((o) => ({ id: o.id, title: o.title }));
		return lowered ? all.filter((o) => o.title.toLowerCase().includes(lowered)) : all;
	});

	const selectedLabel = $derived(
		(options.data ?? []).find((o) => o.id === contentId)?.title ??
			selectedTitle ??
			'(huidige selectie)'
	);

	const invalid = $derived(errors.length > 0);

	// Keep the highlighted option in range as the list narrows.
	$effect(() => {
		if (active >= visible.length) active = Math.max(visible.length - 1, 0);
	});

	function select(option: Option) {
		contentId = option.id;
		search = '';
		term = '';
		open = false;
	}

	async function clear() {
		contentId = '';
		await tick();
		input?.focus();
	}

	function scrollActiveIntoView() {
		document.getElementById(`${listId}-${active}`)?.scrollIntoView({ block: 'nearest' });
	}

	function handleKeydown(e: KeyboardEvent) {
		if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
			e.preventDefault();
			if (!open) {
				open = true;
				return;
			}
			if (visible.length === 0) return;
			const step = e.key === 'ArrowDown' ? 1 : -1;
			active = (active + step + visible.length) % visible.length;
			scrollActiveIntoView();
		} else if (e.key === 'Enter' && open && visible[active]) {
			// Pick the option instead of submitting the surrounding form.
			e.preventDefault();
			select(visible[active]);
		} else if (e.key === 'Escape' && open) {
			e.preventDefault();
			open = false;
		}
	}

	function handleFocusOut(e: FocusEvent) {
		if (container && !container.contains(e.relatedTarget as Node | null)) open = false;
	}
</script>

<div class="flex flex-col gap-1">
	<span id="{listId}-label" class="text-sm font-medium text-gray-700">Inhoud</span>

	{#if contentId}
		<div
			class="flex items-center gap-2 rounded-md border bg-white px-3 py-2 {invalid
				? 'border-red-400'
				: 'border-gray-300'}"
		>
			<span class="flex-1 text-gray-900">{selectedLabel}</span>
			<button
				type="button"
				onclick={clear}
				aria-label="Andere inhoud kiezen"
				class="rounded-md p-0.5 text-gray-400 hover:bg-gray-100 hover:text-gray-700"
			>
				<X class="size-4" />
			</button>
		</div>
	{:else}
		<div bind:this={container} class="relative" onfocusout={handleFocusOut}>
			<Search
				aria-hidden="true"
				class="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-gray-400"
			/>
			<input
				bind:this={input}
				type="search"
				role="combobox"
				autocomplete="off"
				aria-labelledby="{listId}-label"
				aria-expanded={open}
				aria-controls="{listId}-list"
				aria-activedescendant={open && visible[active] ? `${listId}-${active}` : undefined}
				aria-invalid={invalid}
				bind:value={search}
				oninput={() => {
					open = true;
					active = 0;
				}}
				onfocus={() => (open = true)}
				onclick={() => (open = true)}
				onkeydown={handleKeydown}
				placeholder="Zoek op titel…"
				class="w-full rounded-md py-2 pr-3 pl-9 focus:border-primary focus:ring-primary {invalid
					? 'border-red-400'
					: 'border-gray-300'}"
			/>

			{#if open}
				<ul
					id="{listId}-list"
					role="listbox"
					aria-labelledby="{listId}-label"
					class="absolute z-20 mt-1 max-h-72 w-full overflow-auto rounded-md border border-gray-200 bg-white py-1 shadow-lg"
				>
					{#if options.loading && !options.data}
						<li class="px-3 py-2 text-sm text-gray-500">Laden…</li>
					{:else if options.error}
						<li class="px-3 py-2 text-sm text-red-600">De lijst kon niet worden geladen.</li>
					{:else if visible.length === 0}
						<li class="px-3 py-2 text-sm text-gray-500">Niets gevonden</li>
					{:else}
						{#each visible as option, index (option.id)}
							<!-- Combobox pattern: the input owns the keyboard (aria-activedescendant), options are never focused. -->
							<!-- svelte-ignore a11y_click_events_have_key_events -->
							<li
								id="{listId}-{index}"
								role="option"
								aria-selected={index === active}
								onmousedown={(e) => e.preventDefault()}
								onclick={() => select(option)}
								onmousemove={() => (active = index)}
								class="cursor-pointer px-3 py-2 text-sm text-gray-900 {index === active
									? 'bg-gray-100'
									: ''}"
							>
								{option.title}
							</li>
						{/each}
					{/if}
				</ul>
			{/if}
		</div>
	{/if}

	{#each errors as message (message)}
		<span class="text-sm text-red-600">{message}</span>
	{/each}
</div>
