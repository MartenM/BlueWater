<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import {
		ConfirmDialog,
		Button,
		MailTemplateForm,
		breadcrumbs,
		AsyncContent,
		resource
	} from '#lib';
	import { MailTemplateKind } from '#lib/api/apiClient.ts';
	import type { UpsertMailTemplateRequest } from '#lib/api/apiClient.ts';
	import { apiClient } from '#lib/api/client.ts';
	import type { PageProps } from './$types';

	let { params }: PageProps = $props();

	let deleteDialog = $state<HTMLDialogElement>();

	const templateResource = resource(async () => {
		const [template, layouts, senders] = await Promise.all([
			apiClient.mailTemplatesGET(params.id),
			apiClient.mailLayoutsAll(),
			apiClient.senders()
		]);
		return { template, layouts, senders };
	});

	$effect(() => {
		const template = templateResource.data?.template;
		if (template) {
			breadcrumbs.set([
				{ label: 'Mail', href: '/tools/mail' },
				{ label: "Sjabloon's", href: '/tools/mail/templates' },
				{ label: template.name }
			]);
		}
		return () => breadcrumbs.clear();
	});

	async function handleEdit(request: UpsertMailTemplateRequest) {
		const template = await apiClient.mailTemplatesPUT(params.id, request);
		if (templateResource.data) templateResource.data.template = template;
	}

	async function handleDelete() {
		await apiClient.mailTemplatesDELETE(params.id);
		goto(resolve('/tools/mail/templates'));
	}
</script>

<AsyncContent resource={templateResource} errorMessage="Sjabloon kon niet worden geladen.">
	{#snippet children({ template, layouts, senders })}
		<div class="flex items-start justify-between">
			<h1 class="text-2xl font-bold text-gray-900">{template.name}</h1>
			{#if template.kind === MailTemplateKind.Mailing}
				<Button variant="danger" size="sm" onclick={() => deleteDialog?.showModal()}>
					Verwijderen
				</Button>
			{:else}
				<p class="text-xs text-gray-400">Transactionele sjablonen kunnen niet worden verwijderd.</p>
			{/if}
		</div>

		<ConfirmDialog
			bind:dialog={deleteDialog}
			message="Weet je zeker dat je '{template.name}' wil verwijderen?"
			confirmLabel="Verwijderen"
			onConfirm={handleDelete}
		/>

		<div class="mt-6">
			<MailTemplateForm
				{template}
				{layouts}
				{senders}
				submitLabel="Opslaan"
				onSubmit={handleEdit}
			/>
		</div>
	{/snippet}
</AsyncContent>
