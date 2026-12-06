<script lang="ts">
	import type { UserGroupCategoryRoleDto } from '#lib/api/apiClient.ts';
	import { apiClient } from '#lib/api/client.ts';
	import { BlueAlert } from '#lib';
	import { AlertLevel } from '#lib/alert.ts';
	import Button from '#lib/components/common/Button.svelte';
	import FormField from '#lib/components/FormField.svelte';
	import { loadGroups, userGroups } from '#lib/content/editor/groups.svelte.ts';
	import { FormState } from '#lib/forms/formState.svelte.ts';
	import type { PageComponentSettingsProps } from '../registry';

	let { settings, onSave, onCancel }: PageComponentSettingsProps = $props();

	// Local copy so Cancel discards changes; seeded once from the incoming settings.
	// svelte-ignore state_referenced_locally
	let groupId = $state((settings.groupId as string | null) ?? '');
	// svelte-ignore state_referenced_locally
	let roleId = $state((settings.roleId as string | null) ?? '');
	// svelte-ignore state_referenced_locally
	let showPhoto = $state((settings.showPhoto as boolean | undefined) ?? true);
	// svelte-ignore state_referenced_locally
	let showRole = $state((settings.showRole as boolean | undefined) ?? true);

	const form = new FormState();
	let roles = $state<UserGroupCategoryRoleDto[]>([]);

	void loadGroups();

	const group = $derived(userGroups.list?.find((g) => g.id === groupId));

	// Roles belong to the group's category; reload them whenever the chosen group changes.
	$effect(() => {
		const categoryId = group?.userGroupCategoryId;
		if (!categoryId) {
			roles = [];
			return;
		}
		let cancelled = false;
		apiClient
			.rolesAll(categoryId)
			.then((result) => {
				if (cancelled) return;
				roles = result;
				if (roleId && !result.some((r) => r.id === roleId)) roleId = '';
			})
			.catch(() => {
				if (!cancelled) roles = [];
			});
		return () => {
			cancelled = true;
		};
	});

	function submit(event: SubmitEvent) {
		event.preventDefault();
		form.formError = null;
		form.fieldErrors = {};
		if (!groupId) {
			form.fieldErrors = { groupId: ['Kies een groep.'] };
			return;
		}
		onSave({ groupId, roleId: roleId || null, showPhoto, showRole });
	}
</script>

<form class="flex flex-col gap-4" onsubmit={submit}>
	{#if userGroups.error}
		<BlueAlert level={AlertLevel.Warning}>
			Je hebt geen rechten om groepen op te vragen; de huidige keuze blijft behouden.
		</BlueAlert>
	{/if}
	{#if form.formError}
		<BlueAlert level={AlertLevel.Danger}>{form.formError}</BlueAlert>
	{/if}

	<FormField label="Groep" errors={form.errorsFor('groupId')}>
		{#snippet children(invalid)}
			<select
				bind:value={groupId}
				disabled={!userGroups.list}
				class="rounded-md {invalid ? 'border-red-500' : 'border-gray-300'}"
			>
				<option value="">— Kies een groep —</option>
				{#if userGroups.list}
					{#each userGroups.list as option (option.id)}
						<option value={option.id}>{option.name} ({option.userGroupCategoryName})</option>
					{/each}
				{:else if groupId}
					<option value={groupId}>Huidige groep</option>
				{/if}
			</select>
		{/snippet}
	</FormField>

	<FormField label="Rol (optioneel)" errors={form.errorsFor('roleId')}>
		{#snippet children(invalid)}
			<select
				bind:value={roleId}
				disabled={!roles.length}
				class="rounded-md {invalid ? 'border-red-500' : 'border-gray-300'}"
			>
				<option value="">Alle leden</option>
				{#each roles as role (role.id)}
					<option value={role.id}>{role.namePlural}</option>
				{/each}
			</select>
		{/snippet}
	</FormField>

	<label class="flex items-center gap-2 text-sm text-gray-700">
		<input type="checkbox" bind:checked={showPhoto} class="rounded border-gray-300" />
		Profielfoto's tonen
	</label>
	<label class="flex items-center gap-2 text-sm text-gray-700">
		<input type="checkbox" bind:checked={showRole} class="rounded border-gray-300" />
		Rol tonen
	</label>

	<div class="flex justify-end gap-3">
		<Button type="button" variant="secondary" size="sm" onclick={onCancel}>Annuleren</Button>
		<Button type="submit" size="sm">Toepassen</Button>
	</div>
</form>
