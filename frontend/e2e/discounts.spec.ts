import { expect, test, type Page } from '@playwright/test';
import { generateJpeg } from './gallery-helpers';

const stamp = Date.now();
const label = `E2E kortingen ${stamp}`;
const path = `/page/over/e2e-kortingen-${stamp}`;

async function openTree(page: Page) {
	await page.goto('/tools/pages');
	await page.waitForLoadState('networkidle');
	await expect(page.getByRole('heading', { name: "Pagina's & menu" })).toBeVisible();
}

function treeRow(page: Page, rowLabel: string) {
	return page
		.locator('li > div')
		.filter({ has: page.getByText(rowLabel, { exact: true }) })
		.first();
}

async function publish(page: Page) {
	await page.getByRole('button', { name: 'Publiceren' }).click();
	await expect(page.locator('.ProseMirror')).toHaveCount(0);
}

test('manager adds a discount to a page and removes it again', async ({ page }) => {
	await openTree(page);
	await treeRow(page, 'Over').getByRole('button', { name: 'Toevoegen' }).click();
	const create = page.getByRole('dialog');
	await create.getByRole('radio', { name: 'Pagina', exact: true }).check();
	await create.getByLabel('Label in menu').fill(label);
	await create.getByLabel('URL-deel (slug)').fill(`e2e-kortingen-${stamp}`);
	await create.getByRole('radio', { name: 'Leden' }).check();
	await create.getByRole('button', { name: 'Aanmaken' }).click();
	await expect(create).toBeHidden();

	await page.goto(`${path}?edit=1`);
	await page.waitForLoadState('networkidle');
	const editor = page.locator('.ProseMirror');
	await editor.click();
	await page
		.getByRole('toolbar', { name: 'Opmaak' })
		.getByRole('button', { name: 'Kortingen' })
		.click();

	const modal = page.getByRole('dialog').filter({ hasText: 'Korting toevoegen' });
	await modal.getByRole('button', { name: 'Toepassen' }).click();
	await expect(modal.getByText('Vul een titel in.')).toBeVisible();
	await expect(modal.getByText('Kies een banner.')).toBeVisible();

	await modal.getByLabel('Titel').fill('10% bij de bootwinkel');
	await modal.getByLabel('Beschrijving').fill('Laat je ledenpas zien.');
	await modal.getByRole('button', { name: 'Banner kiezen' }).click();
	const picker = page.getByRole('dialog').filter({ hasText: 'Afbeelding invoegen' });
	await picker.locator('input[type="file"]').setInputFiles({
		name: 'banner.jpg',
		mimeType: 'image/jpeg',
		buffer: await generateJpeg(page, 1200, 400)
	});
	// Wait for background processing, so the published page can show the resized banner.
	await expect(picker.getByRole('img', { name: 'banner.jpg' })).toBeVisible({ timeout: 30_000 });
	await picker.getByRole('button', { name: 'banner.jpg' }).click();
	await expect(picker).toBeHidden();
	await modal.getByRole('button', { name: 'Toepassen' }).click();
	await expect(modal).toBeHidden();
	await expect(editor.getByText('10% bij de bootwinkel')).toBeVisible();
	await publish(page);

	const card = page.getByRole('listitem').filter({ hasText: '10% bij de bootwinkel' });
	await expect(card.getByText('Laat je ledenpas zien.')).toBeVisible();
	await expect
		.poll(() => card.locator('img').evaluate((img: HTMLImageElement) => img.naturalWidth))
		.toBeGreaterThan(0);

	await page.goto(`${path}?edit=1`);
	await page.waitForLoadState('networkidle');
	await editor.getByRole('button', { name: 'Bewerken' }).click();
	await expect(modal.getByLabel('Titel')).toHaveValue('10% bij de bootwinkel');
	await modal.getByRole('button', { name: 'Korting verwijderen' }).click();
	await modal.getByRole('button', { name: 'Toepassen' }).click();
	await publish(page);

	await expect(page.getByText('Er zijn momenteel geen kortingen.')).toBeVisible();
	await expect(page.getByText('10% bij de bootwinkel')).toHaveCount(0);
});

test.afterAll(async ({ browser }) => {
	// Archive the test page if it was created, so repeated runs don't pile up menu items.
	const context = await browser.newContext({
		baseURL: 'http://localhost:5174',
		storageState: 'e2e/.auth/user.json'
	});
	const page = await context.newPage();
	await openTree(page);
	const row = treeRow(page, label);
	if ((await row.count()) > 0) {
		await row.getByRole('button', { name: 'Archiveren' }).click();
		await page.getByRole('dialog').getByRole('button', { name: 'Archiveren' }).click();
		await expect(page.getByText(label, { exact: true })).toHaveCount(0);
	}
	await context.close();
});
