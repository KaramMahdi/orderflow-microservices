import { describe, expect, it } from 'vitest'
import { safeFileName } from './safeFileName'

describe('a safe file name', () => {
  it.each([
    'photo.png',
    'صورة القهوة (١).png',
    'قهوة Arabica 250g.png',
    'مُحَمَّد – نسخة ٢.gif',
    // The invisible sign between the two parts belongs to the writing of the word.
    'می\u200Cخواهم.png',
    'a & b, 100% #1.png',
  ])('is the name itself for "%s"', (name) => {
    expect(safeFileName(name, 'file')).toBe(name)
  })

  it.each([
    ['../../../../outside.png', 'outside.png'],
    ['..\\..\\outside.png', 'outside.png'],
    ['/etc/passwd', 'passwd'],
    ['C:\\Windows\\System32\\drivers\\etc\\hosts', 'hosts'],
    ['..\\../صورة.png', 'صورة.png'],
    ['C:photo.png', 'C_photo.png'],
    ['photo.png:stream', 'photo.png_stream'],
    ['.bashrc', 'bashrc'],
    ['photo.png. . ', 'photo.png'],
  ])('has no path and no hidden name: "%s"', (name, safe) => {
    expect(safeFileName(name, 'file')).toBe(safe)
  })

  it.each([
    ['<img src=x onerror=alert(1)>.png', '_img src=x onerror=alert(1)_.png'],
    ['"><script>alert(1)</script>.png', 'script_.png'],
    ['a\u0000b\r\nc\u007F.png', 'a_b__c_.png'],
  ])('has no sign that a file system or HTML reads: %j', (name, safe) => {
    expect(safeFileName(name, 'file')).toBe(safe)
  })

  it.each(['\u202E', '\u202D', '\u2066', '\u2069'])(
    'does not turn its letters around, so the end of the name is really its end',
    (sign) => {
      expect(safeFileName(`photo${sign}gnp.exe`, 'file')).toBe('photognp.exe')
    },
  )

  it.each(['', '..', '/', '../', ' . ', '\u202E'])('is never empty: %j', (name) => {
    expect(safeFileName(name, 'ملف')).toBe('ملف')
  })
})
