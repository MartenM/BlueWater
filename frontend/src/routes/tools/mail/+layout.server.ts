import { requirePermission } from '#lib/server/auth.ts';
import { BluePermission } from '#lib/api/apiClient.ts';
import { resolve } from '$app/paths';
import type { LayoutServerLoad } from './$types';

export const load: LayoutServerLoad = ({ locals }) => {
	requirePermission(locals.user, BluePermission.AdminModifyMailTemplates, resolve('/'));
};
