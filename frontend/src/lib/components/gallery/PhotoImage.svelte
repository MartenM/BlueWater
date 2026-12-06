<script lang="ts">
	import { ImageOff, LoaderCircle } from '@lucide/svelte';
	import { photoUrl, type PhotoVariant } from '#lib/gallery.ts';

	let {
		id,
		variant = 'thumbnail',
		version,
		processing = false,
		alt = 'Foto',
		class: className = ''
	}: {
		id: string;
		variant?: PhotoVariant;
		version?: string;
		processing?: boolean;
		alt?: string;
		class?: string;
	} = $props();
</script>

{#if version}
	<img src={photoUrl(id, variant, version)} {alt} loading="lazy" class={className} />
{:else}
	<div
		class="flex items-center justify-center bg-gray-100 text-gray-400 {className}"
		role="img"
		aria-label={processing ? 'Foto wordt verwerkt' : 'Foto niet beschikbaar'}
	>
		{#if processing}
			<LoaderCircle class="size-6 animate-spin" />
		{:else}
			<ImageOff class="size-6" />
		{/if}
	</div>
{/if}
