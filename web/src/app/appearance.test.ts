import { fireEvent, screen, within } from '@testing-library/vue'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { config } from '@/shared/config'
import { createOrderFlowApp } from './createOrderFlowApp'

let current: ReturnType<typeof createOrderFlowApp> | undefined

/** Loads the page from nothing, as after a refresh. */
async function openWebsite() {
  closeWebsite()
  history.replaceState(null, '', '/')
  current = createOrderFlowApp()
  current.app.mount(document.body.appendChild(document.createElement('div')))
  await current.router.isReady()
}

function closeWebsite() {
  current?.app.unmount()
  current = undefined
  document.body.replaceChildren()
}

async function openMenu(name = 'Colours') {
  await fireEvent.click(await screen.findByRole('button', { name }))
  return screen.findByRole('radiogroup')
}

/** The main colour that the whole page has, as the kit writes it for the chosen theme. */
function readColour() {
  const styles = document.getElementById('vuetify-theme-stylesheet')?.textContent ?? ''
  return /:root \{[^}]*--v-theme-primary: ([\d,]+)/.exec(styles)?.[1]
}

const BLUE_DAY = '27,84,180'
const BLUE_NIGHT = '141,180,247'
const GREEN_DAY = '31,107,74'
const GREEN_NIGHT = '124,203,162'

const green = () => screen.getByRole('radio', { name: 'Green' })
const night = () => screen.getByRole('button', { name: 'Night' })

afterEach(() => {
  vi.restoreAllMocks()
  closeWebsite()
  document.head.innerHTML = ''
})

describe('the look of the website', () => {
  it('is blue and light on a first visit', async () => {
    await openWebsite()

    expect(readColour()).toBe(BLUE_DAY)
  })

  it('has the colours that the user chooses, by day and by night', async () => {
    await openWebsite()
    await openMenu()

    await fireEvent.click(green())
    expect(readColour()).toBe(GREEN_DAY)

    await fireEvent.click(night())
    expect(readColour()).toBe(GREEN_NIGHT)
  })

  it('opens a small dialog, and its parts have names', async () => {
    await openWebsite()
    expect(screen.getByRole('button', { name: 'Colours' }).getAttribute('aria-haspopup')).toBe(
      'dialog',
    )
    await openMenu()

    const dialog = within(screen.getByRole('dialog', { name: 'Colours' }))
    const modes = within(dialog.getByRole('group', { name: 'Night or day' }))
    expect(modes.getAllByRole('button')).toHaveLength(2)
  })

  it('is remembered after a reload, and the menu shows it', async () => {
    await openWebsite()
    await openMenu()
    await fireEvent.click(green())
    await fireEvent.click(night())

    await openWebsite()

    expect(readColour()).toBe(GREEN_NIGHT)
    await openMenu()
    expect((green() as HTMLInputElement).checked).toBe(true)
    expect(night().getAttribute('aria-pressed')).toBe('true')
  })

  it.each(['pink-night', 'light', ''])('ignores the unknown look "%s"', async (stored) => {
    localStorage.setItem(config.themeStorageKey, stored)

    await openWebsite()

    expect(readColour()).toBe(BLUE_DAY)
  })

  it('can be chosen when the browser does not let the website remember it', async () => {
    vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => {
      throw new DOMException('blocked', 'SecurityError')
    })
    await openWebsite()
    await openMenu()

    await fireEvent.click(night())

    expect(readColour()).toBe(BLUE_NIGHT)
  })

  it('gives the browser around the page its colour', async () => {
    document.head.innerHTML = '<meta name="theme-color" content="#000000">'
    await openWebsite()
    await openMenu()

    await fireEvent.click(night())

    await vi.waitFor(() =>
      expect(document.querySelector('meta[name="theme-color"]')?.getAttribute('content')).toBe(
        '#121418',
      ),
    )
  })

  it('names every choice in Arabic', async () => {
    await openWebsite()
    await fireEvent.click(screen.getByRole('button', { name: 'العربية' }))

    const choices = within(await openMenu('الألوان')).getAllByRole('radio')

    const names = ['أزرق', 'أخضر', 'برقوقي', 'نحاسي', 'رمادي داكن']
    expect(choices).toHaveLength(names.length)
    for (const name of names) {
      expect(screen.getByRole('radio', { name })).toBeTruthy()
    }
  })
})
