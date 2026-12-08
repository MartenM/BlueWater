<!--
@component
The standard container for a top-level page: centred, max-width, consistent padding, and an
optional `<PageHeader>`. Every page outside `/tools/*` should be wrapped in this instead of a
hand-written `mx-auto max-w-… px-… py-…` div (`/tools/*` gets it from its layout).

Pick `width` by what the page is for, not by how it looks:

| width     | max   | Use for                                                                   |
| --------- | ----- | ------------------------------------------------------------------------- |
| `narrow`  | 2xl   | Single-column forms: create/edit pages, login, settings.                  |
| `default` | 3xl   | Reading pages and simple lists: news/agenda lists and details, CMS pages. |
| `wide`    | 6xl   | Grids, tables, multi-column layouts: gallery, profile, all of `/tools`.   |
| `full`    | 7xl   | Landing/dashboard pages with several columns (the home page).            |

Omit `title` when the page renders its own header (e.g. a hero or a not-found state).

```svelte
<Page title="Bericht bewerken" width="narrow">
	<NewsForm ... />
</Page>
```
-->
<script lang="ts">
	import type { Snippet } from 'svelte';
	import PageHeader from './PageHeader.svelte';

	type Width = 'narrow' | 'default' | 'wide' | 'full';

	let {
		width = 'default',
		title,
		subtitle,
		back,
		actions,
		children
	}: {
		width?: Width;
		/** Renders a `<PageHeader>` above the content when set. */
		title?: string;
		/** See `<PageHeader>`; only used together with `title`. */
		subtitle?: string;
		/** See `<PageHeader>`; only used together with `title`. */
		back?: { href: string; label: string };
		/** See `<PageHeader>`; only used together with `title`. */
		actions?: Snippet;
		children: Snippet;
	} = $props();

	const widthStyles: Record<Width, string> = {
		narrow: 'max-w-2xl',
		default: 'max-w-3xl',
		wide: 'max-w-6xl',
		full: 'max-w-7xl'
	};
</script>

<div class="mx-auto px-4 py-12 sm:px-6 lg:px-8 {widthStyles[width]}">
	{#if title}
		<PageHeader {title} {subtitle} {back} {actions} />
	{/if}
	{@render children()}
</div>
