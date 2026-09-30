import { expect, test, type Page } from '@playwright/test';

async function generateJpeg(page: Page, width: number, height: number): Promise<Buffer> {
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

test('manager creates an album, uploads a photo, publishes it and it shows in the gallery', async ({
	page
}) => {
	const title = `E2E Album ${Date.now()}`;

	await page.goto('/tools/gallery/new');
	await page.waitForLoadState('networkidle');
	await page.getByLabel('Titel').fill(title);

	// Making an album public asks for confirmation; cancelling keeps it members-only.
	const publicCheckbox = page.getByRole('checkbox', { name: 'Openbaar' });
	await publicCheckbox.check();
	await expect(
		page.getByText('Let op: je maakt dit album openbaar voor het hele internet!')
	).toBeVisible();
	await page.getByRole('button', { name: 'Annuleren' }).click();
	await expect(publicCheckbox).not.toBeChecked();

	await page.getByRole('button', { name: 'Aanmaken' }).click();
	await expect(page).toHaveURL(/\/tools\/gallery\/[0-9a-f-]{36}$/);
	await expect(page.getByRole('heading', { name: title })).toBeVisible();
	await expect(page.getByText('Concept')).toBeVisible();

	const photo = await generateJpeg(page, 800, 600);
	await page
		.getByLabel("Foto's uploaden")
		.setInputFiles({ name: 'e2e-photo.jpg', mimeType: 'image/jpeg', buffer: photo });
	await expect(page.getByText('Klaar')).toBeVisible();

	// The background job turns the processing placeholder into a real thumbnail.
	await expect(page.getByRole('img', { name: 'Foto', exact: true })).toBeVisible({
		timeout: 30_000
	});

	await page.getByRole('button', { name: 'Publiceren' }).click();
	await expect(page.getByRole('button', { name: 'Depubliceren' })).toBeVisible();

	await page.goto('/gallery');
	await page.waitForLoadState('networkidle');
	await page.getByRole('link', { name: title }).click();
	await expect(page.getByRole('heading', { name: title })).toBeVisible();

	await page
		.getByRole('link')
		.filter({ has: page.getByRole('img', { name: 'Foto' }) })
		.click();
	await expect(page.getByRole('img', { name: `Foto uit ${title}` })).toBeVisible();
});
