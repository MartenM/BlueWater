import { Node, mergeAttributes } from '@tiptap/core';
import StarterKit from '@tiptap/starter-kit';
import ComponentNodeView from '$lib/components/content/editor/ComponentNodeView.svelte';
import FileNodeView from '$lib/components/content/editor/FileNodeView.svelte';
import ImageNodeView from '$lib/components/content/editor/ImageNodeView.svelte';
import YouTubeNodeView from '$lib/components/content/editor/YouTubeNodeView.svelte';
import { PageEditorHooksExtension, type PageEditorHooks } from './hooks';
import { svelteBlockNodeView } from './nodeView.svelte';
import { isSafeHref } from './util';

/** Plain string attribute, round-tripped through a `data-*` HTML attribute for copy/paste. */
function dataAttr(name: string, fallback: string | null = null) {
	const htmlName = `data-${name.replace(/[A-Z]/g, (c) => `-${c.toLowerCase()}`)}`;
	return {
		default: fallback,
		parseHTML: (el: HTMLElement) => el.getAttribute(htmlName) ?? fallback,
		renderHTML: (attrs: Record<string, unknown>) =>
			attrs[name] == null ? {} : { [htmlName]: String(attrs[name]) }
	};
}

function atomBlock(name: string, dataType: string) {
	return {
		name,
		group: 'block',
		atom: true,
		draggable: true,
		selectable: true,
		parseHTML() {
			return [{ tag: `div[data-type="${dataType}"]` }];
		},
		renderHTML({ HTMLAttributes }: { HTMLAttributes: Record<string, unknown> }) {
			return ['div', mergeAttributes(HTMLAttributes, { 'data-type': dataType })] as const;
		}
	};
}

// Attribute shapes must match the backend's PageContentValidator exactly.

export const PageImage = Node.create({
	...atomBlock('pageImage', 'page-image'),
	addAttributes() {
		return {
			assetId: dataAttr('assetId'),
			caption: dataAttr('caption'),
			align: dataAttr('align', 'center')
		};
	},
	addNodeView() {
		return svelteBlockNodeView(ImageNodeView);
	}
});

export const PageFile = Node.create({
	...atomBlock('pageFile', 'page-file'),
	addAttributes() {
		return {
			assetId: dataAttr('assetId'),
			label: dataAttr('label')
		};
	},
	addNodeView() {
		return svelteBlockNodeView(FileNodeView);
	}
});

export const YouTube = Node.create({
	...atomBlock('youtube', 'youtube'),
	addAttributes() {
		return { videoId: dataAttr('videoId') };
	},
	addNodeView() {
		return svelteBlockNodeView(YouTubeNodeView);
	}
});

export const PageComponent = Node.create({
	...atomBlock('component', 'page-component'),
	addAttributes() {
		return {
			name: dataAttr('name'),
			settings: {
				default: {},
				parseHTML: (el: HTMLElement) => {
					try {
						return JSON.parse(el.getAttribute('data-settings') ?? '{}');
					} catch {
						return {};
					}
				},
				renderHTML: (attrs: Record<string, unknown>) => ({
					'data-settings': JSON.stringify(attrs.settings ?? {})
				})
			}
		};
	},
	addNodeView() {
		return svelteBlockNodeView(ComponentNodeView);
	}
});

/** The full extension set; StarterKit is trimmed to the backend's node/mark whitelist. */
export function pageEditorExtensions(hooks: PageEditorHooks) {
	return [
		StarterKit.configure({
			heading: { levels: [2, 3, 4] },
			codeBlock: false,
			underline: false,
			link: {
				openOnClick: false,
				autolink: true,
				defaultProtocol: 'https',
				isAllowedUri: (url) => isSafeHref(url)
			}
		}),
		PageImage,
		PageFile,
		YouTube,
		PageComponent,
		PageEditorHooksExtension.configure(hooks)
	];
}
