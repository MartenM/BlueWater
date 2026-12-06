<script lang="ts">
	import { untrack } from 'svelte';
	import { UpsertAlbumRequest } from '#lib/api/apiClient.ts';
	import type { AlbumDto } from '#lib/api/apiClient.ts';
	import { AlertLevel } from '#lib/alert.ts';
	import { FormState } from '#lib/forms/formState.svelte.ts';
	import BlueForm from '../common/BlueForm.svelte';
	import ConfirmDialog from '../common/ConfirmDialog.svelte';
	import BlueAlert from '../BlueAlert.svelte';
	import FormField from '../FormField.svelte';
	import AgendaItemPicker from '../AgendaItemPicker.svelte';

	let {
		album,
		submitLabel,
		onSubmit
	}: {
		album?: AlbumDto;
		submitLabel: string;
		onSubmit: (request: UpsertAlbumRequest) => Promise<void>;
	} = $props();

	// Album dates are DateOnly values that arrive as UTC midnight, so read them back in UTC.
	function toInputValue(date: Date | undefined): string {
		return date ? date.toISOString().slice(0, 10) : '';
	}

	// The generated client serialises dates with local getters, so build a local-midnight Date.
	function fromInputValue(value: string): Date | undefined {
		if (!value) return undefined;
		const [year, month, day] = value.split('-').map(Number);
		return new Date(year, month - 1, day);
	}

	let title = $state(untrack(() => album?.title) ?? '');
	let date = $state(toInputValue(untrack(() => album?.date)));
	let isPublic = $state(untrack(() => album?.isPublic) ?? false);
	let agendaItemId = $state<string | null>(untrack(() => album?.agendaItemId) ?? null);
	let publicDialog = $state<HTMLDialogElement>();
	let publicConfirmed = false;
	const form = new FormState();

	function handlePublicChange(event: Event) {
		if (!(event.currentTarget as HTMLInputElement).checked) return;
		publicConfirmed = false;
		publicDialog?.showModal();
	}

	// Cancelling (button, Escape or backdrop click) closes the dialog without confirming.
	$effect(() => {
		const dialog = publicDialog;
		if (!dialog) return;
		const onClose = () => {
			if (!publicConfirmed) isPublic = false;
		};
		dialog.addEventListener('close', onClose);
		return () => dialog.removeEventListener('close', onClose);
	});
</script>

<BlueForm
	{form}
	{submitLabel}
	onsubmit={() =>
		onSubmit(
			new UpsertAlbumRequest({
				title,
				date: fromInputValue(date),
				isPublic,
				agendaItemId: agendaItemId ?? undefined
			})
		)}
>
	<FormField label="Titel" errors={form.errorsFor('title')}>
		{#snippet children(invalid)}
			<input
				type="text"
				required
				bind:value={title}
				class="rounded-md focus:border-primary focus:ring-primary {invalid
					? 'border-red-400'
					: 'border-gray-300'}"
			/>
		{/snippet}
	</FormField>

	<FormField label="Datum" errors={form.errorsFor('date')}>
		{#snippet children(invalid)}
			<input
				type="date"
				bind:value={date}
				class="rounded-md focus:border-primary focus:ring-primary {invalid
					? 'border-red-400'
					: 'border-gray-300'}"
			/>
			<span class="text-xs text-gray-500">Leeg = datum van de foto's</span>
		{/snippet}
	</FormField>

	<FormField label="Agenda-item (optioneel)" errors={form.errorsFor('agendaItemId')}>
		{#snippet children(invalid)}
			<AgendaItemPicker
				bind:value={agendaItemId}
				selectedTitle={untrack(() => album?.agendaItemTitle) ?? null}
				{invalid}
			/>
		{/snippet}
	</FormField>

	<label class="flex items-center gap-2">
		<input
			type="checkbox"
			bind:checked={isPublic}
			onchange={handlePublicChange}
			class="rounded border-gray-300 text-primary focus:ring-primary"
		/>
		<span class="text-sm font-medium text-gray-700">Openbaar</span>
	</label>

	{#if isPublic}
		<BlueAlert level={AlertLevel.Warning}>
			Dit album is openbaar: iedereen op het internet kan de foto's zien, ook zonder in te loggen.
		</BlueAlert>
	{/if}
</BlueForm>

<ConfirmDialog
	bind:dialog={publicDialog}
	message="Let op: je maakt dit album openbaar voor het hele internet!"
	confirmLabel="Openbaar maken"
	onConfirm={() => (publicConfirmed = true)}
/>
