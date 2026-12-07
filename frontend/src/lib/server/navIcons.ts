import { loadLucideIcon } from '#lib/lucideIcons.ts';
import type { NavItem } from '#lib/navigation.ts';

/**
 * Fills in `iconData` for every nav item with an icon name, so the navbar renders its icons
 * during SSR and the client only receives the path data of the icons in use. An unknown name
 * is logged and rendered without an icon.
 */
export async function resolveNavIcons(items: NavItem[]): Promise<NavItem[]> {
	await Promise.all(
		items.map(async (item) => {
			if (item.icon) {
				item.iconData = await loadLucideIcon(item.icon);
				if (!item.iconData) console.warn(`Unknown navigation icon "${item.icon}"`);
			}
			await resolveNavIcons(item.children);
		})
	);
	return items;
}
