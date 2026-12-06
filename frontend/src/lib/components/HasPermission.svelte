<script lang="ts">
	import type { Snippet } from 'svelte';
	import type { BluePermission } from '#lib/api/apiClient.ts';
	import { session } from '#lib/auth/session.svelte.ts';

	let {
		permission,
		children,
		fallback
	}: {
		permission: BluePermission;
		children?: Snippet;
		fallback?: Snippet;
	} = $props();

	const authorized = $derived(session.hasPermission(permission));
</script>

{#if authorized}
	{@render children?.()}
{:else}
	{@render fallback?.()}
{/if}
