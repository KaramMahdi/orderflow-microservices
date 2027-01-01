/** What the tests find in the shop. Everything is invented. `data.setup.ts` puts it there. */
export const CATEGORY = 'Lamps'

export const products = {
  blueLamp: { sku: 'LAMP-BLUE', name: 'Blue lamp', price: 25.5, onHand: 50 },
  blueLantern: { sku: 'LANTERN-BLUE', name: 'Blue lantern', price: 40, onHand: 50 },
  redLamp: { sku: 'LAMP-RED', name: 'Red lamp', price: 30, onHand: 50 },
  /** An Arabic name with a Latin word in it, and only a few pieces. */
  arabicLamp: { sku: 'LAMP-ARABIC', name: 'مصباح Aladdin', price: 99, onHand: 2 },
}

export const address = {
  street: '1 Example Street',
  city: 'Amman',
  postalCode: '11118',
  countryCode: 'JO',
}

// The types of Node are not a package of this project. This is the one part of them that the tests use.
declare const Buffer: { from(text: string, encoding: 'base64'): Uint8Array }

/** A real picture of one pixel. Its name has two languages and a space. */
export const picture = {
  name: 'صورة lamp 1.png',
  mimeType: 'image/png',
  buffer: Buffer.from(
    'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==',
    'base64',
  ),
}
