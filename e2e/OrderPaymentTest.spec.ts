import { test, expect } from '@playwright/test';
import { addProductToCart, emptyCart } from './cart-helpers';

// The AppHost of the tests pays the orders at once: after the checkout the order is paid, not left submitted
test('an order placed through checkout is paid', async ({ page }) => {
  await emptyCart(page);
  await addProductToCart(page, 'Adventurer GPS Watch');
  await page.goto('/cart');
  await page.getByRole('link', { name: 'Check out' }).click();
  await expect(page.getByRole('heading', { name: 'Checkout' })).toBeVisible();
  await page.getByRole('button', { name: 'Place order' }).click();
  await expect(page).toHaveURL(/\/user\/orders$/);

  // Every order of the user is paid in the end, this one among them
  await expect(async () => {
    await page.reload();
    await expect(page.locator('.order-number').first()).toBeVisible();
    await expect(page.locator('.order-status .status:not(.paid)')).toHaveCount(0);
  }).toPass({ timeout: 30_000 });
});
