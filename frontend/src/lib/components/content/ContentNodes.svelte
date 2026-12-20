<script lang="ts">
	import { attr, type ContentMark, type ContentNode } from '#lib/content/document.ts';
	import ComponentBlock from './ComponentBlock.svelte';
	import DiscountList from './DiscountList.svelte';
	import FileLink from './FileLink.svelte';
	import PageImage from './PageImage.svelte';
	import Self from './ContentNodes.svelte';
	import YouTubeEmbed from './YouTubeEmbed.svelte';

	let { nodes }: { nodes: ContentNode[] } = $props();

	// Defence in depth: the backend already restricts hrefs, but never render anything else as a link.
	function safeHref(href: unknown): string | undefined {
		if (typeof href !== 'string') return undefined;
		if (/^(https?:|mailto:)/i.test(href)) return href;
		if (href.startsWith('/') && !href.startsWith('//')) return href;
		return undefined;
	}

	function isExternal(href: string): boolean {
		return /^https?:/i.test(href);
	}
</script>

<!-- eslint-disable svelte/no-navigation-without-resolve -- link hrefs come from stored page content -->
{#snippet text(value: string, marks: ContentMark[], i: number)}
	{#if i >= marks.length}{value}{:else}
		{@const mark = marks[i]}
		{#if mark.type === 'bold'}<strong>{@render text(value, marks, i + 1)}</strong>
		{:else if mark.type === 'italic'}<em>{@render text(value, marks, i + 1)}</em>
		{:else if mark.type === 'strike'}<s>{@render text(value, marks, i + 1)}</s>
		{:else if mark.type === 'code'}<code>{@render text(value, marks, i + 1)}</code>
		{:else if mark.type === 'link' && safeHref(attr(mark, 'href'))}
			{@const href = safeHref(attr(mark, 'href'))!}
			<a
				{href}
				target={isExternal(href) ? '_blank' : undefined}
				rel={isExternal(href) ? 'noopener noreferrer' : undefined}
			>
				{@render text(value, marks, i + 1)}
			</a>
		{:else}{@render text(value, marks, i + 1)}{/if}
	{/if}
{/snippet}

{#each nodes as node, index (index)}
	{#if node.type === 'text'}
		{@render text(node.text ?? '', node.marks ?? [], 0)}
	{:else if node.type === 'paragraph'}
		<p>
			{#if node.content}<Self nodes={node.content} />{/if}
		</p>
	{:else if node.type === 'heading'}
		{@const level = attr<number>(node, 'level')}
		{#if level === 3}
			<h3>
				{#if node.content}<Self nodes={node.content} />{/if}
			</h3>
		{:else if level === 4}
			<h4>
				{#if node.content}<Self nodes={node.content} />{/if}
			</h4>
		{:else}
			<h2>
				{#if node.content}<Self nodes={node.content} />{/if}
			</h2>
		{/if}
	{:else if node.type === 'bulletList'}
		<ul>
			{#if node.content}<Self nodes={node.content} />{/if}
		</ul>
	{:else if node.type === 'orderedList'}
		<ol start={attr<number>(node, 'start') ?? 1}>
			{#if node.content}<Self nodes={node.content} />{/if}
		</ol>
	{:else if node.type === 'listItem'}
		<li>
			{#if node.content}<Self nodes={node.content} />{/if}
		</li>
	{:else if node.type === 'blockquote'}
		<blockquote>
			{#if node.content}<Self nodes={node.content} />{/if}
		</blockquote>
	{:else if node.type === 'horizontalRule'}
		<hr />
	{:else if node.type === 'hardBreak'}
		<br />
	{:else if node.type === 'pageImage'}
		<PageImage {node} />
	{:else if node.type === 'pageFile'}
		<FileLink {node} />
	{:else if node.type === 'youtube'}
		<YouTubeEmbed {node} />
	{:else if node.type === 'discountList'}
		<DiscountList {node} />
	{:else if node.type === 'component'}
		<ComponentBlock {node} />
	{/if}
{/each}
