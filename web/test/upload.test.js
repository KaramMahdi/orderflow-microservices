import { readFile } from 'node:fs/promises'
import { expect, it } from 'vitest'
import { config } from '@/shared/config'

const API_SETTINGS = '../src/OrderFlow.HttpApi.Host/appsettings.json'

it('has the limits of an upload that the API enforces', async () => {
  const settings = await readFile(API_SETTINGS, 'utf8')
  const allowed = JSON.parse(settings.match(/"AllowedContentTypes": (\[[^\]]*\])/)?.[1] ?? '[]')

  expect(config.upload.maxBytes).toBe(Number(settings.match(/"MaxUploadBytes": (\d+)/)?.[1]))
  expect(config.upload.imageTypes).toEqual(allowed.filter((type) => type.startsWith('image/')))
})
