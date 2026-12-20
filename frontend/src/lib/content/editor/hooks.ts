import { Extension, type Editor } from '@tiptap/core';
import type { ComponentSettings } from '#lib/content/components/registry.ts';
import type { Discount } from '#lib/content/document.ts';

/** Callbacks the page editor provides to node views (via the `pageEditorHooks` extension). */
export interface PageEditorHooks {
	pageId: string;
	editComponentSettings: (
		name: string,
		settings: ComponentSettings,
		apply: (settings: ComponentSettings) => void
	) => void;
	editDiscounts: (items: Discount[], apply: (items: Discount[]) => void) => void;
}

const HOOKS = 'pageEditorHooks';

export const PageEditorHooksExtension = Extension.create<PageEditorHooks>({
	name: HOOKS
});

export function getEditorHooks(editor: Editor): PageEditorHooks {
	const extension = editor.extensionManager.extensions.find((e) => e.name === HOOKS);
	return extension!.options as PageEditorHooks;
}
