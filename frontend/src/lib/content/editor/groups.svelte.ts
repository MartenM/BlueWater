import type { UserGroupDto } from '#lib/api/apiClient.ts';
import { apiClient } from '#lib/api/client.ts';

// Lazily loaded list of user groups, shared by the component node views and the member list
// settings form. Requires AdminViewGroups; without it `error` is set and names fall back.
let groups = $state<UserGroupDto[] | null>(null);
let error = $state(false);
let pending: Promise<void> | null = null;

export function loadGroups(): Promise<void> {
	pending ??= apiClient
		.userGroupsAll()
		.then((result) => {
			groups = result.sort((a, b) => a.name.localeCompare(b.name, 'nl'));
		})
		.catch(() => {
			error = true;
		});
	return pending;
}

export const userGroups = {
	get list() {
		return groups;
	},
	get error() {
		return error;
	}
};

export function groupName(id: string): string | undefined {
	void loadGroups();
	return groups?.find((g) => g.id === id)?.name;
}
