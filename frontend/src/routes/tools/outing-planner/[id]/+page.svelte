<script lang="ts">
	import { onMount } from 'svelte';
	import { resolve } from '$app/paths';
	import { goto } from '$app/navigation';
	import {
		ConfirmDialog,
		Button,
		breadcrumbs,
		OutingRosterManager,
		OutingChangelogList,
		MemberPicker,
		BlueAlert,
		AsyncContent,
		resource
	} from '#lib';
	import { InviteParticipantRequest } from '#lib/api/apiClient.ts';
	import { AlertLevel } from '#lib/alert.ts';
	import { apiClient } from '#lib/api/client.ts';
	import { dateKey } from '#lib/constants/availability.ts';
	import { extractApiError } from '#lib/forms/apiError.ts';
	import type { PageProps } from './$types';

	let { params }: PageProps = $props();

	const outingResource = resource(async () => {
		const [outing, changelog] = await Promise.all([
			apiClient.outingsGET(params.id),
			apiClient.changelog(params.id)
		]);
		return { outing, changelog };
	});
	const outing = $derived(outingResource.data?.outing);
	let actionError = $state<string | null>(null);
	let busy = $state(false);
	let now = $state(new Date());
	let bookBoatBusy = $state(false);
	let bookBoatError = $state<string | null>(null);

	let deleteDialog = $state<HTMLDialogElement>();
	let didNotHappenDialog = $state<HTMLDialogElement>();

	let inviteUserId = $state<string | null>(null);
	let inviteBusy = $state(false);
	let inviteError = $state<string | null>(null);

	const outingHasPassed = $derived(!!outing && outing.outingDate.getTime() <= now.getTime());

	const refresh = () => outingResource.reload();

	onMount(() => {
		const timer = setInterval(() => (now = new Date()), 30000);
		return () => clearInterval(timer);
	});

	$effect(() => {
		if (outing) {
			breadcrumbs.set([
				{ label: 'Outing Planner', href: '/tools/outing-planner' },
				{
					label: outing.userGroupInstanceName,
					href: `/tools/outing-planner/instance/${outing.userGroupInstanceId}`
				},
				{ label: outing.outingDate.toLocaleDateString('nl-NL') }
			]);
		}
		return () => breadcrumbs.clear();
	});

	async function handleConfirm() {
		busy = true;
		actionError = null;
		try {
			await apiClient.confirm(params.id);
			await refresh();
		} catch {
			actionError = 'Bevestigen is mislukt. Probeer het later opnieuw.';
		} finally {
			busy = false;
		}
	}

	async function handleDidNotHappen() {
		busy = true;
		actionError = null;
		try {
			await apiClient.didNotHappen(params.id);
			goto(
				resolve('/tools/outing-planner/instance/[instanceId]', {
					instanceId: outing!.userGroupInstanceId
				})
			);
		} catch {
			actionError = 'Bijwerken is mislukt. Probeer het later opnieuw.';
			busy = false;
		}
	}

	async function handleInvite() {
		if (!inviteUserId) return;
		inviteBusy = true;
		inviteError = null;
		try {
			await apiClient.invite(params.id, new InviteParticipantRequest({ userId: inviteUserId }));
			inviteUserId = null;
			await refresh();
		} catch {
			inviteError = 'Uitnodigen is mislukt. Probeer het later opnieuw.';
		} finally {
			inviteBusy = false;
		}
	}

	async function handleBookBoat() {
		bookBoatBusy = true;
		bookBoatError = null;
		try {
			const outing = await apiClient.bookBoat(params.id);
			if (outingResource.data) outingResource.data.outing = outing;
		} catch (e) {
			bookBoatError = extractApiError(e).formError ?? 'Reserveren is mislukt.';
		} finally {
			bookBoatBusy = false;
		}
	}

	async function handleDelete() {
		await apiClient.outingsDELETE(params.id);
		goto(
			resolve('/tools/outing-planner/instance/[instanceId]', {
				instanceId: outing!.userGroupInstanceId
			})
		);
	}
</script>

