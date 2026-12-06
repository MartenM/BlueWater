<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { apiClient } from '#lib/api/client.ts';
	import { UserForm, breadcrumbs, AsyncContent, resource } from '#lib';
	import { UpdateUserRequest } from '#lib/api/apiClient.ts';
	import type { CreateUserRequest } from '#lib/api/apiClient.ts';
	import type { PageProps } from './$types';

	let { params }: PageProps = $props();

	const user = resource(() => apiClient.getUser(params.id));

	async function handleEdit(request: CreateUserRequest | UpdateUserRequest) {
		if (!(request instanceof UpdateUserRequest)) return;
		await apiClient.updateUser(params.id, request);
		goto(resolve('/tools/users/[id]', { id: params.id }));
	}

	$effect(() => {
		breadcrumbs.set([
			{ label: 'Gebruikers', href: '/tools/users' },
			{ label: 'Gebruiker bewerken' }
		]);
		return () => breadcrumbs.clear();
	});
</script>

<h1 class="text-2xl font-bold text-gray-900">Gebruiker bewerken</h1>
<div class="mt-6">
	<AsyncContent resource={user} errorMessage="Gebruiker kon niet worden geladen.">
		{#snippet children(user)}
			<UserForm {user} mode="edit" submitLabel="Opslaan" onSubmit={handleEdit} />
		{/snippet}
	</AsyncContent>
</div>
