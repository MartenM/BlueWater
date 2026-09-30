import { expect, test } from '@playwright/test';
import { createPublishedAlbumWithPhoto } from './gallery-helpers';

function futureDateInputValue(daysAhead: number): string {
	const date = new Date();
	date.setDate(date.getDate() + daysAhead);
	return date.toISOString().slice(0, 10);
}

test('an album linked to an agenda item shows on the agenda page and links back', async ({
	page
}) => {
	const stamp = Date.now();
	const agendaTitle = `E2E regatta ${stamp}`;
	const albumTitle = `E2E agenda-album ${stamp}`;

	await page.goto('/agenda/new');
	await page.waitForLoadState('networkidle');
	await page.getByLabel('Titel').fill(agendaTitle);
	await page
		.getByLabel('Omschrijving')
		.fill('Een omschrijving voor de e2e test van het fotoalbum.');
	await page.getByLabel('Datum', { exact: true }).fill(futureDateInputValue(1));
	await page.getByRole('button', { name: 'Plaatsen' }).click();
	await expect(page).toHaveURL(/\/agenda\/[0-9a-f-]+$/);
	const agendaUrl = new URL(page.url()).pathname;

	// No album linked yet: the photos section stays hidden.
	await expect(page.getByRole('heading', { name: "Foto's" })).toHaveCount(0);

	const albumId = await createPublishedAlbumWithPhoto(page, albumTitle);

	await page.getByPlaceholder('Zoek een agenda-item...').fill(agendaTitle);
	await page.getByRole('button', { name: agendaTitle }).click();
	await expect(page.getByText(agendaTitle)).toBeVisible();
	await page.getByRole('button', { name: 'Opslaan' }).click();
	await expect(page.getByText('Album opgeslagen.')).toBeVisible();

	// The edit form keeps showing the linked item after a reload.
	await page.reload();
	await page.waitForLoadState('networkidle');
	await expect(page.getByText(agendaTitle)).toBeVisible();

	await page.goto(agendaUrl);
	await page.waitForLoadState('networkidle');
	const photos = page.getByRole('region', { name: "Foto's" });
	await expect(photos.getByRole('link', { name: albumTitle })).toBeVisible();

	await photos.getByRole('link', { name: albumTitle }).click();
	await expect(page).toHaveURL(new RegExp(`/gallery/${albumId}$`));
	await expect(page.getByText('Bij agenda-item:')).toBeVisible();
	await page.getByRole('link', { name: agendaTitle }).click();
	await expect(page).toHaveURL(new RegExp(`${agendaUrl}$`));
});
