/**
 * Client-side fetched resource: holds `data`/`loading`/`error` for one API call.
 *
 * Call `resource(() => apiClient.foo(params.id))` during component init. The fetch runs in an
 * `$effect` (so never during SSR), and re-runs whenever reactive state read synchronously by the
 * fetcher changes — e.g. navigating from `/foo/1` to `/foo/2` reuses the component but refetches.
 * Such a refetch clears `data` (so nothing renders or derives from the previous record), whereas
 * `reload()` keeps it visible. Responses from superseded requests are ignored. `error` holds the
 * thrown value (ApiException / ProblemDetails, both carry `status`). Render with `<AsyncContent>`.
 */
export class Resource<T> {
	data = $state<T | undefined>(undefined);
	loading = $state(true);
	error = $state<unknown>(null);

	#fetcher: () => Promise<T>;
	#request = 0;

	constructor(fetcher: () => Promise<T>) {
		this.#fetcher = fetcher;
		$effect(() => {
			this.data = undefined;
			this.#run(this.#fetcher());
		});
	}

	/** Refetch, keeping the current data visible while loading. */
	reload(): Promise<void> {
		return this.#run(this.#fetcher());
	}

	async #run(promise: Promise<T>) {
		const request = ++this.#request;
		this.loading = true;
		this.error = null;
		try {
			const data = await promise;
			if (request === this.#request) this.data = data;
		} catch (e) {
			if (request === this.#request) {
				console.error('Resource fetch failed', e);
				this.error = e;
			}
		} finally {
			if (request === this.#request) this.loading = false;
		}
	}
}

/** HTTP status of an error thrown by the generated API client, if it has one. */
export function errorStatus(error: unknown): number | undefined {
	const status = (error as { status?: unknown } | null)?.status;
	return typeof status === 'number' ? status : undefined;
}

export function resource<T>(fetcher: () => Promise<T>): Resource<T> {
	return new Resource(fetcher);
}
