import { defineEnvVars } from '@sveltejs/kit/env';

// Read at runtime (not inlined at build), so one Docker image can be configured per deployment.
export const variables = defineEnvVars({
	PUBLIC_API_BASE_URL: {
		public: true,
		description: 'Base URL of the Bluewater API as reached from the browser.'
	},
	API_BASE_URL_INTERNAL: {
		description: 'Base URL of the Bluewater API as reached from the SvelteKit server.'
	}
});
