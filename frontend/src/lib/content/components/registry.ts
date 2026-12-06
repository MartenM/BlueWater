import type { Component } from 'svelte';
import type { PageComponentDataDto } from '#lib/api/apiClient.ts';
import MemberList from './MemberList.svelte';
import MemberListSettings from './settings/MemberListSettings.svelte';

/** Props every placeable page component receives from the renderer. */
export interface PageComponentProps {
	/** Server-resolved data for this component instance; undefined if the backend returned none. */
	data: PageComponentDataDto | undefined;
	pageId: string;
}

export type ComponentSettings = Record<string, unknown>;

/** Props of a component's settings form (rendered inside a modal by the page editor). */
export interface PageComponentSettingsProps {
	settings: ComponentSettings;
	onSave: (settings: ComponentSettings) => void;
	onCancel: () => void;
}

export interface PageComponentEntry {
	/** Human-readable name shown in the editor. */
	label: string;
	/** Short explanation shown in the editor's component picker. */
	description: string;
	/** Renderer used on the public page. */
	view: Component<PageComponentProps>;
	/** Settings form used by the editor. */
	settings: Component<PageComponentSettingsProps>;
	/** Settings for a freshly inserted instance. */
	defaultSettings: () => ComponentSettings;
}

// Component name (as stored in the `component` node's `name` attr) → definition. Must match the
// backend's IPageComponent registry; add new components to both sides.
export const pageComponents: Record<string, PageComponentEntry> = {
	memberList: {
		label: 'Ledenlijst',
		description: 'Toont de leden van een groep in het huidige seizoen, optioneel met rol en foto.',
		view: MemberList,
		settings: MemberListSettings,
		defaultSettings: () => ({ groupId: null, roleId: null, showPhoto: true, showRole: true })
	}
};
