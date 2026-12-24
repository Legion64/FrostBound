import { test } from 'node:test'
import assert from 'node:assert/strict'
import { mkdtempSync, rmSync, writeFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join } from 'node:path'
import { parse, check, git } from './conventions.mjs'
import { classify, products, render } from './changelog.mjs'

test('Conventional Commits with optional scope, body and breaking changes', () => {
  for (const [message, category] of [
    ['feat(network): support reconnect', 'Features'],
    ['FIX: recover from disconnects', 'Fixes'],
    ['perf: reduce allocations', 'Performance'],
    ['fix!: remove legacy wire format', 'Breaking Changes'],
    ['feat(api): simplify API\n\nBREAKING CHANGE: use the new entry point', 'Breaking Changes'],
    ['chore(deps): bump LiteNetLib', 'Maintenance'],
    ['ci(deps): update checkout', 'Maintenance'],
    ['security: restrict access', 'Security']
  ]) assert.equal(classify(parse(message)), category)
})

test('malformed messages fail', () => {
  for (const message of ['WIP', 'fix:', 'feat(): new world', 'feat:add', 'fix:  ',
    'fix: repair\nno gap', 'feat: change\n\nbreaking change: x']) {
    assert.throws(() => parse(message))
  }
})

test('shared, scoped and file-based routing', () => {
  assert.deepEqual(products('launcher', []), ['Launcher'])
  assert.deepEqual(products('shared', []), ['Mod', 'Launcher'])
  assert.deepEqual(products('', ['Packaging/Scene.cs']), ['Launcher'])
  assert.deepEqual(products('voice', ['FrostBoundServer/ServerVoice.cs']), ['Mod'])
  assert.deepEqual(products('', ['Checks/Program.cs', 'Packaging/Launcher.cs']), ['Mod', 'Launcher'])
})

test('independent release boundaries, deduplication and PR checks in a disposable repository', () => {
  const cwd = process.cwd()
  const dir = mkdtempSync(join(tmpdir(), 'frostbound-check-'))
  try {
    process.chdir(dir)
    git('init', '-q', '-b', 'main')
    git('config', 'user.email', 'test@example.invalid')
    git('config', 'user.name', 'Test')
    const commit = message => git('commit', '-q', '--allow-empty', '-m', message)
    writeFileSync('CHANGELOG.md', '# Example\n\n## Mod — Unreleased\n\n### Fixes\n\n- Keep existing notes.\n\n## Launcher — Unreleased\n\n')
    git('add', 'CHANGELOG.md')
    commit('feat: initial import')
    git('tag', 'setup-v0.1.0-alpha.1')
    commit('feat(shared): shared feature')
    git('tag', 'v0.2.0')
    commit('fix(mod): keep existing notes')
    commit('perf(launcher): speed up repair')
    const [mod, launcher] = render().split('## Launcher — Unreleased')
    assert.match(mod, /Since v0\.2\.0/)
    assert.doesNotMatch(mod, /shared feature|speed up repair/)
    assert.equal(mod.match(/keep existing notes/gi).length, 1)
    assert.match(launcher, /Since setup-v0\.1\.0-alpha\.1/)
    assert.match(launcher, /shared feature/)
    assert.match(launcher, /### Performance\n\n- speed up repair/)
    const base = git('rev-parse', 'HEAD')
    const verify = title => check({pull_request: {title, base: {sha: base}, head: {sha: git('rev-parse', 'HEAD')}}})
    commit('fix(mod): correct lobby state')
    verify('fix: correct lobby state')
    assert.throws(() => verify('invalid title'))
    commit('unformatted commit')
    commit('test: cover earlier failures')
    assert.throws(() => verify('test: include all commits'))
  } finally {
    process.chdir(cwd)
    rmSync(dir, {recursive: true, force: true})
  }
})
