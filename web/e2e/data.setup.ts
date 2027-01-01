import openApi from '../openapi.json' with { type: 'json' }
import { address, CATEGORY, products } from './data'
import { expect, test } from './fixtures'

/** The path of an operation, from the same document as the client of the website: nobody writes it a second time. */
function pathOf(operationId: string) {
  const path = Object.entries(openApi.paths).find(([, operations]) =>
    Object.values(operations).some((operation) => operation.operationId === operationId),
  )
  if (!path) {
    throw new Error(`openapi.json has no operation ${operationId}.`)
  }
  return path[0]
}

// The API creates the data, as it does for everybody: nothing is written into the database behind its back.
for (const user of ['test-admin', 'test-manager'] as const) {
  test(`the data of ${user}`, async ({ page, signIn, apiOrigin }) => {
    // The website keeps its token to itself, so it is read from a request that the website sends.
    const signedRequest = page.waitForRequest((request) => 'authorization' in request.headers())
    await signIn(user, '/my-details')
    const { authorization = '' } = (await signedRequest).headers()

    async function send(operationId: string, data: object): Promise<{ id: string }> {
      const response = await page.request.post(apiOrigin + pathOf(operationId), {
        headers: { authorization },
        data,
      })
      expect(response.ok(), `${operationId}: ${await response.text()}`).toBe(true)
      return response.json()
    }

    // These two can order at once. The customer registers in a test.
    await send('registerCustomer', { name: user, email: `${user}@example.com`, address })

    if (user === 'test-admin') {
      const { id: categoryId } = await send('createCategory', { name: CATEGORY })
      for (const { sku, name, price, onHand } of Object.values(products)) {
        const prices = [{ amount: price, currency: 'USD' }]
        const { id: productId } = await send('createProduct', { sku, name, categoryId, prices })
        await send('createStock', { productId, onHand })
      }
    }
  })
}
