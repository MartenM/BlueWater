<script lang="ts">
	import { Upload } from '@lucide/svelte';
	import type { AlbumPhotoDto } from '$lib/api/apiClient';
	import { apiClient } from '$lib/api/client';
	import { extractApiError } from '$lib/forms/apiError';
	import { GALLERY_MAX_UPLOAD_BYTES } from '$lib/gallery';

	let {
		albumId,
		onUploaded
	}: {
		albumId: string;
		onUploaded: (photo: AlbumPhotoDto) => void;
	} = $props();

	type UploadStatus = 'queued' | 'uploading' | 'done' | 'error';
	type UploadItem = { key: number; file: File; status: UploadStatus; message?: string };

	const statusLabels: Record<UploadStatus, string> = {
		queued: 'In wachtrij',
		uploading: 'Uploaden…',
		done: 'Klaar',
		error: 'Fout'
	};

	let items = $state<UploadItem[]>([]);
	let dragging = $state(false);
	let running = false;
	let nextKey = 0;

	function errorMessage(e: unknown): string {
		// BlueValidationException responses are plain ProblemDetails with the reason in `detail`.
		if (typeof e === 'object' && e !== null && 'detail' in e && typeof e.detail === 'string') {
			return e.detail;
		}
		return extractApiError(e).formError ?? 'Uploaden mislukt.';
	}

	function addFiles(files: FileList | null | undefined) {
		if (!files) return;
		for (const file of files) {
			const tooLarge = file.size > GALLERY_MAX_UPLOAD_BYTES;
			items.push({
				key: nextKey++,
				file,
				status: tooLarge ? 'error' : 'queued',
				message: tooLarge ? 'Bestand is groter dan 50 MB.' : undefined
			});
		}
		void processQueue();
	}

	// Uploads run one at a time, one request per file.
	async function processQueue() {
		if (running) return;
		running = true;
		try {
			let item: UploadItem | undefined;
			while ((item = items.find((i) => i.status === 'queued'))) {
				item.status = 'uploading';
				try {
					const photo = await apiClient.photosPOST(albumId, {
						data: item.file,
						fileName: item.file.name
					});
					item.status = 'done';
					onUploaded(photo);
				} catch (e) {
					item.status = 'error';
					item.message = errorMessage(e);
				}
			}
		} finally {
			running = false;
		}
	}

	function handleDrop(event: DragEvent) {
		event.preventDefault();
		dragging = false;
		addFiles(event.dataTransfer?.files);
	}

	function handleChange(event: Event) {
		const input = event.currentTarget as HTMLInputElement;
		addFiles(input.files);
		input.value = '';
	}
</script>

<div class="flex flex-col gap-3">
	<label
		class="flex cursor-pointer flex-col items-center justify-center gap-2 rounded-md border-2 border-dashed px-4 py-8 text-sm text-gray-600 {dragging
			? 'border-primary bg-gray-50'
			: 'border-gray-300'}"
		ondragover={(e) => {
			e.preventDefault();
			dragging = true;
		}}
		ondragleave={() => (dragging = false)}
		ondrop={handleDrop}
	>
		<Upload class="size-6 text-gray-400" aria-hidden="true" />
		<span>Sleep foto's hierheen of klik om te kiezen</span>
		<input
			type="file"
			accept="image/*"
			multiple
			class="sr-only"
			aria-label="Foto's uploaden"
			onchange={handleChange}
		/>
	</label>

	{#if items.length > 0}
		<ul class="divide-y divide-gray-200 rounded-md border border-gray-200 text-sm">
			{#each items as item (item.key)}
				<li class="flex items-center justify-between gap-4 px-3 py-1.5">
					<span class="truncate text-gray-700">{item.file.name}</span>
					<span
						class="shrink-0 {item.status === 'error'
							? 'text-red-600'
							: item.status === 'done'
								? 'text-green-700'
								: 'text-gray-500'}"
					>
						{statusLabels[item.status]}{item.message ? `: ${item.message}` : ''}
					</span>
				</li>
			{/each}
		</ul>
	{/if}
</div>
