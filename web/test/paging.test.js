import { readFile } from 'node:fs/promises'
import { expect, it } from 'vitest'
import { config } from '@/shared/config'

const API_SETTINGS = '../src/OrderFlow.HttpApi.Host/appsettings.json'

it('has the page sizes that the API enforces', async () => {
  const settings = await readFile(API_SETTINGS, 'utf8')
  const readSetting = (name) => Number(settings.match(new RegExp(`"${name}": (\\d+)`))?.[1])

  expect(config.paging).toEqual({
    defaultPageSize: readSetting('DefaultPageSize'),
    maxPageSize: readSetting('MaxPageSize'),
  })
  expect(config.paging.defaultPageSize).toBeLessThanOrEqual(config.paging.maxPageSize)
})
