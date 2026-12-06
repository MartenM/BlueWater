<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { apiClient } from '#lib/api/client.ts';
	import { ExamTypeForm, breadcrumbs, AsyncContent, resource } from '#lib';
	import type { UpsertExamTypeRequest } from '#lib/api/apiClient.ts';
	import type { PageProps } from './$types';

	let { params }: PageProps = $props();

	const examType = resource(() => apiClient.typesGET(params.id));

	$effect(() => {
		breadcrumbs.set([
			{ label: 'Examentypes', href: '/tools/exams' },
			{ label: 'Examentype bewerken' }
		]);
		return () => breadcrumbs.clear();
	});

	async function handleUpdate(request: UpsertExamTypeRequest) {
		await apiClient.typesPUT(params.id, request);
		goto(resolve('/tools/exams/[id]', { id: params.id }));
	}
</script>

<h1 class="text-2xl font-bold text-gray-900">Examentype bewerken</h1>
<div class="mt-6">
	<AsyncContent resource={examType} errorMessage="Examentype kon niet worden geladen.">
		{#snippet children(examType)}
			<ExamTypeForm {examType} submitLabel="Opslaan" onSubmit={handleUpdate} />
		{/snippet}
	</AsyncContent>
</div>
