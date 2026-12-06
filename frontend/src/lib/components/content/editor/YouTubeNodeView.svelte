<script lang="ts">
	import type { BlockNodeViewProps } from '#lib/content/editor/nodeView.svelte.ts';
	import BlockFrame from './BlockFrame.svelte';

	let view: BlockNodeViewProps = $props();

	const videoId = $derived(view.attrs.videoId as string | null);
</script>

<BlockFrame {view} label="YouTube-video">
	{#if videoId}
		<!-- Thumbnail instead of a live iframe: an iframe would swallow clicks inside the editor. -->
		<img
			src="https://i.ytimg.com/vi/{videoId}/hqdefault.jpg"
			alt="YouTube-video {videoId}"
			class="mx-auto max-h-60 rounded"
		/>
	{/if}
</BlockFrame>
