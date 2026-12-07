<script lang="ts">
	import { Icon } from '@lucide/svelte';
	import ChevronDown from '@lucide/svelte/icons/chevron-down';
	import type { NavItem } from '#lib/navigation.ts';

	let {
		item,
		open,
		onOpenChange
	}: { item: NavItem; open: boolean; onOpenChange: (open: boolean) => void } = $props();

	let root: HTMLLIElement;
	let closeTimeout: ReturnType<typeof setTimeout> | undefined;

	const topClass =
		'flex items-center gap-1.5 rounded-md px-3 py-2 text-base font-medium text-black hover:bg-gray-100 hover:text-primary-hover';
	const dropdownLinkClass =
		'flex items-center gap-2 px-3 py-2 text-base text-black hover:bg-gray-100';
	const columnLinkClass =
		'flex items-center gap-2 rounded-md px-2 py-1.5 text-base text-black hover:bg-gray-100';
	const columnHeaderClass =
		'mb-1 flex items-center gap-2 px-2 py-1 text-sm font-semibold text-gray-500';

	// A dropdown whose children have children of their own renders as columns: each such child is a
	// column with its children below it. Plain children are gathered into a leading header-less column.
	const columnsMode = $derived(item.children.some((c) => c.children.length > 0));
	const looseChildren = $derived(item.children.filter((c) => c.children.length === 0));
	const columns = $derived(item.children.filter((c) => c.children.length > 0));

	/** Entries of a column; anything nested deeper than the column is flattened into it. */
	function columnEntries(items: NavItem[]): NavItem[] {
		return items.flatMap((c) =>
			c.children.length ? [...(c.href ? [c] : []), ...columnEntries(c.children)] : [c]
		);
	}

	function openNow() {
		clearTimeout(closeTimeout);
		onOpenChange(true);
	}

	function closeWithDelay() {
		clearTimeout(closeTimeout);
		closeTimeout = setTimeout(() => onOpenChange(false), 250);
	}

	function handleFocusOut(event: FocusEvent) {
		if (!root.contains(event.relatedTarget as Node)) {
			onOpenChange(false);
		}
	}

	// A mouse has already opened the dropdown via hover/focus before the click lands, so a mouse
	// click must keep it open (toggling would close it right away). Touch and keyboard toggle.
	let lastPointerType = '';

	function handleGroupClick() {
		if (lastPointerType === 'mouse') openNow();
		else onOpenChange(!open);
		lastPointerType = '';
	}

	function handleKeydown(event: KeyboardEvent) {
		if (open && event.key === 'Escape') {
			onOpenChange(false);
		}
	}
</script>

<!-- eslint-disable svelte/no-navigation-without-resolve -- item/child hrefs are data-driven (from the navigation API), not static route literals resolve() can check -->
<svelte:window onkeydown={handleKeydown} />

{#snippet label(target: NavItem)}
	{#if target.iconData}
		<Icon icon={target.iconData} class="size-4 shrink-0" aria-hidden="true" />
	{/if}
	{target.label}
{/snippet}

{#snippet link(target: NavItem, cls: string, onclick?: () => void)}
	<a
		href={target.href}
		class={cls}
		target={target.external ? '_blank' : undefined}
		rel={target.external ? 'noopener noreferrer' : undefined}
		{onclick}
	>
		{@render label(target)}
	</a>
{/snippet}

{#snippet column(entries: NavItem[])}
	<ul class="flex flex-col">
		{#each entries as entry (entry.id)}
			<li>
				{@render link(entry, columnLinkClass, () => onOpenChange(false))}
			</li>
		{/each}
	</ul>
{/snippet}

<li
	class={columnsMode ? '' : 'relative'}
	bind:this={root}
	onmouseenter={openNow}
	onmouseleave={closeWithDelay}
	onfocusin={openNow}
	onfocusout={handleFocusOut}
>
	{#if item.children.length}
		{#if item.href}
			<a
				href={item.href}
				class={topClass}
				aria-expanded={open}
				target={item.external ? '_blank' : undefined}
				rel={item.external ? 'noopener noreferrer' : undefined}
			>
				{@render label(item)}
				<ChevronDown class="size-4 transition-transform {open ? 'rotate-180' : ''}" />
			</a>
		{:else}
			<!-- Group node: not browsable, only opens its dropdown (click toggles for touch devices). -->
			<button
				type="button"
				class={topClass}
				aria-expanded={open}
				aria-haspopup="true"
				onpointerdown={(e) => (lastPointerType = e.pointerType)}
				onclick={handleGroupClick}
			>
				{@render label(item)}
				<ChevronDown class="size-4 transition-transform {open ? 'rotate-180' : ''}" />
			</button>
		{/if}
		{#if open && columnsMode}
			<!-- Anchored to the <nav> (not this item) so the wide panel stays within the page. -->
			<div
				class="absolute top-full right-4 z-20 flex w-max max-w-[calc(100%-2rem)] flex-wrap gap-8 rounded-md border border-gray-200 bg-white p-4 shadow-sm sm:right-6 lg:right-8"
			>
				{#if looseChildren.length}
					<div class="min-w-40">
						{@render column(looseChildren)}
					</div>
				{/if}
				{#each columns as col (col.id)}
					<div class="min-w-40">
						{#if col.href}
							{@render link(
								col,
								`${columnHeaderClass} rounded-md hover:bg-gray-100 hover:text-gray-900`,
								() => onOpenChange(false)
							)}
						{:else}
							<span class={columnHeaderClass}>{@render label(col)}</span>
						{/if}
						{@render column(columnEntries(col.children))}
					</div>
				{/each}
			</div>
		{:else if open}
			<ul
				class="absolute left-0 z-20 mt-1 min-w-48 rounded-md border border-gray-200 bg-white py-1 shadow-sm"
			>
				{#each item.children as child (child.id)}
					<li>
						{#if child.href}
							{@render link(child, dropdownLinkClass, () => onOpenChange(false))}
						{:else}
							<span class="flex items-center gap-2 px-3 py-2 text-sm font-semibold text-gray-500">
								{@render label(child)}
							</span>
						{/if}
					</li>
				{/each}
			</ul>
		{/if}
	{:else if item.href}
		{@render link(item, topClass)}
	{:else}
		<span class="flex items-center gap-1.5 px-3 py-2 text-base font-medium text-gray-500">
			{@render label(item)}
		</span>
	{/if}
</li>
