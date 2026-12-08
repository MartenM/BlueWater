<script lang="ts">
	import { untrack } from 'svelte';
	import { FeaturedContentType, UpsertFeaturedPinRequest } from '#lib/api/apiClient.ts';
	import type { FeaturedPinDto } from '#lib/api/apiClient.ts';
	import { featuredTypeLabels, fromDateTimeLocal, toDateTimeLocal } from '#lib/featured.ts';
	import { FormState } from '#lib/forms/formState.svelte.ts';
	import BlueForm from './common/BlueForm.svelte';
	import FormField from './FormField.svelte';
	import FeaturedContentPicker from './FeaturedContentPicker.svelte';

	let {
		pin,
		submitLabel,
		onSubmit
	}: {
		pin?: FeaturedPinDto;
		submitLabel: string;
		onSubmit: (request: UpsertFeaturedPinRequest) => Promise<void>;
	} = $props();

	let contentType = $state(untrack(() => pin?.contentType) ?? FeaturedContentType.NewsPost);
	let contentId = $state(untrack(() => pin?.contentId) ?? '');
	let startsAt = $state(toDateTimeLocal(untrack(() => pin?.startsAt)));
	let expiresAt = $state(toDateTimeLocal(untrack(() => pin?.expiresAt)));
	let sortOrder = $state(untrack(() => pin?.sortOrder) ?? 0);
	const form = new FormState();

	const inputClass = (invalid: boolean) =>
		`rounded-md focus:border-primary focus:ring-primary ${invalid ? 'border-red-400' : 'border-gray-300'}`;

	function handleTypeChange() {
		contentId = '';
	}
</script>

<BlueForm
	{form}
	{submitLabel}
	onsubmit={() =>
		onSubmit(
			new UpsertFeaturedPinRequest({
				contentType,
				contentId,
				startsAt: fromDateTimeLocal(startsAt),
				expiresAt: fromDateTimeLocal(expiresAt),
				sortOrder
			})
		)}
>
	<FormField label="Soort" errors={form.errorsFor('contentType')}>
		{#snippet children(invalid)}
			<select bind:value={contentType} onchange={handleTypeChange} class={inputClass(invalid)}>
				{#each Object.values(FeaturedContentType) as type (type)}
					<option value={type}>{featuredTypeLabels[type]}</option>
				{/each}
			</select>
		{/snippet}
	</FormField>

	{#key contentType}
		<FeaturedContentPicker
			type={contentType}
			bind:contentId
			selectedTitle={pin?.contentType === contentType ? pin?.contentTitle : undefined}
			errors={form.errorsFor('contentId')}
		/>
	{/key}

	<div class="grid gap-4 sm:grid-cols-2">
		<FormField label="Zichtbaar vanaf" errors={form.errorsFor('startsAt')}>
			{#snippet children(invalid)}
				<input type="datetime-local" bind:value={startsAt} class={inputClass(invalid)} />
			{/snippet}
		</FormField>
		<FormField label="Verloopt op" errors={form.errorsFor('expiresAt')}>
			{#snippet children(invalid)}
				<input type="datetime-local" bind:value={expiresAt} class={inputClass(invalid)} />
			{/snippet}
		</FormField>
	</div>
	<p class="-mt-2 text-sm text-gray-500">
		Laat leeg voor direct en zonder einddatum. Na het verlopen toont de homepage automatisch de
		nieuwste items.
	</p>

	<FormField label="Volgorde" errors={form.errorsFor('sortOrder')}>
		{#snippet children(invalid)}
			<input
				type="number"
				min="0"
				required
				bind:value={sortOrder}
				class="w-32 {inputClass(invalid)}"
			/>
		{/snippet}
	</FormField>
</BlueForm>
