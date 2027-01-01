import { expect, it } from 'vitest'
import { defineComponent, h, watch } from 'vue'
import { renderPage } from '../../../test/renderPage'
import { readText } from './pageAddress'
import { useAddressValue } from './useAddressValue'

it('follows the address of its own page, and keeps its value while the page is left', async () => {
  const values: string[] = []
  const page = defineComponent(() => {
    const product = useAddressValue((query) => readText(query, 'product'))
    watch(product, (value) => values.push(value), { immediate: true, flush: 'sync' })
    return () => h('p', product.value)
  })
  const { router } = await renderPage(page, '/?product=tea')

  await router.push('/?product=coffee')
  await router.push('/?product=')
  await router.push('/other?product=milk')

  expect(values).toEqual(['tea', 'coffee', ''])
})
