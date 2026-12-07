import type { LucideIconData } from '@lucide/svelte';

// Mirrors the backend's NavigationItemDto (GET /api/navigation), as plain data so it can be passed
// from the root layout's server load. The menu itself is managed in the content tree (/tools/pages)
// and already filtered by the backend for the current visitor's login and permissions.
export interface NavItem {
	id: string;
	label: string;
	/** Lucide icon name (e.g. `ship`), as set in the content tree. */
	icon?: string;
	/** The icon's SVG data, resolved server-side from `icon` (see `#lib/server/navIcons.ts`). */
	iconData?: LucideIconData;
	/** Undefined for group nodes, which only organise the menu and can't be browsed to. */
	href?: string;
	external: boolean;
	children: NavItem[];
}
