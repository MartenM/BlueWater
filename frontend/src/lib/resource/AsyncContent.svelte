<!--
	Renders a `Resource`: spinner while loading, `children(data)` once loaded. On failure: a 404 or 403
	gets its own message, anything else (or an empty response) gets `errorMessage`. During `reload()`
	the previous content stays visible.
-->
<script lang="ts" generics="T">
	import type { Snippet } from 'svelte';
	import Spinner from '$lib/components/Spinner.svelte';
	import { errorStatus, type Resource } from './resource.svelte';

	let {
		resource,
		errorMessage,
		notFoundMessage = 'Dit item bestaat niet (meer).',
		forbiddenMessage = 'Je hebt geen toegang tot dit item.',
		children
	}: {
		resource: Resource<T>;
		errorMessage: string;
		notFoundMessage?: string;
		forbiddenMessage?: string;
		children: Snippet<[NonNullable<T>]>;
	} = $props();

	const message = $derived.by(() => {
		const status = errorStatus(resource.error);
		if (status === 404) return notFoundMessage;
		if (status === 403) return forbiddenMessage;
		return errorMessage;
	});
</script>

{#if resource.data != null && resource.error == null}
	{@render children(resource.data)}
{:else if resource.loading}
	<Spinner />
{:else}
	<p class="text-sm text-gray-600">{message}</p>
{/if}
