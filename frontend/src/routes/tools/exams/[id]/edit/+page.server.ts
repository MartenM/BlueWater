import { requirePermission } from '#lib/server/auth.ts';
import { BluePermission } from '#lib/api/apiClient.ts';
import { resolve } from '$app/paths';
import type { PageServerLoad } from './$types';

export const load: PageServerLoad = ({ params, locals }) => {
	requirePermission(
		locals.user,
		BluePermission.ExamsModify,
		resolve('/tools/exams/[id]', { id: params.id })
	);
};
