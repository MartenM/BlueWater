import { expect, test } from '@playwright/test';
import { createPublishedAlbumWithPhoto } from './gallery-helpers';

const ADMIN_NAME = 'Admin der Localhost';

test("an approved tag puts the photo in the member's profile Foto's tab", async ({ page }) => {
	const albumTitle = `E2E Profiel ${Date.now()}`;
	const albumId = await createPublishedAlbumWithPhoto(page, albumTitle);

	await page.goto(`/gallery/${albumId}`);
	await page.waitForLoadState('networkidle');
	await page
		.getByRole('link')
		.filter({ has: page.getByRole('img', { name: 'Foto' }) })
		.click();
	await page.getByRole('button', { name: 'Ik sta op deze foto!' }).click();
	await expect(page.getByText('Gekoppeld, wacht op goedkeuring.')).toBeVisible();

	await page.goto('/tools/gallery/moderation');
	await page.waitForLoadState('networkidle');
	await page
		.getByRole('row')
		.filter({ hasText: albumTitle })
		.filter({ hasText: ADMIN_NAME })
		.getByRole('button', { name: 'Goedkeuren' })
		.click();
	await expect(
		page.getByRole('row').filter({ hasText: albumTitle }).filter({ hasText: ADMIN_NAME })
	).toHaveCount(0);

	await page.goto('/profile');
	await page.waitForLoadState('networkidle');
	// The teaser (a random tagged photo) shows on the Profiel tab.
	await expect(page.getByRole('button', { name: "Bekijk alle foto's" })).toBeVisible();

	await page.getByRole('button', { name: "Foto's", exact: true }).click();
	await expect(page).toHaveURL(/[?&]tab=photos/);
	await expect(page.getByText(/\d+\s+foto('s)?\s+met\s+\d+\s+anderen?/)).toBeVisible();
	const photoLink = page
		.getByRole('link')
		.filter({ has: page.getByRole('img', { name: `Foto uit ${albumTitle}` }) });
	await expect(photoLink).toBeVisible();

	// The tab is restored from the URL.
	await page.reload();
	await page.waitForLoadState('networkidle');
	await expect(photoLink).toBeVisible();

	await photoLink.click();
	await expect(page).toHaveURL(/\/gallery\/photo\/[0-9a-f-]{36}$/);
	await expect(
		page.getByRole('region', { name: 'Op deze foto' }).getByRole('link', { name: ADMIN_NAME })
	).toBeVisible();
});
