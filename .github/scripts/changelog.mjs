import { git, parse } from './conventions.mjs'

const categories = new Map([
  ['feat', 'Features'], ['fix', 'Fixes'], ['perf', 'Performance'],
  ['refactor', 'Improvements'], ['security', 'Security'], ['remove', 'Removed'],
  ['docs', 'Documentation'], ['revert', 'Reverts']
])

export function classify(change) {
  if (change.breaking) return 'Breaking Changes'
  return categories.get(change.type) ?? 'Maintenance'
}

export function products(scope, files) {
  if (scope === 'launcher') return ['Launcher']
  if (scope === 'mod') return ['Mod']
  if (scope === 'shared') return ['Mod', 'Launcher']
  const selected = new Set()
  for (const file of files) {
    if (/^Packaging\/(.*Launcher|Scene|SnowSign|ModRemoval|RelayCheck|TestModRemoval|TestRelayCheck|FrostboundLogo|Aurora|Icicles)/i.test(file))
      selected.add('Launcher')
    else if (/^(FrostBound(Client|Server)|ModAssets|SkyCoopBundles|Checks|RelayProbe|Packaging)\/|^BUILD\.txt$/.test(file))
      selected.add('Mod')
  }
  return selected.size ? [...selected] : ['Mod', 'Launcher']
}

function escape(text) {
  return text.replace(/[\\\x60*_<>[\]#|!&]/g, '\\$&')
}

export function render(head = 'HEAD') {
  const root = git('rev-list', '--first-parent', '--max-parents=0', head)
  const tags = new Map()
  for (const tag of git('tag', '--merged', head, '--sort=version:refname').split('\n')) {
    if (!/^(setup-|frostbound-)?v\d+\.\d+\.\d+(?:-[a-zA-Z0-9.-]+)?$/.test(tag)) continue
    const id = git('rev-list', '-1', tag)
    const existing = tags.get(id) ?? {}
    if (tag.startsWith('frostbound-')) existing.Launcher = existing.Mod = tag
    else existing[tag.startsWith('setup-') ? 'Launcher' : 'Mod'] = tag
    tags.set(id, existing)
  }
  const history = git('rev-list', '--first-parent', head).split('\n')
  const notes = git('show', head + ':CHANGELOG.md').replaceAll('\r\n', '\n')
  const output = ['# FrostBound changelog', '']
  const changes = new Map()
  for (const product of ['Mod', 'Launcher']) {
    const previous = history.find(id => tags.get(id)?.[product])
    output.push('## ' + product + ' — Unreleased', '',
      previous ? 'Since ' + tags.get(previous)[product] : 'First release in preparation', '')
    const groups = new Map()
    function add(category, text, suffix = '') {
      if (!groups.has(category)) groups.set(category, new Map())
      const entries = groups.get(category)
      const key = text.toLowerCase().replace(/\.$/, '')
      if (!entries.has(key)) entries.set(key, text + suffix)
    }
    // Keep hand-written release context, including the initial import, out of Git plumbing.
    const section = notes.split(/^## /m).find(s => s.split('\n', 1)[0] === product + ' — Unreleased')
    if (!section) throw new Error('Missing Unreleased section for ' + product)
    let category
    for (const line of section.split('\n')) {
      if (line.startsWith('### ')) category = line.slice(4)
      if (category && line.startsWith('- ')) add(category, line.slice(2))
    }
    const range = history.slice(0, history.indexOf(previous ?? root)).reverse()
    for (const sha of range) {
      if (!changes.has(sha)) {
        const change = parse(git('show', '-s', '--format=%B', sha))
        const files = git('diff', '--name-only', sha + '^', sha).split('\n')
        changes.set(sha, { ...change, targets: products(change.scope, files) })
      }
      const change = changes.get(sha)
      if (!change.targets.includes(product)) continue
      add(classify(change), escape(change.description), ' (' + sha.slice(0, 8) + ')')
    }
    for (const [name, bullets] of groups) {
      output.push('### ' + name, '', ...Array.from(bullets.values(), t => '- ' + t), '')
    }
    if (!groups.size) output.push('No pending changes.', '')
  }
  return output.join('\n')
}
