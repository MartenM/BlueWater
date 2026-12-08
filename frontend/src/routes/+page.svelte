<script lang="ts">
	import { FeaturedPane, Jumbotron, NewsList, Page } from '#lib';
	import type { PageProps } from './$types';

	let { data }: PageProps = $props();

	const HOME_NEWS_LIMIT = 2;
</script>

<Jumbotron />

<Page width="full">
	<div class="grid gap-12 lg:grid-cols-3">
		<div class="lg:col-span-2">
			<NewsList limit={HOME_NEWS_LIMIT} />
		</div>
		<div>
			<FeaturedPane block={data.featured} />
		</div>
	</div>
</Page>
