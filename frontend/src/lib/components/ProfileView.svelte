<script lang="ts">
	import { onMount, untrack } from 'svelte';
	import { page } from '$app/state';
	import { resolve } from '$app/paths';
	import { apiClient } from '$lib/api/client';
	import {
		BluePermission,
		type PhotoSummaryDto,
		type UserExamDto,
		type UserPhotosDto,
		type UserProfileDto
	} from '$lib/api/apiClient';
	import { session } from '$lib/auth/session.svelte';
	import ProfilePicture from './ProfilePicture.svelte';
	import Tabs from './common/Tabs.svelte';
	import Pagination from './common/Pagination.svelte';
	import PhotoImage from './gallery/PhotoImage.svelte';

	interface GroupRow {
		groupId: string;
		category: string;
		groupName: string;
		roleName: string | undefined;
		showCategory: boolean;
	}

	interface SeasonSection {
		seasonDisplayName: string;
		rows: GroupRow[];
	}

	let { profile }: { profile: UserProfileDto } = $props();

	const seasons = $derived.by<SeasonSection[]>(() => {
		const sections: SeasonSection[] = [];
		const bySeason: Record<string, SeasonSection> = {};
		for (const group of profile.groups) {
			let section = bySeason[group.seasonDisplayName];
			if (!section) {
				section = { seasonDisplayName: group.seasonDisplayName, rows: [] };
				bySeason[group.seasonDisplayName] = section;
				sections.push(section);
			}
			const previous = section.rows.at(-1);
			section.rows.push({
				groupId: group.groupId,
				category: group.groupCategoryName,
				groupName: group.groupName,
				roleName: group.roleName,
				showCategory: previous?.category !== group.groupCategoryName
			});
		}
		return sections;
	});

	// Placeholder until the API exposes a real email field for the profile.
	const mockEmail = $derived(`${profile.firstname}.${profile.surname}@example.org`.toLowerCase());

	let exams = $state<UserExamDto[]>([]);

	const examDateFormatter = new Intl.DateTimeFormat('nl-NL', {
		day: 'numeric',
		month: 'long',
		year: 'numeric'
	});

	const PHOTO_PAGE_SIZE = 24;

	// Own profile uses the "me" endpoint, which doesn't need the ViewProfiles permission.
	const isOwnProfile = $derived(profile.id === session.user?.id);

	const canSeePhotos = $derived(
		session.hasPermission(BluePermission.GalleryView) ||
			session.hasPermission(BluePermission.GalleryModerate) ||
			session.hasPermission(BluePermission.GalleryManage)
	);

	let activeTab = $state<'profile' | 'photos'>(
		untrack(() => (page.url.searchParams.get('tab') === 'photos' ? 'photos' : 'profile'))
	);

	let teaserPhoto = $state<PhotoSummaryDto | null>(null);
	let photos = $state<UserPhotosDto | null>(null);
	let photosPage = $state(1);
	let photosError = $state(false);

	const photosTotalPages = $derived(
		photos ? Math.max(1, Math.ceil(photos.totalPhotos / PHOTO_PAGE_SIZE)) : 1
	);

	async function loadPhotos(pageNumber: number) {
		try {
			photos = await apiClient.getUserPhotos(profile.id, pageNumber, PHOTO_PAGE_SIZE);
			photosPage = pageNumber;
			photosError = false;
		} catch {
			photosError = true;
		}
	}

	onMount(async () => {
		if (canSeePhotos) {
			loadPhotos(1);
			apiClient
				.getRandomUserPhoto(profile.id)
				.then((result) => (teaserPhoto = result.photo ?? null))
				.catch(() => {
					// teaser just stays hidden
				});
		}

		try {
			exams = await apiClient.byUser(profile.id);
		} catch {
			// silently ignore — exams section just stays empty
		}
	});
</script>

