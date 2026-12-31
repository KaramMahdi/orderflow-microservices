import { readFile } from 'node:fs/promises'
import { expect, it } from 'vitest'
import { config } from '@/shared/config'

const CUSTOMER = '../src/OrderFlow.Domain.Shared/Customers/CustomerConstants.cs'
const ADDRESS = '../src/Domain.Shared.Layer/ValueObjects/Address.cs'

it('has the lengths that the API enforces', async () => {
  const code = (await Promise.all([CUSTOMER, ADDRESS].map((file) => readFile(file, 'utf8')))).join()
  const readConstant = (name) => Number(code.match(new RegExp(`const int ${name} = (\\d+);`))?.[1])

  expect(config.limits).toEqual({
    customerName: readConstant('NameMaxLength'),
    email: readConstant('EmailMaxLength'),
    street: readConstant('StreetMaxLength'),
    city: readConstant('CityMaxLength'),
    postalCode: readConstant('PostalCodeMaxLength'),
    countryCode: readConstant('CountryCodeLength'),
  })
})
