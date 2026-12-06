<script lang="ts">
	import { untrack } from 'svelte';
	import { apiClient } from '#lib/api/client.ts';
	import type { AgendaItemDto } from '#lib/api/apiClient.ts';

	let {
		value = $bindable<string | null>(null),
		selectedTitle = null,
		invalid = false,
		disabled = false,
		placeholder = 'Zoek een agenda-item...'
	}: {
		value?: string | null;
		/** Label for an already-linked item, so the edit form can show it without a lookup. */
		selectedTitle?: string | null;
		invalid?: boolean;
		disabled?: boolean;
		placeholder?: string;
	} = $props();

	// Agenda dates are DateOnly values (UTC midnight), so format in UTC to keep the day stable.
	const dateFormatter = new Intl.DateTimeFormat('nl-NL', {
		day: 'numeric',
		month: 'short',
		year: 'numeric',
		timeZone: 'UTC'
	});

	let search = $state('');
	let results = $state<AgendaItemDto[]>([]);
	let searching = $state(false);
	let open = $state(false);
	let selectedLabel = $state<string | null>(untrack(() => selectedTitle));
	let container = $state<HTMLDivElement>();
	let debounceTimer: ReturnType<typeof setTimeout>;

	function handleInput() {
		clearTimeout(debounceTimer);
		const term = search.trim();
		if (!term) {
			results = [];
			open = false;
			return;
		}
		searching = true;
		debounceTimer = setTimeout(async () => {
			try {
				results = await apiClient.searchAgendaItems(term, 10);
				open = results.length > 0;
			} catch {
				results = [];
				open = false;
			} finally {
				searching = false;
			}
		}, 200);
	}

	function label(item: AgendaItemDto): string {
		return `${item.title} (${dateFormatter.format(item.date)})`;
	}

	function select(item: AgendaItemDto) {
		value = item.id;
		selectedLabel = label(item);
		search = '';
		results = [];
		open = false;
	}

	function clear() {
		value = null;
		selectedLabel = null;
	}

	function handleKeydown(e: KeyboardEvent) {
		if (e.key === 'Escape') {
			open = false;
			results = [];
		}
	}

	function handleBlur(e: FocusEvent) {
		// Close only when focus moves outside this component
		if (container && !container.contains(e.relatedTarget as Node | null)) {
			open = false;
		}
	}
</script>

<div bind:this={container} class="relative" onblur={handleBlur}>
	{#if value && selectedLabel}
		<div
			class="flex items-center gap-2 rounded-md border px-3 py-2 text-sm {invalid
				? 'border-red-400'
				: 'border-gray-300'} bg-white"
		>
			<span class="flex-1 text-gray-900">{selectedLabel}</span>
			{#if !disabled}
				<button
					type="button"
					onclick={clear}
					class="text-gray-400 hover:text-gray-600"
					aria-label="Agenda-item ontkoppelen"
				>
					<svg viewBox="0 0 20 20" fill="currentColor" class="h-4 w-4">
						<path
							d="M6.28 5.22a.75.75 0 0 0-1.06 1.06L8.94 10l-3.72 3.72a.75.75 0 1 0 1.06 1.06L10 11.06l3.72 3.72a.75.75 0 1 0 1.06-1.06L11.06 10l3.72-3.72a.75.75 0 0 0-1.06-1.06L10 8.94 6.28 5.22Z"
						/>
					</svg>
				</button>
			{/if}
		</div>
	{:else}
		<div class="relative">
			<input
				type="search"
				{placeholder}
				{disabled}
				bind:value={search}
				oninput={handleInput}
				onkeydown={handleKeydown}
				class="w-full rounded-md border py-2 pr-8 pl-3 text-sm focus:border-primary focus:ring-primary {invalid
					? 'border-red-400'
					: 'border-gray-300'} disabled:bg-gray-50 disabled:text-gray-500"
			/>
			{#if searching}
				<div class="pointer-events-none absolute inset-y-0 right-2 flex items-center">
					<svg class="h-4 w-4 animate-spin text-gray-400" fill="none" viewBox="0 0 24 24">
						<circle class="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" stroke-width="4"
						></circle>
						<path
							class="opacity-75"
							fill="currentColor"
							d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4z"
						></path>
					</svg>
				</div>
			{/if}
		</div>

		{#if open && results.length > 0}
			<ul
				class="absolute z-10 mt-1 max-h-64 w-full overflow-auto rounded-md border border-gray-200 bg-white py-1 shadow-lg"
			>
				{#each results as item (item.id)}
					<li>
						<button
							type="button"
							onclick={() => select(item)}
							class="flex w-full items-center justify-between gap-3 px-3 py-2 text-left text-sm hover:bg-gray-50 focus:bg-gray-50 focus:outline-none"
						>
							<span class="text-gray-900">{item.title}</span>
							<span class="shrink-0 text-xs text-gray-500">{dateFormatter.format(item.date)}</span>
						</button>
					</li>
				{/each}
			</ul>
		{/if}
	{/if}
</div>
