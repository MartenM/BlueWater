<script lang="ts">
	import { goto } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { apiClient } from '#lib/api/client.ts';
	import { PageHeader, ExamTypeForm, breadcrumbs } from '#lib';
	import type { UpsertExamTypeRequest } from '#lib/api/apiClient.ts';

	$effect(() => {
		breadcrumbs.set([
			{ label: 'Examentypes', href: '/tools/exams' },
			{ label: 'Nieuw examentype' }
		]);
		return () => breadcrumbs.clear();
	});

	async function handleCreate(request: UpsertExamTypeRequest) {
		const created = await apiClient.typesPOST(request);
		goto(resolve('/tools/exams/[id]', { id: created.id }));
	}
</script>

<PageHeader title="Nieuw examentype" />

<ExamTypeForm submitLabel="Aanmaken" onSubmit={handleCreate} />
