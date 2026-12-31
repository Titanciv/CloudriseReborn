// node --test tools/modules/modules.test.mjs
import assert from 'node:assert/strict'
import {execFileSync, spawnSync} from 'node:child_process'
import {fileURLToPath} from 'node:url'
import test from 'node:test'

const tool = fileURLToPath(new URL('modules.mjs', import.meta.url))
const run = (...args) => execFileSync(process.execPath, [tool, ...args], {encoding: 'utf8'})

test('files with the same name are one module', () => {
  const list = run('list')
  assert.match(list, /^Shouts \(5\): Lines a player says/m)
  assert.doesNotMatch(list, /^AuctionHouse /m)
  assert.match(list, /^Auction \(4\)/m)
})

test('a module names its files, what it needs and who calls it', () => {
  const card = run('show', 'cards')
  assert.match(card, /^Files\n {2}server\/Cards\.cs/m)
  assert.match(card, /server\/Game\.Inspect\.cs:\d+ .*Cards\.Open/)
  assert.match(card, /docs\/03-Systems\/Windows\.md/)
})

test('against itself nothing is missing', () => {
  const same = run('compare', 'HEAD')
  assert.match(same, /^Only in HEAD\n\nOnly here\n/m)
})

test('unknown names and versions are told, and nothing is copied', () => {
  for (const args of [['show', 'Nothing'], ['take', 'Cards'], ['take', 'Cards', 'no-such-version'], ['pick', 'no-such-commit'], ['pick'], ['what']]) {
    const answer = spawnSync(process.execPath, [tool, ...args], {encoding: 'utf8'})
    assert.equal(answer.status, 1)
    assert.ok(answer.stderr.length > 10)
  }
})
