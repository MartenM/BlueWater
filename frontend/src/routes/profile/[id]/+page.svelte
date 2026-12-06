<script lang="ts">
	import { apiClient } from '#lib/api/client.ts';
	import { ProfileView, AsyncContent, resource, breadcrumbs, Page } from '#lib';
	import type { PageProps } from './$types';

	let { params }: PageProps = $props();

	const profileResource = resource(() => apiClient.userProfiles(params.id));

	$effect(() => {
		const profile = profileResource.data;
		if (!profile) return;
		breadcrumbs.set([{ label: profile.fullname }]);
		return () => breadcrumbs.clear();
	});
</script>

<Page width="wide">
	<AsyncContent resource={profileResource} errorMessage="Profiel kon niet worden geladen.">
		{#snippet children(profile)}
			<ProfileView {profile} />
		{/snippet}
	</AsyncContent>
</Page>
