<script lang="ts">
	import { resolve } from '$app/paths';
	import type { NavItem } from '#lib/navigation.ts';
	import AuthNudge from './AuthNudge.svelte';
	import NavMenuItem from './NavMenuItem.svelte';

	let { items }: { items: NavItem[] } = $props();

	let openId = $state<string | null>(null);
</script>

<header class="relative">
	<nav
		class="relative mx-auto flex max-w-7xl items-center justify-between px-4 py-3 sm:px-6 lg:px-8"
	>
		<a href={resolve('/')} class="flex items-center">
			<img src="/images/logo/crop/Logo_Gyas_Totaal.svg" alt="Club logo" class="h-15 w-auto" />
		</a>
		<ul class="flex items-center gap-1">
			{#each items as item (item.id)}
				<NavMenuItem
					{item}
					open={openId === item.id}
					onOpenChange={(open) => {
						if (open) {
							openId = item.id;
						} else if (openId === item.id) {
							openId = null;
						}
					}}
				/>
			{/each}
		</ul>
	</nav>
	<div
		class="h-2"
		style="background-image: linear-gradient(180deg, var(--color-primary) 50%, color-mix(in srgb, var(--color-primary) 70%, white) 50%);"
	></div>
	<div class="relative mx-auto max-w-7xl">
		<AuthNudge />
	</div>
</header>
