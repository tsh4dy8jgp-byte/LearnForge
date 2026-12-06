import { expect, test } from '@playwright/test';

test('a learner browses the marketplace, filters listings and rates an installed pack', async ({
  page,
}) => {
  const errors: string[] = [];
  page.on('pageerror', (e) => errors.push(e.message));
  await page.goto('/sign-in');
  await page.getByRole('button', { name: 'Create an account', exact: true }).click();
  await page.getByLabel('Display name').fill('Robin');
  await page.getByLabel('Email', { exact: true }).fill(`market-${Date.now()}@example.test`);
  await page.getByLabel('Password', { exact: true }).fill('BrowserTesting123');
  await page.getByRole('button', { name: 'Create account', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Welcome back, Robin.' })).toBeVisible();

  await page.getByRole('link', { name: 'Marketplace' }).click();
  await expect(page.getByRole('heading', { name: 'Marketplace.' })).toBeVisible();
  const cards = page.locator('.listing-card');
  const card = (title: string) => cards.filter({ has: page.getByRole('heading', { name: title }) });
  await expect(cards).toHaveCount(3);
  await expect(card('Recall foundations')).toContainText('Installed');
  await expect(card('Study habits that last')).toContainText('Preview');
  await expect(card('Web foundations')).toContainText('$9');

  const price = (name: string) =>
    page
      .locator('.segmented label')
      .filter({ has: page.getByRole('radio', { name, exact: true }) })
      .click();
  await price('Free');
  await expect(cards).toHaveCount(2);
  await page.getByText('Include preview and beta').click();
  await expect(cards).toHaveCount(1);
  await price('Any price');
  await page.getByText('Include preview and beta').click();
  await page.getByLabel('Search the marketplace').fill('web');
  await expect(cards).toHaveCount(1);
  await page.getByRole('link', { name: 'Web foundations' }).click();
  await expect(page.getByText("Purchasing isn't available yet")).toBeVisible();
  await expect(page.getByRole('button', { name: /Install/ })).toHaveCount(0);

  await page.getByRole('link', { name: 'Marketplace', exact: true }).first().click();
  await page.getByRole('link', { name: 'Study habits that last' }).click();
  await expect(page.getByText('Preview release.')).toBeVisible();
  // Only publishers install; whether or not this pack is installed yet, a learner never sees the button.
  await expect(page.getByRole('heading', { name: 'Study habits that last' })).toBeVisible();
  await expect(page.getByRole('button', { name: /Install|Update/ })).toHaveCount(0);

  await page.goto('/marketplace/recall-foundations');
  const four = page.getByRole('radio', { name: '4 stars' });
  await page.locator('.star-rating label').filter({ has: four }).click();
  await expect(four).toBeChecked();
  await expect(
    page.getByRole('status').filter({ hasText: 'You rated this pack 4 out of 5.' }),
  ).toBeAttached();
  await page.reload();
  await expect(page.getByRole('radio', { name: '4 stars' })).toBeChecked();
  await page.getByRole('link', { name: 'Open in library' }).click();
  await expect(page).toHaveURL(/\/courses\/recall-foundations$/);

  await page.setViewportSize({ width: 320, height: 800 });
  for (const path of ['/marketplace', '/marketplace/study-habits']) {
    await page.goto(path);
    await expect(page.locator('.listing-card, .listing-title').first()).toBeVisible();
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(
      true,
    );
  }
  expect(errors).toEqual([]);
});