<div class="mx-auto max-w-5xl px-4 py-10 sm:px-6 lg:px-8">
	{#if canSeePhotos}
		<div class="mb-6">
			<Tabs
				tabs={[
					{ id: 'profile', label: 'Profiel' },
					{ id: 'photos', label: "Foto's" }
				]}
				bind:active={activeTab}
				param="tab"
			/>
		</div>
	{/if}

	{#if activeTab === 'photos' && canSeePhotos}
		{@render photosTab()}
	{:else}
		{@render profileTab()}
	{/if}
</div>

{#snippet photosTab()}
	{#if photosError}
		<p class="text-sm text-gray-600">Foto's konden niet worden geladen.</p>
	{:else if photos}
		{#if photos.totalPhotos === 0}
			<p class="text-sm text-gray-600">Nog niet getagd op foto's.</p>
		{:else}
			<p class="text-sm text-gray-500">
				{photos.totalPhotos}
				{photos.totalPhotos === 1 ? 'foto' : "foto's"} met {photos.coAppearingPeopleCount}
				{photos.coAppearingPeopleCount === 1 ? 'ander' : 'anderen'}
			</p>
			<ul class="mt-4 grid grid-cols-3 gap-2 sm:grid-cols-4 lg:grid-cols-6">
				{#each photos.photos.items as photo (photo.id)}
					<li>
						<a href={resolve('/gallery/photo/[id]', { id: photo.id })} class="group block">
							<PhotoImage
								id={photo.id}
								version={photo.thumbnailVersion}
								alt={photo.approvedTitle ?? `Foto uit ${photo.albumTitle}`}
								class="aspect-square w-full rounded-md object-cover group-hover:opacity-90"
							/>
							<span class="mt-1 block truncate text-xs text-gray-700">
								{photo.approvedTitle ?? photo.albumTitle}
							</span>
						</a>
					</li>
				{/each}
			</ul>
			{#if photosTotalPages > 1}
				<div class="mt-6">
					<Pagination
						page={photosPage}
						totalPages={photosTotalPages}
						onPageChange={(p) => loadPhotos(p)}
					/>
				</div>
			{/if}
		{/if}
	{/if}
{/snippet}

{#snippet profileTab()}
	<div class="grid gap-8 lg:grid-cols-2">
		<div class="flex flex-col gap-6">
			<section class="h-fit rounded-md border border-gray-200 bg-white p-6 shadow-sm">
				<div class="flex items-start gap-4">
					<ProfilePicture
						userId={profile.id}
						fetch={isOwnProfile ? () => apiClient.getMyProfilePicture() : undefined}
					/>
					<div>
						<h1 class="text-xl font-bold text-gray-900">{profile.fullname}</h1>
						<dl class="mt-4 space-y-3 text-sm">
							<div>
								<dt class="text-gray-500">E-mailadres</dt>
								<dd class="text-gray-900">{mockEmail}</dd>
							</div>
						</dl>
					</div>
				</div>
			</section>

			{#if exams.length > 0}
				<section>
					<h2 class="text-base font-semibold text-gray-900">Examens</h2>
					<table class="mt-2 w-full text-sm">
						<tbody>
							{#each exams as exam (exam.id)}
								<tr class="border-b border-gray-100 last:border-0">
									<td class="py-1 pr-4 font-medium text-gray-900">{exam.examTypeName}</td>
									<td class="py-1 text-gray-500">{examDateFormatter.format(exam.obtainedAt)}</td>
								</tr>
							{/each}
						</tbody>
					</table>
				</section>
			{/if}

			{#if teaserPhoto}
				<section class="rounded-md border border-gray-200 bg-white p-6 shadow-sm">
					<h2 class="text-base font-semibold text-gray-900">Foto's</h2>
					<a href={resolve('/gallery/photo/[id]', { id: teaserPhoto.id })} class="group mt-3 block">
						<PhotoImage
							id={teaserPhoto.id}
							version={teaserPhoto.thumbnailVersion}
							alt={teaserPhoto.approvedTitle ?? `Foto uit ${teaserPhoto.albumTitle}`}
							class="aspect-square w-40 rounded-md object-cover group-hover:opacity-90"
						/>
					</a>
					<button
						type="button"
						onclick={() => (activeTab = 'photos')}
						class="mt-3 text-sm font-medium text-primary-hover hover:underline"
					>
						Bekijk alle foto's
					</button>
				</section>
			{/if}
		</div>

		<section>
			<h2 class="text-lg font-semibold text-gray-900">Historie</h2>
			{#if seasons.length === 0}
				<p class="mt-2 text-sm text-gray-500">Geen groepen gevonden.</p>
			{:else}
				<div class="mt-4 space-y-8">
					{#each seasons as season (season.seasonDisplayName)}
						<div>
							<h3 class="text-sm font-semibold tracking-wide text-primary-hover uppercase">
								{season.seasonDisplayName}
							</h3>
							<table class="mt-2 w-full text-sm">
								<tbody>
									{#each season.rows as row (row.groupId)}
										<tr class="border-b border-gray-100 last:border-0">
											<td class="w-1/3 py-2 pr-4 align-top text-black font-medium">
												{row.showCategory ? row.category : ''}
											</td>
											<td class="w-full py-2 text-gray-900">{row.groupName}</td>
											<td class="py-2 pl-4 text-right whitespace-nowrap text-gray-500">
												{row.roleName ?? ''}
											</td>
										</tr>
									{/each}
								</tbody>
							</table>
						</div>
					{/each}
				</div>
			{/if}
		</section>
	</div>
{/snippet}
