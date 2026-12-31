// Modules of the server: which files belong together, and how to carry one from one version of this project to another.
//   node tools/modules/modules.mjs list [REF]       everything there is, here or in REF, with a word on what it does
//   node tools/modules/modules.mjs compare REF      what only REF has, what only this folder has, what differs
//   node tools/modules/modules.mjs show NAME [REF]  files, what it needs, where other files call it, notes, commits
//   node tools/modules/modules.mjs take NAME REF    copies the files from REF and says what is left to do by hand
//   node tools/modules/modules.mjs pick COMMIT      brings a single commit of the other version, for repairs that are no module
// REF is whatever Git knows after a fetch, for example upstream/main. Nothing is committed and nothing of yours is overwritten.
import fs from 'node:fs'
import path from 'node:path'
import {execFileSync} from 'node:child_process'
import {fileURLToPath} from 'node:url'

process.chdir(fileURLToPath(new URL('../..', import.meta.url)))
const git = (args, input) => execFileSync('git', args, {input, maxBuffer: 1 << 30, stdio: ['pipe', 'pipe', 'pipe']})
const lines = text => text.replaceAll('\r', '').split('\n')
const stop = text => { console.error(text); process.exit(1) }

// Game.Shouts.cs, Fight.Shouts.cs, Content.Shouts.cs, SelfTest.Shouts.cs and Shouts.cs are the module Shouts
const parts = ['Game', 'Fight', 'Content', 'SelfTest']
const groups = JSON.parse(fs.readFileSync(new URL('groups.json', import.meta.url), 'utf8'))
const groupOf = new Map(Object.entries(groups).flatMap(([name, stems]) => stems.map(s => [s, name])))
const moduleOf = file => {
  const p = path.basename(file, '.cs').split('.')
  const stem = parts.includes(p[0]) ? p[1] ?? 'Core' : p[0]
  return groupOf.get(stem) ?? stem
}

/** All sources of a version, by path. Without a ref those of this folder. */
function read(ref) {
  if (!ref) return new Map(fs.readdirSync('server').filter(f => f.endsWith('.cs')).map(f => ['server/' + f, lines(fs.readFileSync('server/' + f, 'utf8'))]))
  let names
  try { names = git(['ls-tree', '--name-only', ref, 'server/']).toString().split('\n').filter(f => f.endsWith('.cs')) }
  catch { stop(`Git does not know ${ref}. Fetch it first: git fetch upstream`) }
  const all = git(['cat-file', '--batch'], names.map(f => `${ref}:${f}\n`).join('')), found = new Map()
  let at = 0
  for (const f of names) {
    const end = all.indexOf(10, at), size = Number(all.subarray(at, end).toString().split(' ')[2])
    found.set(f, lines(all.subarray(end + 1, end + 1 + size).toString()))
    at = end + 2 + size
  }
  return found
}

const group = version => {
  const all = new Map()
  for (const f of version.keys()) all.set(moduleOf(f), [...all.get(moduleOf(f)) ?? [], f])
  return new Map([...all].sort(([a], [b]) => a.localeCompare(b)))
}

