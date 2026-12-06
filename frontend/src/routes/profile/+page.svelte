<script lang="ts">
	import { apiClient } from '#lib/api/client.ts';
	import { ProfileView, AsyncContent, resource, breadcrumbs, Page } from '#lib';

	const profile = resource(() => apiClient.me());

	$effect(() => {
		breadcrumbs.set([{ label: 'Mijn profiel' }]);
		return () => breadcrumbs.clear();
	});
</script>

<Page width="wide">
	<AsyncContent resource={profile} errorMessage="Profiel kon niet worden geladen.">
		{#snippet children(profile)}
			<ProfileView {profile} />
		{/snippet}
	</AsyncContent>
</Page>
