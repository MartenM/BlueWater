import type { NavItem } from '#lib/navigation.ts';
import { serverApiClient } from '#lib/server/api/client.ts';
import { resolveNavIcons } from '#lib/server/navIcons.ts';
import type { LayoutServerLoad } from './$types';

export const load: LayoutServerLoad = async ({ locals, cookies, fetch }) => {
	let nav: NavItem[] = [];
	try {
		// structuredClone turns the generated DTO class instances into plain objects SvelteKit can serialize.
		nav = await resolveNavIcons(
			structuredClone(await serverApiClient(cookies, fetch).getNavigation()) as NavItem[]
		);
	} catch (error) {
		// A failing navigation endpoint must not take the whole site down; render without a menu.
		console.error('Failed to load navigation', error);
	}

	return { user: locals.user, nav };
};
