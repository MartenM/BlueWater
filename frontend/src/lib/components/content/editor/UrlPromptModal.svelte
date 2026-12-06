<script lang="ts">
	import Button from '#lib/components/common/Button.svelte';
	import Modal from '#lib/components/common/Modal.svelte';
	import FormField from '#lib/components/FormField.svelte';
	import { FormState } from '#lib/forms/formState.svelte.ts';

	// Small single-field dialog used for inserting links and YouTube videos.
	let {
		title,
		label,
		placeholder = '',
		help = '',
		validate,
		onSubmit,
		onRemove
	}: {
		title: string;
		label: string;
		placeholder?: string;
		help?: string;
		/** Returns an error message, or null when the value is acceptable. */
		validate: (value: string) => string | null;
		onSubmit: (value: string) => void;
		/** When set, a "remove" button is shown (e.g. to unset an existing link). */
		onRemove?: () => void;
	} = $props();

	let dialog = $state<HTMLDialogElement>();
	let value = $state('');
	const form = new FormState();

	export function open(initial = '') {
		value = initial;
		form.fieldErrors = {};
		dialog?.showModal();
	}

	function submit(event: SubmitEvent) {
		event.preventDefault();
		const problem = validate(value);
		if (problem) {
			form.fieldErrors = { value: [problem] };
			return;
		}
		dialog?.close();
		onSubmit(value.trim());
	}
</script>

<Modal bind:dialog maxWidth="max-w-md">
	<form class="flex flex-col gap-4 p-6" onsubmit={submit}>
		<h2 class="text-lg font-semibold text-gray-900">{title}</h2>
		<FormField {label} errors={form.errorsFor('value')}>
			{#snippet children(invalid)}
				<!-- svelte-ignore a11y_autofocus -->
				<input
					type="text"
					bind:value
					{placeholder}
					autofocus
					class="rounded-md {invalid ? 'border-red-500' : 'border-gray-300'}"
				/>
			{/snippet}
		</FormField>
		{#if help}<p class="-mt-2 text-xs text-gray-500">{help}</p>{/if}
		<div class="flex justify-between gap-3">
			<div>
				{#if onRemove}
					<Button
						type="button"
						variant="secondary"
						size="sm"
						onclick={() => {
							dialog?.close();
							onRemove?.();
						}}
					>
						Verwijderen
					</Button>
				{/if}
			</div>
			<div class="flex gap-3">
				<Button type="button" variant="secondary" size="sm" onclick={() => dialog?.close()}>
					Annuleren
				</Button>
				<Button type="submit" size="sm">Invoegen</Button>
			</div>
		</div>
	</form>
</Modal>
