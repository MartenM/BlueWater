// Plain-data shape of a TipTap/ProseMirror JSON document as stored by the backend.
export interface ContentMark {
	type: string;
	attrs?: Record<string, unknown>;
}

export interface ContentNode {
	type: string;
	attrs?: Record<string, unknown>;
	content?: ContentNode[];
	marks?: ContentMark[];
	text?: string;
}

/** One entry in a `discountList` node's `items`; the banner is a page asset. */
export interface Discount {
	title: string;
	description: string;
	assetId: string;
}

/**
 * Component-data keys: each `component` node's key is its 0-based index among all component nodes
 * in depth-first pre-order (document reading order), matching the backend's PageDocument convention.
 * Computed once per document so it never depends on render order.
 */
export function componentKeys(doc: ContentNode | null | undefined): WeakMap<ContentNode, string> {
	const keys = new WeakMap<ContentNode, string>();
	let index = 0;
	const walk = (node: ContentNode) => {
		if (node.type === 'component') keys.set(node, String(index++));
		node.content?.forEach(walk);
	};
	if (doc) walk(doc);
	return keys;
}

export function attr<T>(node: ContentNode | ContentMark, name: string): T | undefined {
	return node.attrs?.[name] as T | undefined;
}
