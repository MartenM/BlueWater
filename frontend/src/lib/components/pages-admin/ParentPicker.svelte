<script lang="ts">
	import type { ContentNodeAdminDto } from '#lib/api/apiClient.ts';
	import { canHaveChildren, flatten, typeLabels } from './tree';

	// Radio list of possible parents (Group/Page nodes) plus the menu root. `value` null = root.
	let {
		tree,
		value = $bindable(),
		exclude = new Set<string>(),
		name = 'parent'
	}: {
		tree: ContentNodeAdminDto[];
		value: string | null;
		exclude?: Set<string>;
		name?: string;
	} = $props();

	const options = $derived(
		flatten(tree).filter(({ node }) => canHaveChildren(node.type) && !exclude.has(node.id))
	);
</script>

<ul class="max-h-72 divide-y divide-gray-100 overflow-y-auto rounded-md border border-gray-200">
	<li>
		<label class="flex cursor-pointer items-center gap-2 px-3 py-2 text-sm hover:bg-gray-50">
			<input
				type="radio"
				{name}
				checked={value === null}
				onchange={() => (value = null)}
				class="text-primary focus:ring-primary"
			/>
			<span class="font-medium text-gray-900">Hoofdmenu (root)</span>
		</label>
	</li>
	{#each options as { node, depth } (node.id)}
		<li>
			<label
				class="flex cursor-pointer items-center gap-2 py-2 pr-3 text-sm hover:bg-gray-50"
				style="padding-left: {0.75 + (depth + 1) * 1.25}rem"
			>
				<input
					type="radio"
					{name}
					checked={value === node.id}
					onchange={() => (value = node.id)}
					class="text-primary focus:ring-primary"
				/>
				<span class="text-gray-900">{node.menuLabel}</span>
				<span class="text-xs text-gray-400">{typeLabels[node.type]}</span>
			</label>
		</li>
	{/each}
</ul>
