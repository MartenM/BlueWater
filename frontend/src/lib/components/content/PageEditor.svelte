<script lang="ts">
	import { Editor } from '@tiptap/core';
	import { NodeSelection } from '@tiptap/pm/state';
	import type { EditorView } from '@tiptap/pm/view';
	import BadgePercent from '@lucide/svelte/icons/badge-percent';
	import Bold from '@lucide/svelte/icons/bold';
	import CirclePlay from '@lucide/svelte/icons/circle-play';
	import Eye from '@lucide/svelte/icons/eye';
	import Heading2 from '@lucide/svelte/icons/heading-2';
	import Heading3 from '@lucide/svelte/icons/heading-3';
	import Heading4 from '@lucide/svelte/icons/heading-4';
	import History from '@lucide/svelte/icons/history';
	import ImageIcon from '@lucide/svelte/icons/image';
	import Italic from '@lucide/svelte/icons/italic';
	import LinkIcon from '@lucide/svelte/icons/link';
	import List from '@lucide/svelte/icons/list';
	import ListOrdered from '@lucide/svelte/icons/list-ordered';
	import Minus from '@lucide/svelte/icons/minus';
	import Paperclip from '@lucide/svelte/icons/paperclip';
	import Pencil from '@lucide/svelte/icons/pencil';
	import Puzzle from '@lucide/svelte/icons/puzzle';
	import Quote from '@lucide/svelte/icons/quote';
	import Strikethrough from '@lucide/svelte/icons/strikethrough';
	import type { Component } from 'svelte';
	import { onMount } from 'svelte';
	import { goto } from '$app/navigation';
	import { page as appPage } from '$app/state';
	import {
		BluePermission,
		JsonElement,
		PageAssetKind,
		SavePageDraftRequest,
		type PageAssetDto,
		type PageViewDto
	} from '#lib/api/apiClient.ts';
	import { apiClient } from '#lib/api/client.ts';
	import { BlueAlert, Spinner } from '#lib';
	import { AlertLevel } from '#lib/alert.ts';
	import { session } from '#lib/auth/session.svelte.ts';
	import Button from '#lib/components/common/Button.svelte';
	import ConfirmDialog from '#lib/components/common/ConfirmDialog.svelte';
	import Modal from '#lib/components/common/Modal.svelte';
	import { pageComponents, type ComponentSettings } from '#lib/content/components/registry.ts';
	import { pageEditorExtensions } from '#lib/content/editor/extensions.ts';
	import { checkFile, kindOf, uploadPageAsset } from '#lib/content/editor/upload.ts';
	import { isSafeHref, parseYouTubeId } from '#lib/content/editor/util.ts';
	import { FormState } from '#lib/forms/formState.svelte.ts';
	import { apiErrorMessage } from '#lib/gallery.ts';
	import AssetPickerModal from './editor/AssetPickerModal.svelte';
	import DiscountListModal from './editor/DiscountListModal.svelte';
	import UrlPromptModal from './editor/UrlPromptModal.svelte';
	import ContentRenderer from './ContentRenderer.svelte';

	let { pageId }: { pageId: string } = $props();

	const AUTOSAVE_MS = 2000;

	let element = $state<HTMLDivElement>();
	let editor = $state.raw<Editor | null>(null);
	// Bumped on every editor transaction so toolbar `isActive` checks re-evaluate.
	let tick = $state(0);

	let loading = $state(true);
	let loadError = $state<string | null>(null);
	let title = $state('');
	let hasDraft = $state(false);
	let isPublished = $state(false);
	let lastSaved = $state<Date | null>(null);
	let dirty = $state(false);
	let saving = $state(false);
	let publishing = $state(false);
	let notice = $state<string | null>(null);
	let preview = $state<PageViewDto | null>(null);
	let previewLoading = $state(false);

	const form = new FormState();
	let saveTimer: ReturnType<typeof setTimeout> | undefined;
	let changeCounter = 0;
	let savePromise: Promise<boolean> | null = null;

	let imagePicker = $state<AssetPickerModal>();
	let filePicker = $state<AssetPickerModal>();
	let linkPrompt = $state<UrlPromptModal>();
	let youtubePrompt = $state<UrlPromptModal>();
	let discountModal = $state<DiscountListModal>();
	let componentPickerDialog = $state<HTMLDialogElement>();
	let settingsDialog = $state<HTMLDialogElement>();
	let discardDialog = $state<HTMLDialogElement>();
	let closeDialog = $state<HTMLDialogElement>();

	let settingsTarget = $state<{
		name: string;
		settings: ComponentSettings;
		apply: (settings: ComponentSettings) => void;
	} | null>(null);
	const SettingsForm = $derived(
		settingsTarget ? pageComponents[settingsTarget.name]?.settings : undefined
	);

	const canManage = $derived(session.hasPermission(BluePermission.PagesManage));

	// ---- Loading & saving -------------------------------------------------------------------

	function plain<T>(value: T): T {
		return JSON.parse(JSON.stringify(value));
	}

	/**
	 * Editor-ready copy of stored content. A new page's draft is `{ type: 'doc', content: [] }`,
	 * which violates ProseMirror's `block+` schema for the doc node: loading it as-is leaves the
	 * editor in an invalid state where the first edits get swallowed by schema repair.
	 */
	function editorContent(value: unknown): Record<string, unknown> {
		const doc = plain(value) as { type?: string; content?: unknown[] } | null;
		if (!doc || doc.type !== 'doc' || !Array.isArray(doc.content) || doc.content.length === 0) {
			return { type: 'doc', content: [{ type: 'paragraph' }] };
		}
		return doc;
	}

	onMount(() => {
		let destroyed = false;
		let instance: Editor | null = null;

		apiClient
			.getPageDraft(pageId)
			.then((draft) => {
				if (destroyed || !element) return;
				title = draft.title;
				hasDraft = draft.hasDraft;
				isPublished = draft.isPublished;
				lastSaved = draft.draftUpdatedAt ? new Date(draft.draftUpdatedAt) : null;
				instance = new Editor({
					element,
					extensions: pageEditorExtensions({
						pageId,
						editComponentSettings: openSettings,
						editDiscounts: (items, apply) => discountModal?.open(items, apply)
					}),
					content: editorContent(draft.content),
					editorProps: {
						attributes: {
							class:
								'prose max-w-none min-h-[320px] px-4 py-3 focus:outline-none prose-a:text-primary-hover'
						},
						handleKeyDown: (_view, event) => handleSlashKey(event),
						handleDrop: (view, event, _slice, moved) => !moved && handleFiles(view, event, 'drop'),
						handlePaste: (view, event) => handleFiles(view, event, 'paste')
					},
					onTransaction: () => {
						tick++;
						updateSlash();
					},
					onUpdate: () => markDirty()
				});
				editor = instance;
			})
			.catch((e) => {
				loadError = apiErrorMessage(e, 'Het concept kon niet worden geladen.');
			})
			.finally(() => {
				loading = false;
			});

		const beforeUnload = (event: BeforeUnloadEvent) => {
			if (dirty) event.preventDefault();
		};
		window.addEventListener('beforeunload', beforeUnload);

		return () => {
			destroyed = true;
			clearTimeout(saveTimer);
			window.removeEventListener('beforeunload', beforeUnload);
			instance?.destroy();
		};
	});

	function markDirty() {
		dirty = true;
		changeCounter++;
		clearTimeout(saveTimer);
		saveTimer = setTimeout(() => void save(), AUTOSAVE_MS);
	}

	/** Saves the draft if there are unsaved changes; resolves to false when saving failed. */
	async function save(): Promise<boolean> {
		clearTimeout(saveTimer);
		if (savePromise) await savePromise;
		if (!dirty || !editor) return !form.formError;

		const counter = changeCounter;
		const request = SavePageDraftRequest.fromJS({
			title,
			content: JsonElement.fromJS(editor.getJSON())
		});
		let ok = false;
		saving = true;
		savePromise = (async () => {
			await form.submit(async () => {
				const draft = await apiClient.savePageDraft(pageId, request);
				hasDraft = draft.hasDraft;
				isPublished = draft.isPublished;
				lastSaved = draft.draftUpdatedAt ? new Date(draft.draftUpdatedAt) : new Date();
				ok = true;
			});
			// Only clear the dirty flag if nothing changed while the request was in flight.
			if (ok && counter === changeCounter) dirty = false;
			return ok;
		})();
		try {
			return await savePromise;
		} finally {
			savePromise = null;
			saving = false;
		}
	}

	async function publish() {
		publishing = true;
		try {
			if (!(await save())) return;
			await form.submit(async () => {
				await apiClient.publishPage(pageId);
				dirty = false;

				// eslint-disable-next-line svelte/no-navigation-without-resolve -- current pathname (drops the edit query), not a literal resolve() can check
				await goto(appPage.url.pathname, { refreshAll: true });
			});
		} finally {
			publishing = false;
		}
	}

	async function discard() {
		await form.submit(async () => {
			clearTimeout(saveTimer);
			const draft = await apiClient.discardPageDraft(pageId);
			title = draft.title;
			hasDraft = draft.hasDraft;
			lastSaved = null;
			editor?.commands.setContent(editorContent(draft.content), { emitUpdate: false });
			dirty = false;
			preview = null;
			notice = 'Wijzigingen verworpen.';
		});
	}

	async function togglePreview() {
		if (preview) {
			preview = null;
			return;
		}
		previewLoading = true;
		try {
			if (!(await save())) return;
			await form.submit(async () => {
				preview = plain(await apiClient.previewPageDraft(pageId));
			});
		} finally {
			previewLoading = false;
		}
	}

	function close() {
		if (dirty) closeDialog?.showModal();
		else leave();
	}

	function leave() {
		dirty = false;

		// eslint-disable-next-line svelte/no-navigation-without-resolve -- current pathname (drops the edit query), not a literal resolve() can check
		void goto(appPage.url.pathname, { refreshAll: true });
	}

	const status = $derived.by(() => {
		if (saving) return 'Opslaan…';
		if (dirty) return 'Niet opgeslagen';
		if (hasDraft)
			return lastSaved
				? `Concept opgeslagen ${lastSaved.toLocaleTimeString('nl-NL', { hour: '2-digit', minute: '2-digit' })}`
				: 'Concept opgeslagen';
		return isPublished ? 'Gepubliceerd' : 'Nog niet gepubliceerd';
	});

	// ---- Insert actions ---------------------------------------------------------------------

	type Action = {
		id: string;
		label: string;
		icon: Component;
		run: () => void;
		active?: () => boolean;
		/** Shown in the '/' menu (block-level actions only). */
		slash?: boolean;
	};

	const chain = () => editor!.chain().focus();

	const actions: Action[] = [
		{
			id: 'h2',
			label: 'Kop 2',
			icon: Heading2,
			slash: true,
			run: () => chain().toggleHeading({ level: 2 }).run(),
			active: () => !!editor?.isActive('heading', { level: 2 })
		},
		{
			id: 'h3',
			label: 'Kop 3',
			icon: Heading3,
			slash: true,
			run: () => chain().toggleHeading({ level: 3 }).run(),
			active: () => !!editor?.isActive('heading', { level: 3 })
		},
		{
			id: 'h4',
			label: 'Kop 4',
			icon: Heading4,
			slash: true,
			run: () => chain().toggleHeading({ level: 4 }).run(),
			active: () => !!editor?.isActive('heading', { level: 4 })
		},
		{
			id: 'bold',
			label: 'Vet',
			icon: Bold,
			run: () => chain().toggleBold().run(),
			active: () => !!editor?.isActive('bold')
		},
		{
			id: 'italic',
			label: 'Cursief',
			icon: Italic,
			run: () => chain().toggleItalic().run(),
			active: () => !!editor?.isActive('italic')
		},
		{
			id: 'strike',
			label: 'Doorhalen',
			icon: Strikethrough,
			run: () => chain().toggleStrike().run(),
			active: () => !!editor?.isActive('strike')
		},
		{
			id: 'link',
			label: 'Link',
			icon: LinkIcon,
			run: () => linkPrompt?.open((editor?.getAttributes('link').href as string) ?? ''),
			active: () => !!editor?.isActive('link')
		},
		{
			id: 'bulletList',
			label: 'Opsomming',
			icon: List,
			slash: true,
			run: () => chain().toggleBulletList().run(),
			active: () => !!editor?.isActive('bulletList')
		},
		{
			id: 'orderedList',
			label: 'Genummerde lijst',
			icon: ListOrdered,
			slash: true,
			run: () => chain().toggleOrderedList().run(),
			active: () => !!editor?.isActive('orderedList')
		},
		{
			id: 'quote',
			label: 'Citaat',
			icon: Quote,
			slash: true,
			run: () => chain().toggleBlockquote().run(),
			active: () => !!editor?.isActive('blockquote')
		},
		{
			id: 'hr',
			label: 'Scheidingslijn',
			icon: Minus,
			slash: true,
			run: () => chain().setHorizontalRule().run()
		},
		{
			id: 'image',
			label: 'Afbeelding',
			icon: ImageIcon,
			slash: true,
			run: () => imagePicker?.open()
		},
		{ id: 'file', label: 'Bestand', icon: Paperclip, slash: true, run: () => filePicker?.open() },
		{
			id: 'youtube',
			label: 'YouTube-video',
			icon: CirclePlay,
			slash: true,
			run: () => youtubePrompt?.open()
		},
		{
			id: 'discounts',
			label: 'Kortingen',
			icon: BadgePercent,
			slash: true,
			run: () =>
				discountModal?.open([], (items) => insertBlock({ type: 'discountList', attrs: { items } }))
		},
		{
			id: 'component',
			label: 'Component',
			icon: Puzzle,
			slash: true,
			run: () => componentPickerDialog?.showModal()
		}
	];

	const inLink = $derived.by(() => {
		void tick;
		return !!editor?.isActive('link');
	});

	function isActive(action: Action): boolean {
		void tick;
		return action.active?.() ?? false;
	}

	/**
	 * Inserts a block node at the cursor. If a block (e.g. a just-inserted image) is node-selected,
	 * the new block goes after it instead of replacing it.
	 */
	function insertBlock(node: { type: string; attrs: Record<string, unknown> }) {
		if (!editor) return;
		const { selection } = editor.state;
		if (selection instanceof NodeSelection) {
			editor.chain().focus().insertContentAt(selection.to, node).run();
		} else {
			chain().insertContent(node).run();
		}
	}

	function insertImage(asset: PageAssetDto) {
		insertBlock({
			type: 'pageImage',
			attrs: { assetId: asset.id, caption: null, align: 'center' }
		});
	}

	function insertFile(asset: PageAssetDto) {
		insertBlock({ type: 'pageFile', attrs: { assetId: asset.id, label: asset.fileName } });
	}

	function applyLink(href: string) {
		if (!editor) return;
		if (editor.state.selection.empty && !editor.isActive('link')) {
			chain()
				.insertContent({ type: 'text', text: href, marks: [{ type: 'link', attrs: { href } }] })
				.run();
		} else {
			chain().extendMarkRange('link').setLink({ href }).run();
		}
	}

	// ---- Components -------------------------------------------------------------------------

	function openSettings(
		name: string,
		settings: ComponentSettings,
		apply: (settings: ComponentSettings) => void
	) {
		settingsTarget = { name, settings: plain(settings), apply };
		settingsDialog?.showModal();
	}

	function pickComponent(name: string) {
		componentPickerDialog?.close();
		const entry = pageComponents[name];
		// Only insert once the settings are confirmed, so the document never holds an invalid component.
		openSettings(name, entry.defaultSettings(), (settings) =>
			insertBlock({ type: 'component', attrs: { name, settings } })
		);
	}

	function closeSettings() {
		settingsDialog?.close();
		settingsTarget = null;
	}

	// ---- Drag & drop / paste uploads --------------------------------------------------------

	function handleFiles(
		view: EditorView,
		event: DragEvent | ClipboardEvent,
		mode: 'drop' | 'paste'
	) {
		const files =
			mode === 'drop'
				? (event as DragEvent).dataTransfer?.files
				: (event as ClipboardEvent).clipboardData?.files;
		const accepted = Array.from(files ?? []).filter((f) => kindOf(f));
		if (!accepted.length) return false;
		event.preventDefault();

		let pos: number | undefined;
		if (mode === 'drop') {
			const drag = event as DragEvent;
			pos = view.posAtCoords({ left: drag.clientX, top: drag.clientY })?.pos;
		}
		void uploadAndInsert(accepted, pos);
		return true;
	}

	async function uploadAndInsert(files: File[], pos: number | undefined) {
		for (const file of files) {
			const problem = checkFile(file);
			if (problem) {
				notice = `${file.name}: ${problem}`;
				continue;
			}
			notice = `${file.name} uploaden…`;
			try {
				const asset = await uploadPageAsset(pageId, file);
				const node =
					asset.kind === PageAssetKind.Image
						? { type: 'pageImage', attrs: { assetId: asset.id, caption: null, align: 'center' } }
						: { type: 'pageFile', attrs: { assetId: asset.id, label: asset.fileName } };
				if (pos !== undefined) editor?.chain().insertContentAt(pos, node).run();
				else insertBlock(node);
				notice = null;
			} catch (e) {
				notice = `${file.name}: ${apiErrorMessage(e, 'Uploaden mislukt.')}`;
			}
		}
	}

	// ---- Slash menu -------------------------------------------------------------------------

	const slashActions = actions.filter((a) => a.slash);
	let slash = $state<{ top: number; left: number; query: string; from: number; to: number } | null>(
		null
	);
	let slashIndex = $state(0);
	const slashMatches = $derived(
		slash
			? slashActions.filter((a) => a.label.toLowerCase().includes(slash!.query.toLowerCase()))
			: []
	);

	// Opens the menu while the cursor sits at the end of a paragraph whose text starts with '/'.
	function updateSlash() {
		if (!editor || !element) return;
		const { selection } = editor.state;
		const cursor = selection.$from;
		const text = cursor.parent.textContent;
		if (
			!selection.empty ||
			cursor.parent.type.name !== 'paragraph' ||
			!text.startsWith('/') ||
			cursor.parentOffset !== text.length ||
			text.includes(' ') ||
			text.length > 20
		) {
			slash = null;
			return;
		}
		const coords = editor.view.coordsAtPos(cursor.pos);
		const box = element.getBoundingClientRect();
		const query = text.slice(1);
		if (slash?.query !== query) slashIndex = 0;
		slash = {
			top: coords.bottom - box.top + 4,
			left: coords.left - box.left,
			query,
			from: cursor.start(),
			to: cursor.pos
		};
	}

	function runSlash(action: Action) {
		if (!editor || !slash) return;
		const { from, to } = slash;
		slash = null;
		editor.chain().focus().deleteRange({ from, to }).run();
		action.run();
	}

	function handleSlashKey(event: KeyboardEvent): boolean {
		if (!slash || !slashMatches.length) return false;
		if (event.key === 'ArrowDown') {
			slashIndex = (slashIndex + 1) % slashMatches.length;
		} else if (event.key === 'ArrowUp') {
			slashIndex = (slashIndex - 1 + slashMatches.length) % slashMatches.length;
		} else if (event.key === 'Enter') {
			runSlash(slashMatches[slashIndex]);
		} else if (event.key === 'Escape') {
			slash = null;
		} else {
			return false;
		}
		event.preventDefault();
		return true;
	}
