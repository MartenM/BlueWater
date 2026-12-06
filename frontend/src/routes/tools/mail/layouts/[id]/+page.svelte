<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import {
		ConfirmDialog,
		Button,
		FormField,
		BlueForm,
		breadcrumbs,
		AsyncContent,
		resource
	} from '#lib';
	import { UpsertMailLayoutRequest } from '#lib/api/apiClient.ts';
	import { apiClient } from '#lib/api/client.ts';
	import { FormState } from '#lib/forms/formState.svelte.ts';
	import type { PageProps } from './$types';

	let { params }: PageProps = $props();

	let deleteDialog = $state<HTMLDialogElement>();

	let name = $state('');
	let headerHtml = $state('');
	let footerHtml = $state('');
	let isDefault = $state(false);
	const form = new FormState();

	const layoutResource = resource(async () => {
		const layout = await apiClient.mailLayoutsGET(params.id);
		name = layout.name;
		headerHtml = layout.headerHtml;
		footerHtml = layout.footerHtml;
		isDefault = layout.isDefault;
		return layout;
	});

	$effect(() => {
		const layout = layoutResource.data;
		if (layout) {
			breadcrumbs.set([
				{ label: 'Mail', href: '/tools/mail' },
				{ label: 'Layouts', href: '/tools/mail/layouts' },
				{ label: layout.name }
			]);
		}
		return () => breadcrumbs.clear();
	});

	async function handleEdit() {
		await form.submit(async () => {
			layoutResource.data = await apiClient.mailLayoutsPUT(
				params.id,
				new UpsertMailLayoutRequest({ name, headerHtml, footerHtml, isDefault })
			);
		});
	}

	async function handleDelete() {
		await apiClient.mailLayoutsDELETE(params.id);
		goto(resolve('/tools/mail/layouts'));
	}
</script>

<AsyncContent resource={layoutResource} errorMessage="Layout kon niet worden geladen.">
	{#snippet children(layout)}
		<div class="flex items-start justify-between">
			<h1 class="text-2xl font-bold text-gray-900">{layout.name}</h1>
			<Button variant="danger" size="sm" onclick={() => deleteDialog?.showModal()}>
				Verwijderen
			</Button>
		</div>

		<ConfirmDialog
			bind:dialog={deleteDialog}
			message="Weet je zeker dat je '{layout.name}' wil verwijderen?"
			confirmLabel="Verwijderen"
			onConfirm={handleDelete}
		/>

		<div class="mt-6 max-w-2xl">
			<BlueForm {form} submitLabel="Opslaan" onsubmit={handleEdit}>
				<FormField label="Naam" errors={form.errorsFor('name')}>
					{#snippet children(invalid)}
						<input
							type="text"
							required
							bind:value={name}
							class="rounded-md focus:border-primary focus:ring-primary {invalid
								? 'border-red-400'
								: 'border-gray-300'}"
						/>
					{/snippet}
				</FormField>
				<FormField label="Header HTML" errors={form.errorsFor('headerHtml')}>
					{#snippet children(invalid)}
						<textarea
							rows="6"
							bind:value={headerHtml}
							class="rounded-md font-mono text-sm focus:border-primary focus:ring-primary {invalid
								? 'border-red-400'
								: 'border-gray-300'}"></textarea>
					{/snippet}
				</FormField>
				<FormField label="Footer HTML" errors={form.errorsFor('footerHtml')}>
					{#snippet children(invalid)}
						<textarea
							rows="6"
							bind:value={footerHtml}
							class="rounded-md font-mono text-sm focus:border-primary focus:ring-primary {invalid
								? 'border-red-400'
								: 'border-gray-300'}"></textarea>
					{/snippet}
				</FormField>
				<label class="flex items-center gap-2">
					<input
						type="checkbox"
						bind:checked={isDefault}
						class="rounded border-gray-300 text-primary focus:ring-primary"
					/>
					<span class="text-sm font-medium text-gray-700">Standaard layout</span>
				</label>
			</BlueForm>
		</div>
	{/snippet}
</AsyncContent>
