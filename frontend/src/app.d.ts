// See https://svelte.dev/docs/kit/types#app.d.ts
// for information about these interfaces
import type { SessionUser } from '#lib/auth/session.svelte.ts';
import type { PageMeta } from '#lib/site.ts';

declare global {
	namespace App {
		// interface Error {}
		interface Locals {
			user: SessionUser | null;
		}
		interface PageData {
			user: SessionUser | null;
			meta?: PageMeta;
		}
		// interface PageState {}
		// interface Platform {}
	}
}

export {};
