import test from 'node:test'
import assert from 'node:assert/strict'
import { checkBuild, discord } from './steam-watch.mjs'

function response(buildid) {
  return { data: { 305620: { depots: { branches: { public: { buildid }, beta: { buildid: '999' } } } } } }
}


test('baseline and beta changes are silent', async () => {
  assert.match(await checkBuild(response('27218006'), assert.fail, assert.fail), /Unchanged/)
})

test('invalid data fails before reporting', async () => {
  for (const data of [{}, response('0'), response('12x'), response(undefined)]) {
    await assert.rejects(checkBuild(data, assert.fail, assert.fail), /invalid public Steam build/)
  }
})

test('manual test never creates an issue', async () => {
  const messages = []
  await checkBuild(response('123'), assert.fail, m => messages.push(m), true)
  assert.match(messages[0], /TEST.*123/)
})

test('retry delivery using the existing issue, then stay silent', async () => {
  let issues = '', comments = '', created = 0
  function gh(...args) {
    if (args[0] === 'issue') {
      created++
      issues = '42\t' + args.at(-1).split('\n')[0]
      return 'https://github.com/Legion64/FrostBound/issues/42'
    }
    if (args.includes('-f')) comments = args[3]
    if (args[2]?.includes('state=all')) return issues
    return comments
  }
  const data = response('123')
  await assert.rejects(checkBuild(data, gh, async () => { throw Error('offline') }), /offline/)
  const delivered = []
  await checkBuild(data, gh, message => delivered.push(message))
  assert.equal(delivered.length, 1)
  assert.match(delivered[0], /issues\/42/)
  assert.match(await checkBuild(data, gh, assert.fail), /Already/)
  assert.equal(created, 1)
})

test('Discord errors do not disclose the webhook', async () => {
  const url = 'https://discord.com/api/webhooks/123/example'
  await assert.rejects(discord('test', url, async () => { throw Error(url) }), /^Error: Discord request failed$/)
  await assert.rejects(discord('test', url, async () => ({ ok: false, status: 429 })), /HTTP 429/)
})
