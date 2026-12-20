<!--
@component
The title row of a page: an `<h1>` with an optional back link above it, an optional subtitle below
it and optional actions on the right. Use it for every page title so headings look the same across
the site. It carries its own bottom margin (`mb-6`): don't add spacing between it and the content.

- Inside `<Page>`, pass `title` (and `back` / `actions`) to `<Page>` instead; it renders this for you.
- Inside `/tools/*` the layout already provides the `<Page>` container, so use `<PageHeader>` directly.

```svelte
<PageHeader title="Fabrikanten" back={{ href: resolve('/tools/material'), label: 'Materiaal' }}>
	{#snippet actions()}<Button href={...}>Nieuwe fabrikant</Button>{/snippet}
</PageHeader>
```
-->
<script lang="ts">
	import type { Snippet } from 'svelte';

	let {
		title,
		subtitle,
		back,
		actions
	}: {
		title: string;
		/** One line of muted text under the title (a status, a group name, a description). */
		subtitle?: string;
		/** Link to the parent page, rendered as "← label" above the title. */
		back?: { href: string; label: string };
		/** Buttons or links aligned to the right of the title (wrap in `<HasPermission>` as needed). */
		actions?: Snippet;
	} = $props();
</script>

<div class="mb-6 flex items-start justify-between gap-4">
	<div>
		{#if back}
			<!-- eslint-disable-next-line svelte/no-navigation-without-resolve -- callers pass resolved hrefs -->
			<a href={back.href} class="text-sm text-gray-500 hover:underline">← {back.label}</a>
		{/if}
		<h1 class="text-2xl font-bold text-gray-900" class:mt-1={back}>{title}</h1>
		{#if subtitle}
			<p class="mt-1 text-sm text-gray-500">{subtitle}</p>
		{/if}
	</div>
	{#if actions}
		<div class="flex shrink-0 items-center gap-3">
			{@render actions()}
		</div>
	{/if}
</div>
