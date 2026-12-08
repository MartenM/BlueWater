import { expect, test } from '@playwright/test';
import { createPublishedAlbumWithPhoto } from './gallery-helpers';

const ADMIN_NAME = 'Admin der Localhost';

test('member tags themselves and proposes a title, a moderator approves both and the tag can be removed', async ({
	page
}) => {
	const albumTitle = `E2E Tags ${Date.now()}`;
	const photoTitle = `E2E titel ${Date.now()}`;
	const albumId = await createPublishedAlbumWithPhoto(page, albumTitle);

	await page.goto(`/gallery/${albumId}`);
	await page.waitForLoadState('networkidle');
	await page
		.getByRole('link')
		.filter({ has: page.getByRole('img', { name: 'Foto' }) })
		.click();
	await expect(page.getByRole('img', { name: `Foto uit ${albumTitle}` })).toBeVisible();
	const photoUrl = page.url();
	const taggedMembers = page.getByRole('region', { name: 'Op deze foto' });

	// Tagging yourself creates a pending tag that isn't shown until approved.
	await page.getByRole('button', { name: 'Ik sta op deze foto!' }).click();
	await expect(page.getByText('Gekoppeld, wacht op goedkeuring.')).toBeVisible();
	await expect(page.getByText('Je koppeling wacht op goedkeuring.')).toBeVisible();
	await expect(taggedMembers.getByText('Nog niemand gekoppeld.')).toBeVisible();

	// Tagging the same member again (via the member search) is refused with the pending status.
	await page.getByPlaceholder('Koppel ander lid...').fill('Admin');
	await page.getByRole('button', { name: ADMIN_NAME }).click();
	await expect(
		page.getByText(`${ADMIN_NAME} is al gekoppeld aan deze foto en wacht op goedkeuring.`)
	).toBeVisible();

	await page.getByLabel('Titel voor deze foto').fill(photoTitle);
	await page.getByRole('button', { name: 'Titel voorstellen' }).click();
	await expect(page.getByText('Titel voorgesteld, wacht op goedkeuring.')).toBeVisible();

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
	await page.getByRole('button', { name: /^Foto titels/ }).click();
	await page
		.getByRole('row')
		.filter({ hasText: photoTitle })
		.getByRole('button', { name: 'Goedkeuren' })
		.click();
	await expect(page.getByRole('row').filter({ hasText: photoTitle })).toHaveCount(0);

	await page.goto(photoUrl);
	await page.waitForLoadState('networkidle');
	await expect(page.getByRole('heading', { name: photoTitle })).toBeVisible();
	await expect(taggedMembers.getByRole('link', { name: ADMIN_NAME })).toBeVisible();

	await page.getByRole('button', { name: 'Ontkoppel mij' }).click();
	await expect(page.getByText('Je bent ontkoppeld.')).toBeVisible();
	await expect(taggedMembers.getByRole('link', { name: ADMIN_NAME })).toHaveCount(0);
	await expect(page.getByRole('button', { name: 'Ik sta op deze foto!' })).toBeVisible();
});
