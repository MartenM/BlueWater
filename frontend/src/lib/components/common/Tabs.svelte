<script lang="ts" generics="T extends string">
	import { page } from '$app/state';
	import { goto } from '$app/navigation';
	import { SvelteURLSearchParams } from 'svelte/reactivity';

	interface Tab {
		id: T;
		label: string;
		count?: number;
	}

	let {
		tabs,
		active = $bindable(),
		param
	}: {
		tabs: Tab[];
		active: T;
		// When set, the active tab is mirrored into this query parameter (seed it from the URL in the page).
		param?: string;
	} = $props();

	function select(id: T) {
		active = id;
		if (param) {
			const query = new SvelteURLSearchParams(page.url.search);
			query.set(param, id);
			// eslint-disable-next-line svelte/no-navigation-without-resolve -- query string on the current route, not a literal resolve() can check
			void goto(`?${query}`, { shallow: true, replace: true, state: page.state });
		}
	}
</script>

<div class="flex gap-6 border-b border-gray-200">
	{#each tabs as tab (tab.id)}
		<button
			type="button"
			onclick={() => select(tab.id)}
			aria-current={active === tab.id ? 'page' : undefined}
			class="-mb-px border-b-2 px-1 py-2 text-sm font-medium {active === tab.id
				? 'border-primary text-primary-hover'
				: 'border-transparent text-gray-500 hover:text-gray-700'}"
		>
			{tab.label}{#if tab.count !== undefined}&nbsp;({tab.count}){/if}
		</button>
	{/each}
</div>
