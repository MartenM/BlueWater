import type { LucideIconData } from '@lucide/svelte';

// Every Lucide icon as a lazy module, keyed by its kebab-case name (the name shown on
// https://lucide.dev/icons/). Only the icons actually requested are loaded; each icon file
// exports its SVG node data as `__iconData`, which the generic `Icon` component renders.
const prefix = '/node_modules/@lucide/svelte/dist/icons/';
const modules = import.meta.glob<LucideIconData>(
	'/node_modules/@lucide/svelte/dist/icons/*.svelte',
	{ import: '__iconData' }
);

/** Resolves a Lucide icon name (e.g. `ship`) to its icon data; undefined for an unknown name. */
export async function loadLucideIcon(name: string): Promise<LucideIconData | undefined> {
	const load = modules[`${prefix}${name}.svelte`];
	return load ? await load() : undefined;
}