</script>

<div class="mt-6">
	<!-- Draft bar -->
	<div
		class="sticky top-0 z-20 -mx-4 mb-4 flex flex-col gap-3 border-b border-gray-200 bg-white/95 px-4 py-3 backdrop-blur sm:-mx-6 sm:px-6"
	>
		<div class="flex flex-wrap items-center gap-2">
			<span class="inline-flex items-center gap-1.5 text-sm text-gray-600">
				<Pencil class="size-4" />
				{status}
			</span>
			<div class="ml-auto flex flex-wrap items-center gap-2">
				{#if canManage}
					<Button href="/tools/pages/{pageId}/revisions" variant="secondary" size="sm">
						<History class="size-4" /> Revisies
					</Button>
				{/if}
				<Button
					variant="secondary"
					size="sm"
					disabled={!editor}
					loading={previewLoading}
					onclick={togglePreview}
				>
					<Eye class="size-4" />
					{preview ? 'Bewerken' : 'Voorbeeld'}
				</Button>
				<Button
					variant="secondary"
					size="sm"
					disabled={!editor || (!hasDraft && !dirty)}
					onclick={() => discardDialog?.showModal()}
				>
					Wijzigingen verwerpen
				</Button>
				<Button
					variant="secondary"
					size="sm"
					disabled={!editor || !dirty}
					loading={saving}
					onclick={() => void save()}
				>
					Opslaan
				</Button>
				<Button
					size="sm"
					disabled={!editor || (!hasDraft && !dirty && isPublished)}
					loading={publishing}
					onclick={publish}
				>
					Publiceren
				</Button>
				<Button variant="secondary" size="sm" onclick={close}>Sluiten</Button>
			</div>
		</div>
		{#if form.formError}
			<BlueAlert level={AlertLevel.Danger}>{form.formError}</BlueAlert>
		{/if}
		{#if notice}
			<BlueAlert level={AlertLevel.Info}>{notice}</BlueAlert>
		{/if}
	</div>

	{#if loading}
		<div class="flex justify-center py-12"><Spinner /></div>
	{:else if loadError}
		<BlueAlert level={AlertLevel.Danger}>{loadError}</BlueAlert>
	{/if}

	{#if preview}
		<div class="rounded-md border border-dashed border-gray-300 p-6">
			<p class="mb-4 text-xs font-medium tracking-wide text-gray-500 uppercase">Voorbeeld</p>
			<h1 class="mb-6 text-2xl font-bold text-gray-900">{preview.title}</h1>
			<ContentRenderer
				content={preview.content}
				componentData={preview.componentData}
				pageId={preview.id}
				canEdit
			/>
		</div>
	{/if}

	<div class:hidden={!!preview || loading || !!loadError}>
		<label class="mb-3 flex flex-col gap-1">
			<span class="text-sm font-medium text-gray-700">Titel</span>
			<input
				type="text"
				bind:value={title}
				oninput={markDirty}
				maxlength="200"
				class="rounded-md text-lg font-semibold {form.errorsFor('title').length
					? 'border-red-500'
					: 'border-gray-300'}"
			/>
			{#each form.errorsFor('title') as message (message)}
				<span class="text-sm text-red-600">{message}</span>
			{/each}
		</label>

		<div class="rounded-md border border-gray-300">
			<div
				class="flex flex-wrap gap-0.5 border-b border-gray-200 bg-gray-50 p-1"
				role="toolbar"
				aria-label="Opmaak"
			>
				{#each actions as action (action.id)}
					{@const Icon = action.icon}
					<button
						type="button"
						title={action.label}
						aria-label={action.label}
						aria-pressed={isActive(action)}
						disabled={!editor}
						class="rounded p-1.5 text-gray-700 hover:bg-gray-200 disabled:opacity-40 {isActive(
							action
						)
							? 'bg-gray-200 text-gray-900'
							: ''}"
						onmousedown={(e) => e.preventDefault()}
						onclick={action.run}
					>
						<Icon class="size-4" />
					</button>
				{/each}
			</div>
			<div class="relative">
				<div bind:this={element}></div>
				{#if slash && slashMatches.length}
					<ul
						class="absolute z-30 w-56 overflow-hidden rounded-md border border-gray-200 bg-white py-1 text-sm shadow-lg"
						style="top: {slash.top}px; left: {slash.left}px"
						role="listbox"
					>
						{#each slashMatches as action, i (action.id)}
							{@const Icon = action.icon}
							<li role="option" aria-selected={i === slashIndex}>
								<button
									type="button"
									class="flex w-full items-center gap-2 px-3 py-1.5 text-left {i === slashIndex
										? 'bg-gray-100'
										: 'hover:bg-gray-50'}"
									onmousedown={(e) => {
										e.preventDefault();
										runSlash(action);
									}}
								>
									<Icon class="size-4 text-gray-500" />
									{action.label}
								</button>
							</li>
						{/each}
					</ul>
				{/if}
			</div>
		</div>
		<p class="mt-2 text-xs text-gray-500">
			Tip: typ <kbd class="rounded border border-gray-300 px-1">/</kbd> aan het begin van een regel om
			een blok in te voegen, of sleep afbeeldingen en bestanden direct in de tekst.
		</p>
	</div>
</div>

<AssetPickerModal
	bind:this={imagePicker}
	{pageId}
	kind={PageAssetKind.Image}
	onPick={insertImage}
/>
<AssetPickerModal
	bind:this={filePicker}
	{pageId}
	kind={PageAssetKind.Document}
	onPick={insertFile}
/>

<DiscountListModal bind:this={discountModal} {pageId} />

<UrlPromptModal
	bind:this={linkPrompt}
	title="Link"
	label="Adres"
	placeholder="https://… of /agenda"
	help="Een webadres (https://), e-mailadres (mailto:) of een pad op deze site (/…)."
	validate={(value) => (isSafeHref(value) ? null : 'Ongeldig adres.')}
	onSubmit={applyLink}
	onRemove={inLink ? () => chain().extendMarkRange('link').unsetLink().run() : undefined}
/>

<UrlPromptModal
	bind:this={youtubePrompt}
	title="YouTube-video invoegen"
	label="YouTube-link"
	placeholder="https://www.youtube.com/watch?v=…"
	validate={(value) => (parseYouTubeId(value) ? null : 'Dit is geen geldige YouTube-link.')}
	onSubmit={(value) => insertBlock({ type: 'youtube', attrs: { videoId: parseYouTubeId(value) } })}
/>

<Modal bind:dialog={componentPickerDialog} maxWidth="max-w-md">
	<div class="flex flex-col gap-4 p-6">
		<h2 class="text-lg font-semibold text-gray-900">Component invoegen</h2>
		<ul class="divide-y divide-gray-200 rounded-md border border-gray-200">
			{#each Object.entries(pageComponents) as [name, entry] (name)}
				<li>
					<button
						type="button"
						class="w-full px-4 py-3 text-left hover:bg-gray-50"
						onclick={() => pickComponent(name)}
					>
						<div class="font-medium text-gray-900">{entry.label}</div>
						<div class="text-sm text-gray-500">{entry.description}</div>
					</button>
				</li>
			{/each}
		</ul>
		<div class="flex justify-end">
			<Button variant="secondary" size="sm" onclick={() => componentPickerDialog?.close()}>
				Annuleren
			</Button>
		</div>
	</div>
</Modal>

<Modal bind:dialog={settingsDialog} maxWidth="max-w-lg">
	<div class="p-6">
		{#if settingsTarget && SettingsForm}
			<h2 class="mb-4 text-lg font-semibold text-gray-900">
				{pageComponents[settingsTarget.name].label} — instellingen
			</h2>
			{#key settingsTarget}
				<SettingsForm
					settings={settingsTarget.settings}
					onSave={(settings) => {
						settingsTarget?.apply(settings);
						closeSettings();
					}}
					onCancel={closeSettings}
				/>
			{/key}
		{/if}
	</div>
</Modal>

<ConfirmDialog
	bind:dialog={discardDialog}
	message="Alle wijzigingen sinds de laatste publicatie gaan verloren. Doorgaan?"
	confirmLabel="Wijzigingen verwerpen"
	onConfirm={discard}
/>

<ConfirmDialog
	bind:dialog={closeDialog}
	message="Er zijn niet-opgeslagen wijzigingen. Toch sluiten?"
	confirmLabel="Sluiten zonder opslaan"
	onConfirm={leave}
/>