/** What a file declares: its types, and the members of a class that is spread over many files (Game, Fight, Content). */
const type = /^\s*(?:\w+ )*(?:class|struct|interface|enum|record(?: struct| class)?) ([A-Z]\w*)/
const member = /^\s{4,}(?:(?:public|internal|private|protected|static|readonly|const|async|override|sealed|volatile|required) )*[\w<>[\],?.() ]+? ([A-Z_]\w*)(?: =>| =|;|\(| \{)/
const names = l => /^\s*(?:\/|using |return |if |await |throw |else |\[)/.test(l) ? [] : [l.match(member)?.[1], ...[...l.matchAll(/, ([A-Z]\w*) = /g)].map(x => x[1])].filter(n => n?.length > 3)
function declared(source) {
  const found = []
  let shared = false
  for (const l of source) {
    const t = /^\S/.test(l) && l.match(type)?.[1]
    if (t) { shared = / partial /.test(' ' + l) && parts.includes(t); if (!shared) found.push(t) }
    else if (shared && /^ {4}\S/.test(l)) found.push(...names(l))
  }
  return found
}

/** Who declares what in a version. A name two modules declare says nothing. */
function owners(version) {
  const all = new Map()
  for (const [f, source] of version) for (const n of declared(source)) all.set(n, all.has(n) && all.get(n) !== moduleOf(f) ? null : moduleOf(f))
  return all
}
/** The names a line uses. What stands behind a dot belongs to something else, unless it is Game, Fight or Content or one of them in a variable. */
const hubs = [...parts, '_fight', 'fight', '_game', 'game']
const words = l => [...l.replace(/\/\/.*$/, '').replace(/"(?:[^"\\]|\\.)*"/g, '""').matchAll(/(?:\b(\w+)\.)?\b([A-Z_]\w*)\b/g)].flatMap(m => m[1] ? hubs.includes(m[1]) ? [m[2]] : [m[1]] : [m[2]])
const used = (source, own) => {
  const inside = new Set([...source.flatMap(names), ...source.flatMap(l => [...l.matchAll(/[\w>\]?] ([A-Z]\w*)(?=[,)])/g)].map(m => m[1]))])
  return new Set(source.flatMap(words).filter(w => own.get(w) && !inside.has(w)))
}

const modules = version => group(version)
const about = (files, version) => {
  const checks = files.every(f => path.basename(f).startsWith('SelfTest')), said = f => version.get(f).findIndex(l => l.startsWith('/// '))
  const main = [...files].sort((a, b) => parts.includes(path.basename(a).split('.')[0]) - parts.includes(path.basename(b).split('.')[0])).find(f => said(f) >= 0)
  const text = main ? version.get(main).slice(said(main), said(main) + 6).filter(l => l.startsWith('/// ')).join(' ') : ''
  return (checks ? '(only checks) ' : '') + text.replaceAll('///', '').replace(/<see cref="([^"]*)"\/>/g, '$1').replace(/<[^>]*>/g, '').replace(/\s+/g, ' ').trim().split(/(?<=\.) /)[0].slice(0, 150)
}
const find = (version, name) => [...modules(version).keys()].find(m => m.toLowerCase() === name.toLowerCase())
const same = (a, b) => a.length === b.length && a.every((l, i) => l === b[i])

function show(name, ref) {
  const version = read(ref), key = find(version, name) ?? stop(`There is no module ${name}. See: list${ref ? ' ' + ref : ''}`)
  const files = modules(version).get(key), own = owners(version)
  console.log(`${key}: ${about(files, version)}\n\nFiles`)
  for (const f of files) console.log(`  ${f}  ${version.get(f).length} lines`)
  const needs = new Map()
  for (const f of files) for (const w of used(version.get(f), own)) if (own.get(w) !== key) needs.set(own.get(w), (needs.get(own.get(w)) ?? new Set()).add(w))
  console.log('\nNeeds')
  for (const [m, names] of [...needs].filter(([m]) => m !== 'Core').sort((a, b) => b[1].size - a[1].size)) console.log(`  ${m}: ${[...names].slice(0, 8).join(', ')}${names.size > 8 ? ' ...' : ''}`)
  console.log('\nCalled from')
  for (const h of calls(version, key, own)) console.log(`  ${h.file}:${h.line}  ${h.text.trim().slice(0, 150)}`)
  let notes = ''
  try { notes = git(['grep', '-l', '-F', ...files.flatMap(f => ['-e', f]), ...(ref ? [ref] : []), '--', 'docs/03-Systems']).toString().trim() } catch { /* no page names it */ }
  console.log(`\nNotes\n  ${notes ? notes.replaceAll('\n', '\n  ').replaceAll(ref + ':', '') : 'none'}`)
  console.log('\nCommits, newest first')
  console.log(git(['log', '--format=  %h %ad %s', '--date=short', '-12', ref ?? 'HEAD', '--', ...files]).toString().trimEnd())
}

/** Lines outside a module that use it. The self-test counts only for its own file. */
function calls(version, key, own) {
  const found = []
  for (const [file, source] of version) {
    if (moduleOf(file) === key || path.basename(file).startsWith('SelfTest.') && !file.endsWith('SelfTest.Peer.cs')) continue
    source.forEach((text, i) => { if (words(text).some(w => own.get(w) === key)) found.push({file, line: i + 1, text}) })
  }
  return found
}

