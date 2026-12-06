import { getContext, setContext } from 'svelte';
import type { PageComponentDataDto } from '#lib/api/apiClient.ts';
import type { ContentNode } from '#lib/content/document.ts';

export interface ContentRenderContext {
	pageId: string;
	canEdit: boolean;
	componentKeys: WeakMap<ContentNode, string>;
	componentData: Record<string, PageComponentDataDto>;
}

const KEY = Symbol('content-render');

export function setContentRenderContext(ctx: () => ContentRenderContext) {
	setContext(KEY, ctx);
}

/** Returns a getter; call it inside $derived so updates to the renderer's props propagate. */
export function getContentRenderContext(): () => ContentRenderContext {
	return getContext<() => ContentRenderContext>(KEY);
}
