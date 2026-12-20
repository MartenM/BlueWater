import { expect, test } from '@playwright/test';

// Seeded data (see backend/src/Bluewater.Infra/Seeding/BluewaterContextSeeder.cs): "Delta" is a
// "Skiff", and its linked oar set "Riemen Delta" is of type "Scullriemen".
test('browsing material per type', async ({ page }) => {
	await page.goto('/tools/material');
	await page.waitForLoadState('networkidle');

	// The overview lists types, not material.
	await expect(page.getByRole('link', { name: /^Scullriemen/ })).toBeVisible();
	await expect(page.getByRole('table')).toHaveCount(0);

	await page.getByRole('link', { name: /^Skiff/ }).click();
	await expect(page).toHaveURL(/\?type=/);
	await expect(page.getByRole('heading', { level: 1, name: 'Skiff' })).toBeVisible();
	await expect(page.getByRole('link', { name: 'Delta', exact: true })).toBeVisible();
	await expect(page.getByRole('link', { name: 'Riemen Delta' })).toHaveCount(0);

	// The breadcrumb on a detail page leads back to its type.
	await page.getByRole('link', { name: 'Delta', exact: true }).click();
	const breadcrumb = page.getByRole('navigation', { name: 'Breadcrumb' });
	await breadcrumb.getByRole('link', { name: 'Skiff' }).click();
	await expect(page.getByRole('link', { name: 'Epsilon', exact: true })).toBeVisible();

	await breadcrumb.getByRole('link', { name: 'Materiaal' }).click();
	await expect(page.getByRole('link', { name: /^Scullriemen/ })).toBeVisible();
});

test('searching from the material overview covers all types', async ({ page }) => {
	await page.goto('/tools/material');
	await page.waitForLoadState('networkidle');

	const search = page.getByPlaceholder('Zoeken in al het materiaal...');
	await search.fill('Delta');
	await expect(page.getByRole('link', { name: 'Riemen Delta' })).toBeVisible();
	await expect(page.getByRole('cell', { name: 'Skiff' })).toBeVisible();

	await search.fill('');
	await expect(page.getByRole('link', { name: /^Scullriemen/ })).toBeVisible();
	await expect(page.getByRole('table')).toHaveCount(0);
});
