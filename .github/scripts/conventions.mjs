import { execFileSync } from 'node:child_process'

export function git(...args) {
  return execFileSync('git', args, { encoding: 'utf8', maxBuffer: 32 * 1024 * 1024 }).trimEnd()
}

export function parse(message) {
  const [header, blank, ...body] = message.replaceAll('\r\n', '\n').split('\n')
  const match = /^([a-z]+)(?:\(([^()\s]+)\))?(!)?: (\S.*)$/i.exec(header)
  if (!match || blank || body.some(line => /^breaking[ -]change:/i.test(line) &&
      !/^BREAKING[ -]CHANGE: \S/.test(line))) {
    throw new Error('Expected type(scope): description, a blank line before the body, and uppercase BREAKING CHANGE footers.')
  }
  const [, type, scope = '', bang, description] = match
  const breaking = !!bang || body.some(line => /^BREAKING[ -]CHANGE: \S/.test(line))
  return { type: type.toLowerCase(), scope: scope.toLowerCase(), description, breaking }
}

export function check(event) {
  const pr = event.pull_request
  if (pr) parse(pr.title)
  const head = pr?.head.sha ?? event.after ?? git('rev-parse', 'HEAD')
  const before = pr?.base.sha ?? event.before
  const base = before && !/^0+$/.test(before) ? before : 'origin/main'
  const range = head === git('rev-parse', '--verify', base) ? head + '^!' : base + '..' + head
  const commits = git('rev-list', '--no-merges', range).split('\n').filter(Boolean)
  for (const sha of commits) {
    try { parse(git('show', '-s', '--format=%B', sha)) }
    catch (error) { throw new Error(sha.slice(0, 8) + ' ' + error.message) }
  }
  console.log('Validated ' + commits.length + ' commit(s)' + (pr ? ' and the PR title.' : '.'))
}
