import { products } from './data'
import { expect, test } from './fixtures'

test('the language turns the page around, and the browser remembers it', async ({ page }) => {
  await page.goto('/')
  const html = page.locator('html')
  await expect(html).toHaveAttribute('lang', 'en')
  await expect(html).toHaveAttribute('dir', 'ltr')

  await page.getByRole('button', { name: 'العربية' }).click()
  await expect(html).toHaveAttribute('lang', 'ar')
  await expect(html).toHaveAttribute('dir', 'rtl')
  await expect(page.getByText('عدد المنتجات: 4')).toBeVisible()

  await page.reload()
  await expect(html).toHaveAttribute('dir', 'rtl')
  await page.getByLabel('ابحث عن منتج').fill('مصباح')
  await expect(page.getByText('عدد المنتجات: 1')).toBeVisible()
  await expect(page.getByRole('heading', { name: products.arabicLamp.name })).toBeVisible()

  await page.getByRole('button', { name: 'English' }).click()
  await expect(html).toHaveAttribute('dir', 'ltr')
  await expect(page.getByText('Number of products: 1')).toBeVisible()
})

test('signing in, every screen and the messages of the API are in Arabic', async ({
  page,
  passwords,
}) => {
  await page.goto('/')
  await page.getByRole('button', { name: 'العربية' }).click()
  await page.getByRole('banner').getByRole('link', { name: 'تسجيل الدخول' }).click()
  await page.getByRole('main').getByRole('button', { name: 'تسجيل الدخول' }).click()

  // The page of Keycloak.
  await expect(page.locator('html')).toHaveAttribute('dir', 'rtl')
  await page.getByLabel('اسم المستخدم أو البريد الإلكتروني').fill('test-admin')
  await page.getByLabel('كلمة المرور', { exact: true }).fill(passwords['test-admin'])
  await page.getByRole('button', { name: 'تسجيل دخول' }).click()
  await expect(page.getByRole('button', { name: 'تسجيل الخروج' })).toBeVisible()

  const menu = page.getByRole('navigation', { name: 'القائمة الرئيسية' })
  for (const name of ['طلباتي', 'بياناتي', 'صورة المنتج', 'طلب جديد']) {
    await menu.getByRole('link', { name }).click()
    await expect(page.getByRole('heading', { level: 1, name })).toBeVisible()
  }

  const { name, onHand } = products.arabicLamp
  await page.getByRole('combobox', { name: 'أضف منتجًا' }).fill('مصباح')
  await page.getByRole('option', { name }).click()
  await page.getByRole('textbox', { name: `الكمية ${name}` }).fill(String(onHand + 1))
  await page.getByRole('button', { name: 'إرسال الطلب' }).click()

  // The API keeps the name together with two invisible marks.
  await expect(page.getByText(`لا يوجد مخزون كافٍ من المنتج \u2068${name}\u2069.`)).toBeVisible()
})
