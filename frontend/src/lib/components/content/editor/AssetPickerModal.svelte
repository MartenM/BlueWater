<script lang="ts">
	import FileText from '@lucide/svelte/icons/file-text';
	import Upload from '@lucide/svelte/icons/upload';
	import { PageAssetKind, PageAssetStatus, type PageAssetDto } from '#lib/api/apiClient.ts';
	import { apiClient } from '#lib/api/client.ts';
	import Button from '#lib/components/common/Button.svelte';
	import Modal from '#lib/components/common/Modal.svelte';
	import Spinner from '#lib/components/Spinner.svelte';
	import { pageAssetUrl } from '#lib/content/assets.ts';
	import { acceptFor, checkFile, uploadPageAsset } from '#lib/content/editor/upload.ts';
	import { formatBytes } from '#lib/content/editor/util.ts';
	import { apiErrorMessage } from '#lib/gallery.ts';

	let {
		pageId,
		kind,
		onPick
	}: {
		pageId: string;
		kind: PageAssetKind;
		onPick: (asset: PageAssetDto) => void;
	} = $props();

	let dialog = $state<HTMLDialogElement>();
	let assets = $state<PageAssetDto[]>([]);
	let loading = $state(false);
	let loadError = $state<string | null>(null);
	let uploads = $state<{ key: number; name: string; error?: string }[]>([]);
	let dragging = $state(false);
	let nextKey = 0;

	const visible = $derived(assets.filter((a) => a.kind === kind));
	const isImage = $derived(kind === PageAssetKind.Image);

	// While images are being resized in the background, poll so their thumbnails appear.
	$effect(() => {
		// Read `visible` first: `dialog.open` isn't reactive, so checking it first would leave nothing to track.
		const processing = visible.some((a) => a.status === PageAssetStatus.Processing);
		if (!processing || !dialog?.open) return;
		const timer = setTimeout(() => void refresh(true), 3000);
		return () => clearTimeout(timer);
	});

	export function open() {
		uploads = [];
		dialog?.showModal();
		void refresh();
	}

	async function refresh(silent = false) {
		if (!silent) loading = true;
		loadError = null;
		try {
			assets = (await apiClient.listPageAssets(pageId)).sort(
				(a, b) => new Date(b.createdAt).getTime() - new Date(a.createdAt).getTime()
			);
		} catch (e) {
			loadError = apiErrorMessage(e, 'Bestanden laden mislukt.');
		} finally {
			loading = false;
		}
	}

	async function addFiles(files: FileList | null | undefined) {
		if (!files) return;
		for (const file of files) {
			const key = nextKey++;
			const problem = checkFile(file, kind);
			uploads.push({ key, name: file.name, error: problem ?? undefined });
			if (problem) continue;
			try {
				const asset = await uploadPageAsset(pageId, file);
				uploads = uploads.filter((u) => u.key !== key);
				assets = [asset, ...assets];
			} catch (e) {
				const item = uploads.find((u) => u.key === key);
				if (item) item.error = apiErrorMessage(e, 'Uploaden mislukt.');
			}
		}
	}

	function pick(asset: PageAssetDto) {
		dialog?.close();
		onPick(asset);
	}
</script>

<Modal bind:dialog maxWidth="max-w-2xl">
	<div class="flex max-h-[80vh] flex-col gap-4 p-6">
		<h2 class="text-lg font-semibold text-gray-900">
			{isImage ? 'Afbeelding invoegen' : 'Bestand invoegen'}
		</h2>

		<label
			class="flex cursor-pointer flex-col items-center justify-center gap-2 rounded-md border-2 border-dashed px-4 py-6 text-sm text-gray-600 {dragging
				? 'border-primary bg-gray-50'
				: 'border-gray-300'}"
			ondragover={(e) => {
				e.preventDefault();
				dragging = true;
			}}
			ondragleave={() => (dragging = false)}
			ondrop={(e) => {
				e.preventDefault();
				dragging = false;
				void addFiles(e.dataTransfer?.files);
			}}
		>
			<Upload class="size-6 text-gray-400" aria-hidden="true" />
			<span>Sleep {isImage ? 'afbeeldingen' : 'bestanden'} hierheen of klik om te uploaden</span>
			<span class="text-xs text-gray-500">{acceptFor(kind)} — max. 25 MB</span>
			<input
				type="file"
				accept={acceptFor(kind)}
				multiple
				class="sr-only"
				onchange={(e) => {
					void addFiles(e.currentTarget.files);
					e.currentTarget.value = '';
				}}
			/>
		</label>

		{#if uploads.length}
			<ul class="divide-y divide-gray-200 rounded-md border border-gray-200 text-sm">
				{#each uploads as upload (upload.key)}
					<li class="flex items-center justify-between gap-4 px-3 py-1.5">
						<span class="truncate text-gray-700">{upload.name}</span>
						{#if upload.error}
							<span class="shrink-0 text-red-600">{upload.error}</span>
						{:else}
							<span class="shrink-0 text-gray-500">Uploaden…</span>
						{/if}
					</li>
				{/each}
			</ul>
		{/if}

		<div class="min-h-0 overflow-y-auto">
			{#if loading}
				<div class="flex justify-center py-6"><Spinner /></div>
			{:else if loadError}
				<p class="text-sm text-red-600">{loadError}</p>
			{:else if !visible.length}
				<p class="text-sm text-gray-500">
					Nog geen {isImage ? 'afbeeldingen' : 'bestanden'} op deze pagina.
				</p>
			{:else if isImage}
				<ul class="grid grid-cols-3 gap-3 sm:grid-cols-4">
					{#each visible as asset (asset.id)}
						<li>
							<button
								type="button"
								class="flex aspect-square w-full items-center justify-center overflow-hidden rounded-md border border-gray-200 bg-gray-50 hover:border-primary"
								title={asset.fileName}
								disabled={asset.status === PageAssetStatus.Failed}
								onclick={() => pick(asset)}
							>
								{#if asset.status === PageAssetStatus.Processing}
									<span class="p-2 text-xs text-gray-500">Wordt verwerkt…</span>
								{:else if asset.status === PageAssetStatus.Failed}
									<span class="p-2 text-xs text-red-600">Verwerking mislukt</span>
								{:else}
									<img
										src={pageAssetUrl(asset.id, 'thumbnail')}
										alt={asset.fileName}
										class="size-full object-cover"
									/>
								{/if}
							</button>
						</li>
					{/each}
				</ul>
			{:else}
				<ul class="divide-y divide-gray-200 rounded-md border border-gray-200">
					{#each visible as asset (asset.id)}
						<li>
							<button
								type="button"
								class="flex w-full items-center gap-3 px-3 py-2 text-left text-sm hover:bg-gray-50"
								onclick={() => pick(asset)}
							>
								<FileText class="size-4 shrink-0 text-gray-500" />
								<span class="truncate text-gray-900">{asset.fileName}</span>
								<span class="ml-auto shrink-0 text-gray-500">{formatBytes(asset.size)}</span>
							</button>
						</li>
					{/each}
				</ul>
			{/if}
		</div>

		<div class="flex justify-end">
			<Button type="button" variant="secondary" size="sm" onclick={() => dialog?.close()}>
				Sluiten
			</Button>
		</div>
	</div>
</Modal>
