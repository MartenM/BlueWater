<script lang="ts">
	import ChevronRight from '@lucide/svelte/icons/chevron-right';
	import Pencil from '@lucide/svelte/icons/pencil';
	import { page as appPage } from '$app/state';
	import { BlueAlert, breadcrumbs, Spinner } from '$lib';
	import { AlertLevel } from '$lib/alert';
	import ContentRenderer from '$lib/components/content/ContentRenderer.svelte';
	import type { PageProps } from './$types';

	let { data }: PageProps = $props();

	const cmsPage = $derived(data.page);
	// `?edit=1` switches the page into the in-place editor (editors only).
	const editing = $derived(cmsPage.canEdit && appPage.url.searchParams.has('edit'));

	$effect(() => {
		breadcrumbs.set(
			cmsPage.breadcrumbs.map((crumb) => ({ label: crumb.label, href: crumb.href ?? undefined }))
		);
		return () => breadcrumbs.clear();
	});
</script>

<svelte:head><title>{cmsPage.title}</title></svelte:head>

<!-- eslint-disable svelte/no-navigation-without-resolve -- CMS page hrefs are data-driven paths from the content tree -->
<div class="mx-auto max-w-3xl px-4 py-12 sm:px-6 lg:px-8">
	{#if cmsPage.canEdit && !cmsPage.isPublished}
		<div class="mb-6">
			<BlueAlert level={AlertLevel.Warning}>
				Nog niet gepubliceerd — deze pagina is alleen zichtbaar voor redacteuren.
			</BlueAlert>
		</div>
	{/if}

	<div class="flex items-start justify-between gap-4">
		<h1 class="text-3xl font-bold text-gray-900">{cmsPage.title}</h1>
		{#if cmsPage.canEdit && !editing}
			<a
				href="?edit=1"
				class="inline-flex shrink-0 items-center gap-1.5 rounded-md border border-gray-300 px-3 py-1.5 text-sm font-medium text-gray-700 hover:bg-gray-50"
			>
				<Pencil class="size-4" />
				Bewerken
			</a>
		{/if}
	</div>

	{#if editing}
		<!-- The editor (and TipTap) is loaded on demand so it isn't part of the public page bundle. -->
		{#await import('$lib/components/content/PageEditor.svelte')}
			<div class="mt-6 flex justify-center py-12"><Spinner /></div>
		{:then { default: PageEditor }}
			{#key cmsPage.id}
				<PageEditor pageId={cmsPage.id} />
			{/key}
		{:catch}
			<div class="mt-6">
				<BlueAlert level={AlertLevel.Danger}>De editor kon niet worden geladen.</BlueAlert>
			</div>
		{/await}
	{:else}
		<div class="mt-6">
			<ContentRenderer
				content={cmsPage.content}
				componentData={cmsPage.componentData}
				pageId={cmsPage.id}
				canEdit={cmsPage.canEdit}
			/>
		</div>

		{#if cmsPage.children.length}
			<nav aria-label="Subpagina's" class="mt-12 border-t border-gray-200 pt-6">
				<ul class="grid gap-3 sm:grid-cols-2">
					{#each cmsPage.children as child (child.id)}
						<li>
							<a
								href={child.href}
								class="flex items-center justify-between rounded-md border border-gray-200 px-4 py-3 font-medium text-gray-900 hover:border-primary hover:bg-gray-50"
							>
								{child.label}
								<ChevronRight class="size-4 text-gray-400" />
							</a>
						</li>
					{/each}
				</ul>
			</nav>
		{/if}
	{/if}
</div>
