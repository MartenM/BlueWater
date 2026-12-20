<script lang="ts">
	import { untrack } from 'svelte';
	import { UpsertEquipmentTypeRequest } from '#lib/api/apiClient.ts';
	import { FormState } from '#lib/forms/formState.svelte.ts';
	import type { EquipmentTypeDto } from '#lib/api/apiClient.ts';
	import { BlueForm } from '#lib';
	import FormField from './FormField.svelte';

	let {
		equipmentType,
		submitLabel,
		onSubmit
	}: {
		equipmentType?: EquipmentTypeDto;
		submitLabel: string;
		onSubmit: (request: UpsertEquipmentTypeRequest) => Promise<void>;
	} = $props();

	let code = $state(untrack(() => equipmentType?.code) ?? '');
	let name = $state(untrack(() => equipmentType?.name) ?? '');
	let scull = $state(untrack(() => equipmentType?.scull) ?? false);
	let coxed = $state(untrack(() => equipmentType?.coxed) ?? false);
	let rowersCount = $state(untrack(() => equipmentType?.rowersCount) ?? 1);
	let showInMaterialPlanner = $state(untrack(() => equipmentType?.showInMaterialPlanner) ?? true);
	let showInOutingPlanner = $state(untrack(() => equipmentType?.showInOutingPlanner) ?? true);
	const form = new FormState();
</script>

<BlueForm
	{form}
	{submitLabel}
	onsubmit={() =>
		onSubmit(
			new UpsertEquipmentTypeRequest({
				code,
				name,
				scull,
				coxed,
				rowersCount,
				showInMaterialPlanner,
				showInOutingPlanner
			})
		)}
>
	<FormField label="Code" errors={form.errorsFor('code')}>
		{#snippet children(invalid)}
			<input
				type="text"
				required
				bind:value={code}
				class="rounded-md focus:border-primary focus:ring-primary {invalid
					? 'border-red-400'
					: 'border-gray-300'}"
			/>
		{/snippet}
	</FormField>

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

	<FormField label="Aantal roeiers" errors={form.errorsFor('rowersCount')}>
		{#snippet children(invalid)}
			<input
				type="number"
				min="0"
				required
				bind:value={rowersCount}
				class="w-24 rounded-md focus:border-primary focus:ring-primary {invalid
					? 'border-red-400'
					: 'border-gray-300'}"
			/>
		{/snippet}
	</FormField>

	<div class="flex flex-col gap-2">
		<label class="flex items-center gap-2 text-sm text-gray-700">
			<input
				type="checkbox"
				bind:checked={showInMaterialPlanner}
				class="rounded text-primary focus:ring-primary"
			/>
			Tonen in Materiaalplanner
		</label>
		<label class="flex items-center gap-2 text-sm text-gray-700">
			<input
				type="checkbox"
				bind:checked={showInOutingPlanner}
				class="rounded text-primary focus:ring-primary"
			/>
			Tonen in Outing Planner
		</label>
		<label class="flex items-center gap-2 text-sm text-gray-700">
			<input type="checkbox" bind:checked={scull} class="rounded text-primary focus:ring-primary" />
			Scull
		</label>
		<label class="flex items-center gap-2 text-sm text-gray-700">
			<input type="checkbox" bind:checked={coxed} class="rounded text-primary focus:ring-primary" />
			Met stuurman
		</label>
	</div>
</BlueForm>