/** What a module uses and another version does not have, by module. */
function lacks(key, files, version, own, mine) {
  const missing = new Map()
  for (const f of files) for (const w of used(version.get(f), own)) if (own.get(w) !== key && !mine.has(w)) missing.set(own.get(w), (missing.get(own.get(w)) ?? new Set()).add(w))
  return missing
}

function take(name, ref) {
  if (!ref) stop('From where? For example: take Shouts upstream/main')
  const there = read(ref), here = read(), key = find(there, name) ?? stop(`${ref} has no module ${name}`)
  const files = modules(there).get(key), own = owners(there), mine = owners(here)
  const changed = git(['status', '--porcelain', '--', ...files]).toString().trim()
  if (changed) stop(`Save or commit these first, they would be overwritten:\n${changed}`)
  for (const f of files) fs.writeFileSync(f, git(['show', `${ref}:${f}`]))
  console.log(`${key} from ${ref} (${git(['rev-parse', '--short', ref]).toString().trim()}):`)
  for (const f of files) console.log(`  ${here.has(f) ? same(here.get(f), there.get(f)) ? 'same    ' : 'replaced' : 'new     '} ${f}`)
  const missing = lacks(key, files, there, own, mine)
  if (missing.size) console.log('\nIt uses what is not here. Take these modules too, or write the few names yourself:')
  for (const [m, names] of missing) console.log(`  ${m}: ${[...names].join(', ')}`)
  console.log('\nWhat other files need for it, to be written here by hand:')
  const outside = [...there].filter(([f]) => !files.includes(f) && (!path.basename(f).startsWith('SelfTest.') || f.endsWith('SelfTest.Peer.cs')))
  const added = new Set(), said = new Set()
  const tell = (f, p) => { if (!said.has(f + p.line)) print(f, p); said.add(f + p.line) }
  for (const [f, source] of outside) for (const p of pieces(source, here.get(f), w => own.get(w) === key, added)) tell(f, p)
  for (const [f, source] of outside) for (const p of pieces(source, here.get(f), w => added.has(w), null)) if (!p.whole) tell(f, p)
  console.log('\nNeighbouring lines can belong to something else, leave those out.')
  console.log(`
Then: raise Content.Version if it reads new tables, append its table to the end of Database.Steps if it has one, call its checks from the
self-test, build, run the self-test, copy the page about it from docs/03-Systems. Name ${ref} and the commit above in the changelog.`)
}

/** What of a file has to come along with a module: members that are new, whole, and single lines of those both versions have. */
function pieces(source, target, wanted, added) {
  if (!target) return source.some(l => words(l).some(wanted)) ? [{text: ['this file is not here at all']}] : []
  const known = new Set(target.map(l => l.trim())), have = new Set(target.flatMap(names)), found = [], done = new Set()
  const start = i => { while (i >= 0 && !/^ {4}[^\s{}/[)]/.test(source[i])) i--; return i }
  source.forEach((l, i) => {
    if (done.has(i) || known.has(l.trim()) || !words(l).some(wanted)) return
    const first = start(i), own = first < 0 ? [] : names(source[first])
    let from = i, to = i
    const whole = own.length > 0 && !own.some(n => have.has(n))
    if (whole) {
      from = first
      while (/^ {4}(?:\/\/|\[)/.test(source[from - 1])) from--
      while (to + 1 < source.length && !/^ {4}[^\s{}]|^\}/.test(source[to + 1])) to++
      while (!source[to].trim()) to--
      own.forEach(n => added?.add(n))
    } else {
      const fresh = k => k >= 0 && k < source.length && source[k].trim() && !known.has(source[k].trim())
      while (i - from < 6 && fresh(from - 1)) from--
      while (to - i < 6 && fresh(to + 1)) to++
    }
    for (let k = from; k <= to; k++) done.add(k)
    let before = from - 1
    while (before >= 0 && (source[before].trim().length < 8 || !target.includes(source[before]))) before--
    found.push({whole, after: before < 0 ? 0 : target.indexOf(source[before]) + 1, line: from + 1, text: source.slice(from, to + 1)})
  })
  return found
}
function print(file, p) {
  console.log(`\n  ${file}${p.after ? `, after line ${p.after}` : ''}${p.line ? ` (there from line ${p.line})` : ''}`)
  for (const l of p.text.slice(0, 60)) console.log('  | ' + l.slice(0, 500))
  if (p.text.length > 60) console.log(`  | and ${p.text.length - 60} lines more`)
}

