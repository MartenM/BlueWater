<script lang="ts">
	import { attr, type ContentNode } from '#lib/content/document.ts';

	let { node }: { node: ContentNode } = $props();

	// The backend only stores validated 11-character video ids; re-check before building the URL.
	const videoId = $derived.by(() => {
		const id = attr<string>(node, 'videoId');
		return id && /^[\w-]{11}$/.test(id) ? id : undefined;
	});
</script>

{#if videoId}
	<div class="not-prose my-6 aspect-video w-full overflow-hidden rounded-md bg-gray-100">
		<iframe
			src="https://www.youtube-nocookie.com/embed/{videoId}"
			title="YouTube-video"
			loading="lazy"
			class="size-full"
			allow="accelerometer; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share"
			referrerpolicy="strict-origin-when-cross-origin"
			allowfullscreen
		></iframe>
	</div>
{/if}
