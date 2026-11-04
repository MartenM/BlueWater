// Mirrors the backend's NavigationItemDto (GET /api/navigation), as plain data so it can be passed
// from the root layout's server load. The menu itself is managed in the content tree (/tools/pages)
// and already filtered by the backend for the current visitor's login and permissions.
export interface NavItem {
	id: string;
	label: string;
	/** Undefined for group nodes, which only organise the menu and can't be browsed to. */
	href?: string;
	external: boolean;
	children: NavItem[];
}
