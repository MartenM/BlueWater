import { expect, test, type Browser, type Page } from '@playwright/test';

// CMS page tree: the scenarios build on one page created through /tools/pages, so they run in
// order. The page is archived again at the end so repeated runs don't pile up menu items.
test.describe.configure({ mode: 'serial' });

const stamp = Date.now();
const label = `E2E pagina ${stamp}`;
const slug = `e2e-${stamp}`;
const path = `/page/over/${slug}`;

async function anonymousPage(browser: Browser): Promise<Page> {
	const context = await browser.newContext({
		baseURL: 'http://localhost:5174',
		storageState: { cookies: [], origins: [] }
	});
	return context.newPage();
}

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

async function openOverMenu(page: Page) {
	// Wait for hydration: a click on the server-rendered button before then is a no-op.
	await page.waitForLoadState('networkidle');
	const button = page.getByRole('navigation').getByRole('button', { name: 'Over' });
	await button.click();
	await expect(button).toHaveAttribute('aria-expanded', 'true');
}

test('anonymous visitor sees the public menu without tools and can read a seeded page', async ({
	browser
}) => {
	const page = await anonymousPage(browser);
	await page.goto('/');
	const nav = page.getByRole('navigation');
	await expect(nav.getByRole('button', { name: 'Over' })).toBeVisible();
	await expect(nav.getByRole('button', { name: 'Tools' })).toHaveCount(0);

	await page.goto('/page/over/de-club');
	await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
	await expect(page.getByRole('link', { name: 'Bewerken' })).toHaveCount(0);
	await page.context().close();
});

test('manager creates, edits and publishes a page that then appears in the menu', async ({
	page
}) => {
	await openTree(page);
	await treeRow(page, 'Over').getByRole('button', { name: 'Toevoegen' }).click();

	const dialog = page.getByRole('dialog');
	await expect(dialog.getByText('Onder: Over')).toBeVisible();
	await dialog.getByRole('radio', { name: 'Pagina', exact: true }).check();
	await dialog.getByLabel('Label in menu').fill(label);
	await dialog.getByLabel('URL-deel (slug)').fill(slug);
	await dialog.getByRole('radio', { name: 'Openbaar' }).check();
	await dialog.getByRole('button', { name: 'Aanmaken' }).click();
	await expect(dialog).toBeHidden();

	const row = treeRow(page, label);
	await expect(row.getByText(path)).toBeVisible();
	await expect(row.getByText('Niet gepubliceerd')).toBeVisible();

	await page.goto(`${path}?edit=1`);
	await page.waitForLoadState('networkidle');
	const editor = page.locator('.ProseMirror');
	await expect(editor).toBeVisible();
	await editor.click();
	await page.getByRole('button', { name: 'Kop 2' }).click();
	await page.keyboard.type('Welkom op de testpagina');
	await page.keyboard.press('Enter');
	await page.keyboard.type('Deze pagina is aangemaakt door een end-to-end test.');
	await expect(page.getByText('Concept opgeslagen')).toBeVisible({ timeout: 10_000 });

	await page.getByRole('button', { name: 'Publiceren' }).click();
	await expect(page.locator('.ProseMirror')).toHaveCount(0);
	await expect(page.getByRole('heading', { name: 'Welkom op de testpagina' })).toBeVisible();
	await expect(page.getByText('Deze pagina is aangemaakt door een end-to-end test.')).toBeVisible();

	// The menu is server-rendered from the content tree: a fresh load includes the new page.
	await page.goto('/');
	await openOverMenu(page);
	await expect(page.getByRole('navigation').getByRole('link', { name: label })).toBeVisible();
});

test('a members-only page sends anonymous visitors to the login page', async ({
	page,
	browser
}) => {
	await openTree(page);
	await treeRow(page, label).getByRole('button', { name: 'Instellingen' }).click();
	const dialog = page.getByRole('dialog');
	await dialog.getByRole('radio', { name: 'Leden' }).check();
	await dialog.getByRole('button', { name: 'Opslaan' }).click();
	await expect(dialog).toBeHidden();
	await expect(treeRow(page, label).getByText('Leden', { exact: true })).toBeVisible();

	const anonymous = await anonymousPage(browser);
	await anonymous.goto(path);
	await expect(anonymous).toHaveURL(
		new RegExp(
			`/login\\?redirectTo=${encodeURIComponent(path).replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}`
		)
	);
	await anonymous.context().close();

	// Members still see it.
	await page.goto(path);
	await expect(page.getByRole('heading', { name: 'Welkom op de testpagina' })).toBeVisible();
});

test('archiving hides the page and restoring brings it back', async ({ page, browser }) => {
	await openTree(page);
	await treeRow(page, label).getByRole('button', { name: 'Archiveren' }).click();
	await page.getByRole('dialog').getByRole('button', { name: 'Archiveren' }).click();
	await expect(page.getByText(label, { exact: true })).toHaveCount(0);

	const anonymous = await anonymousPage(browser);
	const response = await anonymous.goto(path);
	expect(response?.status()).toBe(404);
	await anonymous.context().close();

	await page.goto('/');
	await openOverMenu(page);
	await expect(page.getByRole('navigation').getByRole('link', { name: label })).toHaveCount(0);

	await page.goto('/tools/pages/archive');
	await page.waitForLoadState('networkidle');
	await page
		.getByRole('row')
		.filter({ hasText: label })
		.getByRole('button', { name: 'Herstellen' })
		.click();
	const dialog = page.getByRole('dialog');
	await expect(dialog.getByRole('radio', { name: /oorspronkelijke plek/ })).toBeChecked();
	await dialog.getByRole('button', { name: 'Herstellen' }).click();
	await expect(dialog).toBeHidden();
	await expect(page.getByRole('row').filter({ hasText: label })).toHaveCount(0);

	await page.goto(path);
	await expect(page.getByRole('heading', { name: 'Welkom op de testpagina' })).toBeVisible();
	await page.goto('/');
	await openOverMenu(page);
	await expect(page.getByRole('navigation').getByRole('link', { name: label })).toBeVisible();
});

test.afterAll(async ({ browser }) => {
	// Clean up: archive the test page if it is still live (no-op if an earlier step failed first).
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
