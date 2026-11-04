import type { Editor } from '@tiptap/core';

/**
 * Extracts the 11-character video id from any common YouTube URL form (watch?v=, youtu.be/,
 * shorts/, embed/, live/) or a bare id. Returns null for anything else.
 */
export function parseYouTubeId(input: string): string | null {
	const value = input.trim();
	if (/^[\w-]{11}$/.test(value)) return value;

	let url: URL;
	try {
		url = new URL(value);
	} catch {
		return null;
	}
	const host = url.hostname.replace(/^(www\.|m\.)/, '');
	let id: string | null = null;
	if (host === 'youtu.be') {
		id = url.pathname.slice(1).split('/')[0];
	} else if (host === 'youtube.com' || host === 'youtube-nocookie.com') {
		if (url.pathname === '/watch') id = url.searchParams.get('v');
		else {
			const match = url.pathname.match(/^\/(embed|shorts|live|v)\/([^/?#]+)/);
			id = match?.[2] ?? null;
		}
	}
	return id && /^[\w-]{11}$/.test(id) ? id : null;
}

/** Mirrors the backend's PageContentValidator.IsSafeHref: http(s), mailto or a site-relative path. */
export function isSafeHref(href: string): boolean {
	const value = href.trim();
	if (!value || value.length > 2000) return false;
	if (value.startsWith('/')) return !value.startsWith('//') && !value.startsWith('/\\');
	try {
		const url = new URL(value);
		return ['http:', 'https:', 'mailto:'].includes(url.protocol);
	} catch {
		return false;
	}
}

/**
 * Moves the block node at `pos` one sibling up or down within its parent. Used by the media and
 * component node views instead of a drag handle.
 */
export function moveBlock(editor: Editor, pos: number, direction: -1 | 1): void {
	const { state, view } = editor;
	const $pos = state.doc.resolve(pos);
	const parent = $pos.parent;
	const index = $pos.index();
	const node = parent.child(index);
	const targetIndex = index + direction;
	if (targetIndex < 0 || targetIndex >= parent.childCount) return;

	const sibling = parent.child(targetIndex);
	const tr = state.tr;
	if (direction === -1) {
		// Delete first; the insert point lies before the deleted range, so it doesn't shift.
		tr.delete(pos, pos + node.nodeSize);
		tr.insert(pos - sibling.nodeSize, node);
	} else {
		// Insert after the next sibling first; the deleted range lies before it, so it doesn't shift.
		tr.insert(pos + node.nodeSize + sibling.nodeSize, node);
		tr.delete(pos, pos + node.nodeSize);
	}
	view.dispatch(tr.scrollIntoView());
}

/** Formats a byte count for display (e.g. "1,2 MB"). */
export function formatBytes(bytes: number): string {
	if (bytes < 1024) return `${bytes} B`;
	if (bytes < 1024 * 1024)
		return `${(bytes / 1024).toLocaleString('nl-NL', { maximumFractionDigits: 0 })} kB`;
	return `${(bytes / 1024 / 1024).toLocaleString('nl-NL', { maximumFractionDigits: 1 })} MB`;
}
