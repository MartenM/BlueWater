<script lang="ts">
	import './layout.css';
	import favicon from '#lib/assets/favicon.png';
	import { Breadcrumbs, Footer, NavBar, NavigationProgress, session } from '#lib';
	import PageMeta from '#lib/components/PageMeta.svelte';
	import type { LayoutProps } from './$types';

	let { data, children }: LayoutProps = $props();

	$effect(() => {
		session.setUser(data.user);
	});
</script>

<svelte:head><link rel="icon" href={favicon} /></svelte:head>
<PageMeta />
<NavigationProgress />
<div class="flex min-h-screen flex-col">
	<NavBar items={data.nav} />
	<Breadcrumbs />
	<main class="flex-1">
		{@render children()}
	</main>
	<Footer />
</div>
