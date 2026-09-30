import { expect, type Page } from '@playwright/test';

export async function generateJpeg(page: Page, width: number, height: number): Promise<Buffer> {
	const dataUrl = await page.evaluate(
		({ width, height }) => {
			const canvas = document.createElement('canvas');
			canvas.width = width;
			canvas.height = height;
			const context = canvas.getContext('2d')!;
			context.fillStyle = '#1d4ed8';
			context.fillRect(0, 0, width, height);
			context.fillStyle = '#fbbf24';
			context.fillRect(width / 4, height / 4, width / 2, height / 2);
			return canvas.toDataURL('image/jpeg');
		},
		{ width, height }
	);
	return Buffer.from(dataUrl.split(',')[1], 'base64');
}

// Creates a published members-only album with one processed photo through the management UI and
// returns the album id.
export async function createPublishedAlbumWithPhoto(page: Page, title: string): Promise<string> {
	await page.goto('/tools/gallery/new');
	await page.waitForLoadState('networkidle');
	await page.getByLabel('Titel').fill(title);
	await page.getByRole('button', { name: 'Aanmaken' }).click();
	await expect(page).toHaveURL(/\/tools\/gallery\/[0-9a-f-]{36}$/);
	const albumId = page.url().split('/').pop()!;

	const photo = await generateJpeg(page, 800, 600);
	await page
		.getByLabel("Foto's uploaden")
		.setInputFiles({ name: 'e2e-photo.jpg', mimeType: 'image/jpeg', buffer: photo });
	await expect(page.getByRole('img', { name: 'Foto', exact: true })).toBeVisible({
		timeout: 30_000
	});

	await page.getByRole('button', { name: 'Publiceren' }).click();
	await expect(page.getByRole('button', { name: 'Depubliceren' })).toBeVisible();
	return albumId;
}
