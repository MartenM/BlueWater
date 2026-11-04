import { mount, unmount, type Component } from 'svelte';
import type { Editor, NodeViewRenderer } from '@tiptap/core';
import type { Node as PmNode } from '@tiptap/pm/model';
import { moveBlock } from './util';

/** Props every editor block node view (image, file, YouTube, component) receives. */
export interface BlockNodeViewProps {
	attrs: Record<string, unknown>;
	selected: boolean;
	editor: Editor;
	updateAttributes: (attrs: Record<string, unknown>) => void;
	remove: () => void;
	move: (direction: -1 | 1) => void;
}

/**
 * Renders an atom block node with a Svelte component. The node's attrs are pushed into a reactive
 * props object on every ProseMirror update, so the component re-renders without remounting.
 */
export function svelteBlockNodeView(component: Component<BlockNodeViewProps>): NodeViewRenderer {
	return ({ node, editor, getPos }) => {
		let current: PmNode = node;
		const dom = document.createElement('div');
		dom.contentEditable = 'false';
		dom.className = 'not-prose my-4';

		const pos = () => {
			const value = getPos();
			return typeof value === 'number' ? value : null;
		};

		const props: BlockNodeViewProps = $state({
			attrs: { ...node.attrs },
			selected: false,
			editor,
			updateAttributes: (attrs) => {
				const at = pos();
				if (at === null) return;
				editor.view.dispatch(
					editor.state.tr.setNodeMarkup(at, undefined, { ...current.attrs, ...attrs })
				);
			},
			remove: () => {
				const at = pos();
				if (at === null) return;
				editor.view.dispatch(editor.state.tr.delete(at, at + current.nodeSize));
				editor.commands.focus();
			},
			move: (direction) => {
				const at = pos();
				if (at !== null) moveBlock(editor, at, direction);
			}
		});

		const instance = mount(component, { target: dom, props });

		return {
			dom,
			update(updated) {
				if (updated.type !== current.type) return false;
				current = updated;
				props.attrs = { ...updated.attrs };
				return true;
			},
			selectNode() {
				props.selected = true;
			},
			deselectNode() {
				props.selected = false;
			},
			// Let inputs and buttons inside the node view handle their own events.
			stopEvent(event) {
				const target = event.target as HTMLElement | null;
				return !!target?.closest('input, textarea, select, button, label');
			},
			ignoreMutation() {
				return true;
			},
			destroy() {
				void unmount(instance);
			}
		};
	};
}
