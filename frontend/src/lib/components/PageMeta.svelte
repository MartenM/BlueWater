<script lang="ts">
	import { page } from '$app/state';
	import { site } from '#lib/site.ts';

	// Pages set overrides by returning `meta` from their load function; everything falls back to the
	// site defaults so every URL gets a usable share preview.
	const meta = $derived(page.data.meta ?? {});
	const title = $derived(meta.title ? `${meta.title} | ${site.name}` : site.name);
	const description = $derived(meta.description ?? site.description);
	const image = $derived(new URL(meta.image ?? site.image, page.url.origin).href);
	const url = $derived(page.url.href);
</script>

<svelte:head>
	<title>{title}</title>
	<meta name="description" content={description} />

	<meta property="og:site_name" content={site.name} />
	<meta property="og:locale" content={site.locale} />
	<meta property="og:type" content={meta.type ?? 'website'} />
	<meta property="og:title" content={meta.title ?? site.name} />
	<meta property="og:description" content={description} />
	<meta property="og:url" content={url} />
	<meta property="og:image" content={image} />

	<meta name="twitter:card" content="summary_large_image" />
	<meta name="twitter:title" content={meta.title ?? site.name} />
	<meta name="twitter:description" content={description} />
	<meta name="twitter:image" content={image} />
</svelte:head>
