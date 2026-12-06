import type { Handle } from '@sveltejs/kit/hooks';
import { resolveUserFromCookies } from '#lib/server/auth.ts';

export const handle: Handle = async ({ event, resolve }) => {
	event.locals.user = await resolveUserFromCookies(event.cookies, event.fetch);
	return resolve(event);
};