function compare(ref) {
  if (!ref) stop('With what? For example: compare upstream/main')
  const there = read(ref), here = read(), a = modules(there), b = modules(here), own = owners(there), mine = owners(here)
  const only = (one, other, version, names, known) => {
    for (const [m, files] of one) {
      if (other.has(m)) continue
      const needs = files.every(f => path.basename(f).startsWith('SelfTest')) ? [] : [...lacks(m, files.filter(f => !path.basename(f).startsWith('SelfTest')), version, names, known).keys()]
      console.log(`  ${m}: ${about(files, version)}${needs.length ? ` [needs ${needs.join(', ')}]` : ''}`)
    }
  }
  console.log(`Only in ${ref}`)
  only(a, b, there, own, mine)
  console.log('\nOnly here')
  only(b, a, here, mine, own)
  console.log('\nIn both, but different')
  console.log('  ' + [...a].filter(([m, files]) => b.has(m) && (files.length !== b.get(m).length || files.some(f => !here.has(f) || !same(here.get(f), there.get(f))))).map(([m]) => m).join(', '))
}

/** One commit of the other version, without what each version says about itself. Its entry goes on top of our changelog. */
function pick(commit) {
  if (git(['status', '--porcelain', '--untracked-files=no']).toString().trim()) stop('Commit your own changes first')
  let id
  try { id = git(['rev-parse', '--short', '--verify', commit + '^{commit}']).toString().trim() } catch { stop(`Git does not know ${commit}. Fetch the other version first`) }
  try { git(['cherry-pick', '-n', id]) } catch { /* conflicts, told below */ }
  const at = (ref, f) => { try { return git(['show', `${ref}:${f}`]).toString() } catch { return null } }
  const own = /^(?:AGENTS|CLAUDE|README(?:\.de)?)\.md$|^docs\/(?:STATUS(?:-LOG)?\.md|00-Home\/|01-Project\/|09-Handover\/|05-Development\/(?:Areas|Task-Board|Archive)\.md)/
  for (const f of git(['diff-tree', '--no-commit-id', '--name-only', '-r', id]).toString().trim().split('\n').filter(f => own.test(f)))
    if (at('HEAD', f) === null) git(['rm', '-q', '-f', '--ignore-unmatch', '--', f])
    else git(['checkout', 'HEAD', '--', f])
  const log = at('HEAD', 'CHANGELOG.md'), entry = lines(git(['show', '-U0', '--format=', id, '--', 'CHANGELOG.md']).toString()).filter(l => /^\+(?!\+\+ )/.test(l) && !/^\+## /.test(l)).map(l => l.slice(1)).join('\n').trim()
  if (log && entry) {
    const end = log.includes('\r\n') ? '\r\n' : '\n', text = lines(log).join('\n'), day = text.search(/^## .*$/m), first = text.indexOf('\n\n', day) + 2
    fs.writeFileSync('CHANGELOG.md', (text.slice(0, first) + `${entry}\n  - From the other version (${id}).\n` + text.slice(first)).replaceAll('\n', end))
    git(['add', 'CHANGELOG.md'])
  }
  const open = git(['diff', '--name-only', '--diff-filter=U']).toString().trim()
  console.log(`${id}: ${git(['log', '-1', '--format=%s', id]).toString().trim()}\n`)
  console.log(open ? `Both versions changed these, solve them by hand:\n  ${open.replaceAll('\n', '\n  ')}` : 'Everything fitted.')
  console.log(`
Then: one more than ours in Content.Version if it changed there, build, run the self-test, write the boards with sync-docs, commit.
Is the date on top of the changelog today's? To give it up: git reset --hard`)
}

const [what, ...rest] = process.argv.slice(2)
if (what === 'list') { const v = read(rest[0]); for (const [m, files] of modules(v)) console.log(`${m} (${files.length}): ${about(files, v)}`) }
else if (what === 'compare') compare(rest[0])
else if (what === 'show' && rest[0]) show(rest[0], rest[1])
else if (what === 'take' && rest[0]) take(rest[0], rest[1])
else if (what === 'pick' && rest[0]) pick(rest[0])
else stop('Use: list [REF] | compare REF | show NAME [REF] | take NAME REF | pick COMMIT')
