import { describe, expect, it } from 'vitest'
import { parcelLook } from './parcelLook'

// Enough of them that every shape and every colour must come.
const NAMES = Array.from({ length: 64 }, (_, index) => `قهوة Coffee ${index}`)

describe('the parcel of a product without a picture', () => {
  it('always looks the same for the same name', () => {
    expect(parcelLook('قهوة')).toEqual(parcelLook('قهوة'))
  })

  it('comes in four shapes and four colours', () => {
    const looks = NAMES.map(parcelLook)

    expect(new Set(looks.map(({ shape }) => shape)).size).toBe(4)
    expect(new Set(looks.map(({ tint }) => tint)).size).toBe(4)
  })

  it('has a look for a product without a name', () => {
    expect(parcelLook('').shape).toBe('box')
  })
})
