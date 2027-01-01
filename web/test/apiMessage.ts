import catalogAr from '../../src/OrderFlow.DbMigrator/Translations/Catalog.ar.json'
import catalogEn from '../../src/OrderFlow.DbMigrator/Translations/Catalog.en.json'
import commonAr from '../../src/OrderFlow.DbMigrator/Translations/Common.ar.json'
import commonEn from '../../src/OrderFlow.DbMigrator/Translations/Common.en.json'
import ordersAr from '../../src/OrderFlow.DbMigrator/Translations/Orders.ar.json'
import ordersEn from '../../src/OrderFlow.DbMigrator/Translations/Orders.en.json'

const TEXTS = {
  en: { Catalog: catalogEn, Common: commonEn, Orders: ordersEn },
  ar: { Catalog: catalogAr, Common: commonAr, Orders: ordersAr },
}

type Texts = (typeof TEXTS)['en']
type Names<ModuleTexts> = {
  [Name in keyof ModuleTexts]: ModuleTexts[Name] extends string ? Name : never
}[keyof ModuleTexts] &
  string
export type MessageKey = {
  [Module in keyof Texts]: `${Module}.${Names<Texts[Module]>}`
}[keyof Texts]

/** The real name of a field in the messages of the API. */
export function apiField(language: 'en' | 'ar', field: keyof (typeof commonEn)['Fields']) {
  return TEXTS[language].Common.Fields[field]
}

/** The real message of the API, from the files that fill its table of translations, with its values put in. */
export function apiMessage(language: 'en' | 'ar', key: MessageKey, ...values: unknown[]) {
  const [module = '', name = ''] = key.split('.')
  const texts: Record<string, Record<string, unknown>> = TEXTS[language]
  const text = texts[module]?.[name]
  if (typeof text !== 'string') {
    throw new Error(`The API has no text ${key}.`)
  }
  return text.replace(/\{(\d+)\}/g, (_, index) => String(values[Number(index)]))
}
