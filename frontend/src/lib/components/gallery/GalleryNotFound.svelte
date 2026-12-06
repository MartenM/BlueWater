<script lang="ts">
	import { page } from '$app/state';
	import { resolve } from '$app/paths';
	import { session } from '#lib/auth/session.svelte.ts';

	let { message = 'Album niet gevonden of je moet inloggen.' }: { message?: string } = $props();

	const loginHref = $derived(
		`${resolve('/login')}?redirectTo=${encodeURIComponent(page.url.pathname)}`
	);
</script>

<div class="rounded-md border border-gray-200 bg-white p-6 text-sm text-gray-700 shadow-sm">
	<p>{message}</p>
	<div class="mt-3 flex gap-4">
		{#if !session.user}
			<!-- eslint-disable-next-line svelte/no-navigation-without-resolve -- resolved path plus a query string -->
			<a href={loginHref} class="font-medium text-primary-hover hover:underline">Inloggen</a>
		{/if}
		<a href={resolve('/gallery')} class="font-medium text-primary-hover hover:underline">
			Naar alle albums
		</a>
	</div>
</div>
