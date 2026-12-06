<script lang="ts">
	import { Page } from '#lib';
	import type { LayoutProps } from './$types';

	let { children }: LayoutProps = $props();
</script>

<Page width="wide">
	{@render children()}
</Page>
