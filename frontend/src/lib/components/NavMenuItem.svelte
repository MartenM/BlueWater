<script lang="ts">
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
		'flex items-center gap-1 rounded-md px-3 py-2 text-base font-medium text-black hover:bg-gray-100 hover:text-primary-hover';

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

{#snippet link(target: NavItem, cls: string, onclick?: () => void)}
	<a
		href={target.href}
		class={cls}
		target={target.external ? '_blank' : undefined}
		rel={target.external ? 'noopener noreferrer' : undefined}
		{onclick}
	>
		{target.label}
	</a>
{/snippet}

<li
	class="relative"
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
				{item.label}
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
				{item.label}
				<ChevronDown class="size-4 transition-transform {open ? 'rotate-180' : ''}" />
			</button>
		{/if}
		{#if open}
			<ul
				class="absolute left-0 z-20 mt-1 min-w-48 rounded-md border border-gray-200 bg-white py-1 shadow-sm"
			>
				{#each item.children as child (child.id)}
					<li>
						{#if child.href}
							{@render link(child, 'block px-3 py-2 text-base text-black hover:bg-gray-100', () =>
								onOpenChange(false)
							)}
						{:else}
							<span class="block px-3 py-2 text-sm font-semibold text-gray-500">{child.label}</span>
						{/if}
					</li>
				{/each}
			</ul>
		{/if}
	{:else if item.href}
		{@render link(
			item,
			'block rounded-md px-3 py-2 text-base font-medium text-black hover:bg-gray-100 hover:text-primary-hover'
		)}
	{:else}
		<span class="block px-3 py-2 text-base font-medium text-gray-500">{item.label}</span>
	{/if}
</li>
