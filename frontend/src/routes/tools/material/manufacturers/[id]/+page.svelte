<script lang="ts">
	import { resolve } from '$app/paths';
	import { goto } from '$app/navigation';
	import {
		PageHeader,
		HasPermission,
		ConfirmDialog,
		Button,
		breadcrumbs,
		AsyncContent,
		resource
	} from '#lib';
	import { BluePermission } from '#lib/api/apiClient.ts';
	import { apiClient } from '#lib/api/client.ts';
	import type { PageProps } from './$types';

	let { params }: PageProps = $props();

	let deleteDialog = $state<HTMLDialogElement>();

	const manufacturerResource = resource(() => apiClient.manufacturersGET(params.id));

	$effect(() => {
		const manufacturer = manufacturerResource.data;
		if (manufacturer) {
			breadcrumbs.set([
				{ label: 'Materiaal', href: '/tools/material' },
				{ label: 'Fabrikanten', href: '/tools/material/manufacturers' },
				{ label: manufacturer.name }
			]);
		}
		return () => breadcrumbs.clear();
	});

	async function handleDelete() {
		await apiClient.manufacturersDELETE(params.id);
		goto(resolve('/tools/material/manufacturers'));
	}
</script>

<AsyncContent resource={manufacturerResource} errorMessage="Fabrikant kon niet worden geladen.">
	{#snippet children(manufacturer)}
		<PageHeader title={manufacturer.name}>
			{#snippet actions()}
				<HasPermission permission={BluePermission.MaterialModify}>
					<div class="flex gap-3">
						<Button
							href={resolve('/tools/material/manufacturers/[id]/edit', { id: params.id })}
							variant="secondary"
							size="sm"
						>
							Bewerken
						</Button>
						<Button variant="danger" size="sm" onclick={() => deleteDialog?.showModal()}>
							Verwijderen
						</Button>
					</div>
				</HasPermission>
			{/snippet}
		</PageHeader>

		<ConfirmDialog
			bind:dialog={deleteDialog}
			message="Weet je zeker dat je '{manufacturer.name}' wil verwijderen?"
			confirmLabel="Verwijderen"
			onConfirm={handleDelete}
		/>
	{/snippet}
</AsyncContent>
