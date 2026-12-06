import { refreshAll } from '$app/navigation';
import { apiClient } from '#lib/api/client.ts';
import { LoginRequest } from '#lib/api/apiClient.ts';
import { session } from './session.svelte';

export async function login(email: string, password: string): Promise<void> {
	const result = await apiClient.login(new LoginRequest({ email, password }));
	session.setUserFromAccessToken(result.accessToken);
	await refreshAll();
}

export async function logout(): Promise<void> {
	try {
		await apiClient.logout();
	} finally {
		session.clear();
		await refreshAll();
	}
}
