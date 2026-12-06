import { ContentNodeType, ContentVisibility } from '#lib/api/apiClient.ts';
import type { ContentNodeAdminDto } from '#lib/api/apiClient.ts';

export const typeLabels: Record<ContentNodeType, string> = {
	[ContentNodeType.Group]: 'Groep',
	[ContentNodeType.Page]: 'Pagina',
	[ContentNodeType.BuiltIn]: 'Ingebouwde pagina',
	[ContentNodeType.External]: 'Externe link'
};

export const visibilityLabels: Record<ContentVisibility, string> = {
	[ContentVisibility.Public]: 'Openbaar',
	[ContentVisibility.Members]: 'Leden',
	[ContentVisibility.Restricted]: 'Beperkt'
};

/** Higher = stricter. A child may never be more open (lower) than its parent's effective rank. */
export const visibilityRank: Record<ContentVisibility, number> = {
	[ContentVisibility.Public]: 0,
	[ContentVisibility.Members]: 1,
	[ContentVisibility.Restricted]: 2
};

export function canHaveChildren(type: ContentNodeType): boolean {
	return type === ContentNodeType.Group || type === ContentNodeType.Page;
}

export function findNode(
	nodes: ContentNodeAdminDto[],
	id: string | undefined | null
): ContentNodeAdminDto | undefined {
	if (!id) return undefined;
	for (const n of nodes) {
		if (n.id === id) return n;
		const found = findNode(n.children, id);
		if (found) return found;
	}
	return undefined;
}

/** Siblings of a node (the root list when it has no parent). */
export function siblingsOf(
	roots: ContentNodeAdminDto[],
	node: ContentNodeAdminDto
): ContentNodeAdminDto[] {
	return node.parentId ? (findNode(roots, node.parentId)?.children ?? []) : roots;
}

export function descendantIds(node: ContentNodeAdminDto): Set<string> {
	const ids = new Set<string>();
	const walk = (n: ContentNodeAdminDto) => {
		ids.add(n.id);
		n.children.forEach(walk);
	};
	walk(node);
	return ids;
}

export function countDescendants(node: ContentNodeAdminDto): number {
	return descendantIds(node).size - 1;
}

export function containsPages(node: ContentNodeAdminDto): boolean {
	return node.type === ContentNodeType.Page || node.children.some(containsPages);
}

/** Strictest visibility rank along the chain from the root down to (and including) `id`. */
export function effectiveRank(roots: ContentNodeAdminDto[], id: string | undefined | null): number {
	let rank = 0;
	let current = findNode(roots, id);
	while (current) {
		rank = Math.max(rank, visibilityRank[current.visibility]);
		current = findNode(roots, current.parentId);
	}
	return rank;
}

export function slugify(value: string): string {
	return value
		.normalize('NFD')
		.replace(/[̀-ͯ]/g, '')
		.toLowerCase()
		.replace(/[^a-z0-9]+/g, '-')
		.replace(/^-+|-+$/g, '');
}

export interface FlatNode {
	node: ContentNodeAdminDto;
	depth: number;
}

export function flatten(nodes: ContentNodeAdminDto[], depth = 0): FlatNode[] {
	return nodes.flatMap((node) => [{ node, depth }, ...flatten(node.children, depth + 1)]);
}

export interface TreeRowActions {
	addChild: (parent: ContentNodeAdminDto) => void;
	settings: (node: ContentNodeAdminDto) => void;
	move: (node: ContentNodeAdminDto) => void;
	archive: (node: ContentNodeAdminDto) => void;
	reorder: (node: ContentNodeAdminDto, delta: -1 | 1) => void;
}
