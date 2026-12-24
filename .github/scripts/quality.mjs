import { readFileSync, writeFileSync, mkdirSync } from 'node:fs'
import { check } from './conventions.mjs'
import { render } from './changelog.mjs'

const event = process.env.GITHUB_EVENT_PATH
  ? JSON.parse(readFileSync(process.env.GITHUB_EVENT_PATH, 'utf8')) : {}
if (process.argv[2] === 'check') {
  check(event)
} else if (process.argv[2] === 'changelog') {
  // Use the PR head, not GitHub's synthetic merge commit.
  const notes = render(event.pull_request?.head.sha ?? 'HEAD')
  mkdirSync('Output', { recursive: true })
  writeFileSync('Output/CHANGELOG.md', notes)
  if (process.env.GITHUB_STEP_SUMMARY) writeFileSync(process.env.GITHUB_STEP_SUMMARY, notes)
  console.log('Wrote Output/CHANGELOG.md')
} else {
  throw new Error('Expected check or changelog')
}
