import { BluePermission } from '#lib/api/apiClient.ts';
import { resolve } from '$app/paths';
import { redirect } from '@sveltejs/kit';
import type { LayoutServerLoad } from './$types';

export const load: LayoutServerLoad = ({ locals }) => {
	const permissions = locals.user?.permissions ?? [];
	if (
		!permissions.includes(BluePermission.AdminViewSettings) &&
		!permissions.includes(BluePermission.AdminModifySettings)
	) {
		redirect(303, resolve('/'));
	}
};
