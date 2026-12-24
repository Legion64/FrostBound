import { execFileSync } from 'node:child_process'
import { readFileSync } from 'node:fs'
import { pathToFileURL } from 'node:url'

const baseline = '27218006'
const repo = 'repos/{owner}/{repo}'

export async function discord(content, hook = process.env.STEAM_DISCORD_WEBHOOK, send = fetch) {
  hook = hook?.trim()
  if (!/^https:\/\/discord\.com\/api\/webhooks\/\d+\/[\w-]+$/.test(hook || '')) {
    throw new Error('Configure STEAM_DISCORD_WEBHOOK')
  }
  const result = await send(hook + '?wait=true', {
    method: 'POST', redirect: 'error', signal: AbortSignal.timeout(15000),
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ username: 'FrostBound Steam Watch', content, allowed_mentions: { parse: [] } })
  }).catch(() => { throw new Error('Discord request failed') })
  if (!result.ok) throw new Error('Discord HTTP ' + result.status)
  const message = await result.json()
  if (!message.id) throw new Error('Discord did not confirm delivery')
  console.log('Discord confirmed message ' + message.id)
}

export async function checkBuild(response, gh, notify = discord, test = false) {
  const id = response?.data?.['305620']?.depots?.branches?.public?.buildid
  if (typeof id !== 'string' || !/^[1-9]\d{0,9}$/.test(id)) {
    throw new Error('Missing or invalid public Steam build for The Long Dark')
  }
  if (test) {
    await notify('**TEST • The Long Dark** — Steam public build ' + id + '. Notification check only. No update implied.')
    return 'Test sent without creating an issue'
  }
  if (id === baseline) return 'Unchanged Steam build ' + id

  const marker = '<!-- frostbound-steam:' + id + ' -->'
  const issues = gh('api', '--paginate',
    repo + '/issues?state=all&creator=github-actions%5Bbot%5D&per_page=100',
    '--jq', '.[] | select(.pull_request == null) | [.number, ((.body // "") | split("\\n")[0])] | @tsv')
  const previous = issues.split(/\r?\n/).find(line => line.split('\t')[1] === marker)
  let number = previous?.split('\t')[0]
  if (!number) {
    const url = gh('issue', 'create', '--title', 'Review The Long Dark Steam build ' + id,
      '--body', [
        marker,
        'Steam public build **' + id + '** differs from the initial baseline **' + baseline + '**.',
        'Compatibility is unverified. Players can continue launching and joining games.',
        '',
        '- [ ] Check [release notes](https://store.steampowered.com/news/app/305620) and Windows game files.',
        '- [ ] Verify IL2CPP references and Harmony patches if binaries changed.',
        '- [ ] Test hosting, joining and save/load with a backup. Record findings before closing.'
      ].join('\n'))
    number = url.trim().match(/\/issues\/(\d+)$/)?.[1]
  }
  if (!number || !/^\d+$/.test(number)) throw new Error('Missing issue number')
  const comments = repo + '/issues/' + number + '/comments'
  const receipt = '<!-- discord-sent:' + id + ' -->'
  if (previous) {
    const sent = gh('api', '--paginate', comments, '--jq',
      '.[] | select(.user.login == "github-actions[bot]") | .body')
    if (sent.includes(receipt)) return 'Already reported Steam build ' + id
  }
  const url = 'https://github.com/Legion64/FrostBound/issues/' + number
  await notify('**The Long Dark • Steam update detected**\nPublic build **' + id +
    '** • Compatibility pending review. Play remains enabled.\n<' + url + '>')
  gh('api', comments, '-f', 'body=' + receipt + '\nDiscord notification delivered.', '--silent')
  return url
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  const data = JSON.parse(readFileSync(process.argv[2], 'utf8'))
  console.log(await checkBuild(data, (...args) => execFileSync('gh', args, { encoding: 'utf8' }),
    discord, process.env.TEST_DISCORD === 'true'))
}
