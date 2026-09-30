<script lang="ts">
	import { resolve } from '$app/paths';
	import { X } from '@lucide/svelte';
	import { apiClient } from '$lib/api/client';
	import {
		BluePermission,
		ModerationStatus,
		ProposePhotoTitleRequest,
		TagPhotoRequest,
		type ITaggedMemberDto
	} from '$lib/api/apiClient';
	import { session } from '$lib/auth/session.svelte';
	import { AlertLevel } from '$lib/alert';
	import { FormState } from '$lib/forms/formState.svelte';
	import { apiErrorMessage } from '$lib/gallery';
	import BlueAlert from '../BlueAlert.svelte';
	import FormField from '../FormField.svelte';
	import MemberPicker from '../MemberPicker.svelte';
	import BlueForm from '../common/BlueForm.svelte';
	import Button from '../common/Button.svelte';
	import ConfirmDialog from '../common/ConfirmDialog.svelte';

	let {
		photoId,
		tags,
		myTagStatus,
		onChanged
	}: {
		photoId: string;
		tags: ITaggedMemberDto[];
		myTagStatus: ModerationStatus | undefined;
		onChanged: () => Promise<void>;
	} = $props();

	// Mirrors the backend's GalleryVisibility.CanSeeMemberContent.
	const canSeeMembers = $derived(
		session.hasPermission(BluePermission.GalleryView) ||
			session.hasPermission(BluePermission.GalleryModerate) ||
			session.hasPermission(BluePermission.GalleryManage)
	);
	const canTag = $derived(session.hasPermission(BluePermission.GalleryTag));
	const canModerate = $derived(session.hasPermission(BluePermission.GalleryModerate));

	let feedback = $state<{ level: AlertLevel; message: string } | null>(null);
	let busy = $state(false);
	let otherMemberId = $state<string | null>(null);
	let untagTarget = $state<ITaggedMemberDto | null>(null);
	let untagDialog = $state<HTMLDialogElement>();

	let titleText = $state('');
	const titleForm = new FormState();

	async function run(action: () => Promise<void>, success: string) {
		busy = true;
		feedback = null;
		try {
			await action();
			feedback = { level: AlertLevel.Success, message: success };
			await onChanged();
		} catch (e) {
			feedback = {
				level: AlertLevel.Danger,
				message: apiErrorMessage(e, 'Er ging iets mis. Probeer het later opnieuw.')
			};
		} finally {
			busy = false;
		}
	}

	function tagMember(userId: string) {
		return run(
			() => apiClient.tagPhoto(photoId, new TagPhotoRequest({ userId })),
			'Gekoppeld, wacht op goedkeuring.'
		);
	}

	function tagMyself() {
		if (!session.user) return;
		return tagMember(session.user.id);
	}

	// MemberPicker is single-select; tag as soon as a member is picked, then reset for the next one.
	$effect(() => {
		const userId = otherMemberId;
		if (!userId) return;
		otherMemberId = null;
		tagMember(userId);
	});

	function removeMyTag() {
		return run(() => apiClient.removeOwnPhotoTag(photoId), 'Je tag is verwijderd.');
	}

	function confirmUntag(member: ITaggedMemberDto) {
		untagTarget = member;
		untagDialog?.showModal();
	}

	function untag() {
		const member = untagTarget;
		if (!member) return;
		return run(
			() => apiClient.removePhotoTag(photoId, member.userId),
			`${member.fullname} is ontkoppeld.`
		);
	}

	async function proposeTitle() {
		await apiClient.proposePhotoTitle(photoId, new ProposePhotoTitleRequest({ text: titleText }));
		titleText = '';
		feedback = { level: AlertLevel.Success, message: 'Titel voorgesteld, wacht op goedkeuring.' };
	}
</script>

{#if canSeeMembers}
	<section class="mt-6" aria-labelledby="photo-tags-heading">
		<h2 id="photo-tags-heading" class="text-sm font-semibold text-gray-900">Op deze foto</h2>
		{#if tags.length === 0}
			<p class="mt-1 text-sm text-gray-500">Nog niemand gekoppeld.</p>
		{:else}
			<ul class="mt-2 flex flex-wrap gap-2">
				{#each tags as member (member.userId)}
					<li
						class="inline-flex items-center gap-1 rounded-md bg-gray-100 px-2 py-1 text-sm text-gray-800"
					>
						<a href={resolve('/profile/[id]', { id: member.userId })} class="hover:underline">
							{member.fullname}
						</a>
						{#if canModerate}
							<button
								type="button"
								onclick={() => confirmUntag(member)}
								disabled={busy}
								class="rounded text-gray-500 hover:text-red-600 disabled:opacity-60"
								aria-label="{member.fullname} ontkoppelen"
							>
								<X class="size-3.5" aria-hidden="true" />
							</button>
						{/if}
					</li>
				{/each}
			</ul>
		{/if}
	</section>
{/if}

{#if canTag}
	<section class="mt-6 flex flex-col gap-4 border-t border-gray-200 pt-6">
		<div class="flex flex-wrap items-center gap-3">
			{#if myTagStatus}
				{#if myTagStatus === ModerationStatus.Pending}
					<span class="text-sm text-gray-600">Je tag wacht op goedkeuring.</span>
				{/if}
				<Button variant="secondary" size="sm" onclick={removeMyTag} disabled={busy}>
					Verwijder mijn tag
				</Button>
			{:else}
				<Button size="sm" onclick={tagMyself} disabled={busy}>Ik sta op deze foto!</Button>
			{/if}
		</div>

		<div class="max-w-sm">
			<span class="text-sm font-medium text-gray-700">Koppel ander lid</span>
			<div class="mt-1">
				<MemberPicker
					bind:value={otherMemberId}
					disabled={busy}
					search={(term) => apiClient.searchGalleryMembers(term)}
				/>
			</div>
		</div>

		<div class="max-w-sm">
			<BlueForm form={titleForm} submitLabel="Titel voorstellen" onsubmit={proposeTitle}>
				<FormField label="Titel" errors={titleForm.errorsFor('text')}>
					{#snippet children(invalid)}
						<input
							type="text"
							bind:value={titleText}
							maxlength="200"
							class="rounded-md text-sm {invalid ? 'border-red-400' : 'border-gray-300'}"
						/>
					{/snippet}
				</FormField>
			</BlueForm>
		</div>
	</section>
{/if}

{#if feedback}
	<div class="mt-4">
		<BlueAlert level={feedback.level}>{feedback.message}</BlueAlert>
	</div>
{/if}

<ConfirmDialog
	bind:dialog={untagDialog}
	message="Weet je zeker dat je {untagTarget?.fullname ??
		'dit lid'} van deze foto wilt ontkoppelen?"
	confirmLabel="Ontkoppelen"
	onConfirm={untag}
/>
