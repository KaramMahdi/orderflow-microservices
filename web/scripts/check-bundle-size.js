// Reports the size of the build in dist/ after gzip, and fails when the first load is above the budget.
import { readdirSync, readFileSync } from 'node:fs'
import { gzipSync } from 'node:zlib'

// Approved by Karam on 2026-12-30. Only Karam raises it.
const FIRST_LOAD_BUDGET_KB = 250
const BYTES_PER_KB = 1000

const page = readFileSync('dist/index.html', 'utf8')
const files = readdirSync('dist/assets')
  .filter((name) => /\.(js|css)$/.test(name))
  .map((name) => ({
    name,
    // What index.html names is loaded at once. Everything else waits until a screen is opened.
    isFirstLoad: page.includes(`/assets/${name}`),
    size: gzipSync(readFileSync(`dist/assets/${name}`)).length / BYTES_PER_KB,
  }))

const firstLoad = files.filter((file) => file.isFirstLoad).reduce((sum, file) => sum + file.size, 0)

for (const { name, isFirstLoad, size } of files) {
  console.log(
    `${size.toFixed(1).padStart(8)} kB  ${isFirstLoad ? 'first load' : 'later     '}  ${name}`,
  )
}
console.log(`First load: ${firstLoad.toFixed(1)} kB of ${FIRST_LOAD_BUDGET_KB} kB (gzip)`)

// Without a file, the check would pass although it measured nothing.
if (firstLoad === 0 || firstLoad > FIRST_LOAD_BUDGET_KB) {
  console.error('The first load is above the budget, or no file was found.')
  process.exitCode = 1
}
