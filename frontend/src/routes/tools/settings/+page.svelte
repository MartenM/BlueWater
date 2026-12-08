<script lang="ts">
	import { AsyncContent, BlueAlert, breadcrumbs, resource, session } from '#lib';
	import { AlertLevel } from '#lib/alert.ts';
	import { BluePermission, UpdateSiteSettingsRequest } from '#lib/api/apiClient.ts';
	import { apiClient } from '#lib/api/client.ts';
	import BlueForm from '#lib/components/common/BlueForm.svelte';
	import FormField from '#lib/components/FormField.svelte';
	import { FormState } from '#lib/forms/formState.svelte.ts';

	// Plain object so the fields stay deeply reactive for binding.
	const settings = resource(async () => ({ ...(await apiClient.getSiteSettings()) }));
	const form = new FormState();
	let saved = $state(false);

	const canModify = $derived(session.hasPermission(BluePermission.AdminModifySettings));

	$effect(() => {
		breadcrumbs.set([{ label: 'Instellingen' }]);
		return () => breadcrumbs.clear();
	});

	const inputClass = (invalid: boolean) =>
		`w-32 rounded-md focus:border-primary focus:ring-primary disabled:bg-gray-100 ${invalid ? 'border-red-400' : 'border-gray-300'}`;

	async function handleSave() {
		const current = settings.data!;
		saved = false;
		const result = await apiClient.updateSiteSettings(new UpdateSiteSettingsRequest(current));
		settings.data = { ...result };
		saved = true;
	}
</script>

<div class="max-w-2xl">
	<h1 class="text-2xl font-bold text-gray-900">Instellingen</h1>
	<p class="mt-2 text-sm text-gray-600">Technische instellingen van de site.</p>

	{#if !canModify}
		<div class="mt-4">
			<BlueAlert level={AlertLevel.Info}>Je kunt deze instellingen alleen bekijken.</BlueAlert>
		</div>
	{/if}

	<AsyncContent resource={settings} errorMessage="Instellingen konden niet worden geladen.">
		{#snippet children(current)}
			<!-- A disabled fieldset also disables the submit button for view-only users. -->
			<fieldset class="mt-6" disabled={!canModify}>
				<BlueForm {form} submitLabel="Opslaan" onsubmit={handleSave}>
					<div class="flex flex-col gap-4">
						<label class="flex items-center gap-2">
							<input
								type="checkbox"
								bind:checked={current.loginEnabled}
								class="rounded border-gray-300 text-primary focus:ring-primary"
							/>
							<span class="text-sm font-medium text-gray-700">Inloggen ingeschakeld</span>
						</label>
						{#each form.errorsFor('loginEnabled') as message (message)}
							<span class="text-sm text-red-600">{message}</span>
						{/each}

						<h2 class="mt-2 text-lg font-semibold text-gray-900">Materiaalplanner</h2>
						<div class="flex gap-4">
							<FormField label="Eerste uur" errors={form.errorsFor('materialPlannerStartHour')}>
								{#snippet children(invalid)}
									<input
										type="number"
										min="0"
										max="23"
										required
										bind:value={current.materialPlannerStartHour}
										class={inputClass(invalid)}
									/>
								{/snippet}
							</FormField>
							<FormField label="Laatste uur" errors={form.errorsFor('materialPlannerEndHour')}>
								{#snippet children(invalid)}
									<input
										type="number"
										min="1"
										max="24"
										required
										bind:value={current.materialPlannerEndHour}
										class={inputClass(invalid)}
									/>
								{/snippet}
							</FormField>
						</div>
					</div>
				</BlueForm>
			</fieldset>
			{#if saved}
				<div class="mt-4">
					<BlueAlert level={AlertLevel.Success}>Instellingen opgeslagen.</BlueAlert>
				</div>
			{/if}
		{/snippet}
	</AsyncContent>
</div>