<AsyncContent resource={outingResource} errorMessage="Outing kon niet worden geladen.">
	{#snippet children({ outing, changelog })}
		<div class="flex items-start justify-between">
			<div>
				<h1 class="text-2xl font-bold text-gray-900">
					{outing.outingDate.toLocaleString('nl-NL', { dateStyle: 'full', timeStyle: 'short' })}
				</h1>
				<p class="text-sm text-gray-500">{outing.userGroupInstanceName}</p>
			</div>
			{#if !outing.confirmed}
				<div class="flex gap-3">
					<Button
						href={resolve('/tools/outing-planner/[id]/edit', { id: params.id })}
						variant="secondary"
						size="sm"
					>
						Bewerken
					</Button>
					<Button variant="danger" size="sm" onclick={() => deleteDialog?.showModal()}>
						Verwijderen
					</Button>
				</div>
			{/if}
		</div>

		{#if outing.confirmed}
			<span
				class="mt-2 inline-flex items-center rounded-full bg-green-100 px-2 py-0.5 text-xs font-medium text-green-800"
			>
				Bevestigd
			</span>
		{/if}

		{#if outingHasPassed && !outing.confirmed}
			<div class="mt-6 flex gap-3">
				<Button class="flex-1" variant="success" size="sm" disabled={busy} onclick={handleConfirm}>
					Bevestigen (heeft plaatsgevonden)
				</Button>
				<Button
					class="flex-1"
					variant="warning"
					size="sm"
					disabled={busy}
					onclick={() => didNotHappenDialog?.showModal()}
				>
					Niet doorgegaan
				</Button>
			</div>
		{/if}

		{#if actionError}
			<p class="mt-3 text-sm text-red-600">{actionError}</p>
		{/if}

		<div class="mt-6 grid grid-cols-1 gap-8 lg:grid-cols-3">
			<div class="lg:col-span-1">
				<dl class="grid grid-cols-1 gap-4">
					<div>
						<dt class="text-sm font-medium text-gray-500">Boottype</dt>
						<dd class="mt-1 text-sm text-gray-900">
							{outing.boatTypeName ?? outing.boatTypeDifferent ?? '—'}
						</dd>
					</div>
					<div>
						<dt class="text-sm font-medium text-gray-500">Boot</dt>
						<dd class="mt-1 text-sm text-gray-900">{outing.boatName ?? '—'}</dd>
						{#if outing.boatId}
							<dd class="mt-1.5">
								{#if outing.boatReservationId}
									<span class="text-xs text-green-700">Boot gereserveerd ✓</span>
									<!-- eslint-disable svelte/no-navigation-without-resolve -- resolve() result with an appended query string, not a static route literal -->
									<a
										href={resolve('/tools/material-planner') +
											`?date=${dateKey(outing.outingDate)}`}
										class="ml-2 text-xs text-primary-hover hover:underline"
									>
										Bekijk in materiaalplanner
									</a>
									<!-- eslint-enable svelte/no-navigation-without-resolve -->
								{:else if !outing.confirmed}
									<Button
										type="button"
										variant="secondary"
										size="sm"
										disabled={bookBoatBusy}
										onclick={handleBookBoat}
									>
										Reserveer boot
									</Button>
								{/if}
								{#if bookBoatError}
									<p class="mt-1 text-xs text-red-600">{bookBoatError}</p>
								{/if}
							</dd>
						{/if}
					</div>
					{#if outing.description}
						<div>
							<dt class="text-sm font-medium text-gray-500">Omschrijving</dt>
							<dd class="mt-1 text-sm text-gray-900">{outing.description}</dd>
						</div>
					{/if}
				</dl>

				{#if !outing.confirmed}
					<div class="mt-6">
						<span class="mb-1 block text-sm font-medium text-gray-700">Iemand uitnodigen</span>
						<div class="flex items-end gap-2">
							<div class="flex-1">
								<MemberPicker bind:value={inviteUserId} disabled={inviteBusy} />
							</div>
							<Button
								type="button"
								variant="secondary"
								size="sm"
								disabled={!inviteUserId || inviteBusy}
								onclick={handleInvite}
							>
								Uitnodigen
							</Button>
						</div>
						{#if inviteError}
							<div class="mt-2">
								<BlueAlert level={AlertLevel.Danger}>{inviteError}</BlueAlert>
							</div>
						{/if}
					</div>
				{/if}

				<div class="mt-8">
					<OutingChangelogList entries={changelog} />
				</div>
			</div>

			<div class="lg:col-span-2">
				<OutingRosterManager {outing} onChanged={refresh} />
			</div>
		</div>

		<ConfirmDialog
			bind:dialog={deleteDialog}
			message="Weet je zeker dat je deze outing wil verwijderen?"
			onConfirm={handleDelete}
		/>
		<ConfirmDialog
			bind:dialog={didNotHappenDialog}
			message="Markeer deze outing als niet doorgegaan? De outing wordt verwijderd."
			confirmLabel="Niet doorgegaan"
			onConfirm={handleDidNotHappen}
		/>
	{/snippet}
</AsyncContent>
