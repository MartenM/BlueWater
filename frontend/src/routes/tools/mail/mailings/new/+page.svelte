<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { PageHeader, MailingForm, breadcrumbs, AsyncContent, resource } from '#lib';
	import { MailTemplateKind } from '#lib/api/apiClient.ts';
	import type { UpsertMailingRequest } from '#lib/api/apiClient.ts';
	import { apiClient } from '#lib/api/client.ts';

	const options = resource(async () => {
		const [senders, templates, layouts] = await Promise.all([
			apiClient.senders(),
			apiClient.mailTemplatesAll(MailTemplateKind.Mailing),
			apiClient.mailLayoutsAll()
		]);
		return { senders, templates, layouts };
	});

	$effect(() => {
		breadcrumbs.set([
			{ label: 'Mail', href: '/tools/mail' },
			{ label: 'Mailings', href: '/tools/mail/mailings' },
			{ label: 'Nieuw' }
		]);
		return () => breadcrumbs.clear();
	});

	async function handleCreate(request: UpsertMailingRequest) {
		const created = await apiClient.mailingsPOST(request);
		goto(resolve('/tools/mail/mailings/[id]', { id: created.id }));
	}
</script>

<PageHeader title="Nieuwe mailing" />

<AsyncContent resource={options} errorMessage="Gegevens konden niet worden geladen.">
	{#snippet children({ senders, templates, layouts })}
		<div>
			<MailingForm {senders} {templates} {layouts} submitLabel="Aanmaken" onSubmit={handleCreate} />
		</div>
	{/snippet}
</AsyncContent>
