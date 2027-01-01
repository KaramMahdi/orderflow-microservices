// Generates the client again and fails when Git shows a difference: somebody changed web/openapi.json and did not run
// `npm run generate`, or edited the generated code. A test of the host compares web/openapi.json with the API.
import { execFileSync, execSync } from 'node:child_process'

const CLIENT_FOLDER = 'src/shared/api/generated'

execSync('npm run generate', { stdio: 'inherit' })

const git = (...args) => execFileSync('git', args, { encoding: 'utf8' })

// Without a file in Git there is nothing to compare, and the check would pass although it checked nothing.
const knownFiles = git('ls-files', '--', CLIENT_FOLDER)
const newFiles = git('ls-files', '--others', '--exclude-standard', '--', CLIENT_FOLDER)
const difference = git('diff', '--', CLIENT_FOLDER)

if (!knownFiles || newFiles || difference) {
  console.error(difference + newFiles)
  console.error('The generated client is not up to date. Commit the result of `npm run generate`.')
  process.exitCode = 1
} else {
  console.log('The generated client is up to date.')
}
