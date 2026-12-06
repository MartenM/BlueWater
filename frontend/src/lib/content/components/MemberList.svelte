<script lang="ts">
	import { pageMemberPictureUrl } from '#lib/content/assets.ts';
	import type { PageComponentProps } from './registry';

	let { data, pageId }: PageComponentProps = $props();

	const list = $derived(data?.memberList);

	function initials(name: string): string {
		return name
			.split(/\s+/)
			.filter(Boolean)
			.map((part) => part[0])
			.slice(0, 2)
			.join('')
			.toUpperCase();
	}
</script>

{#if list?.members.length}
	<ul class="grid grid-cols-2 gap-6 sm:grid-cols-3 lg:grid-cols-4">
		{#each list.members as member (member.userId)}
			<li class="flex flex-col items-center text-center">
				{#if list.showPhoto}
					{#if member.hasPhoto}
						<img
							src={pageMemberPictureUrl(pageId, member.userId)}
							alt={member.displayName}
							loading="lazy"
							class="size-28 rounded-full object-cover"
						/>
					{:else}
						<div
							class="flex size-28 items-center justify-center rounded-full bg-gray-200 text-2xl font-semibold text-gray-600"
							aria-hidden="true"
						>
							{initials(member.displayName)}
						</div>
					{/if}
				{/if}
				<span class="mt-3 font-semibold text-gray-900">{member.displayName}</span>
				{#if list.showRole && member.roleName}
					<span class="text-sm text-gray-600">{member.roleName}</span>
				{/if}
			</li>
		{/each}
	</ul>
{:else}
	<p class="text-sm text-gray-500">Er zijn momenteel geen leden om te tonen.</p>
{/if}
