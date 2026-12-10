#!/usr/bin/env node
/**
 * 安装/卸载安全性测试。
 *
 * 全部在临时目录里的插件副本上跑，不碰真实插件。
 * 夹具（未打补丁的原始文件）默认取自已安装插件的 `*.bak`，也可以用环境变量指定：
 *   CT_FIXTURE_HELPER / CT_FIXTURE_HELPER_PROCESS
 *
 * 跑法：npm test   或   node --test tests/
 */

import assert from 'node:assert/strict'
import { spawnSync } from 'node:child_process'
import { createHash } from 'node:crypto'
import {
  copyFileSync, existsSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync,
} from 'node:fs'
import { homedir, tmpdir } from 'node:os'
import { dirname, join, resolve } from 'node:path'
import { fileURLToPath } from 'node:url'
import { after, describe, test } from 'node:test'

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..')
const installScript = join(root, 'install.mjs')
const uninstallScript = join(root, 'uninstall.mjs')
const plugin = resolve(
  process.env.DSH_HOME || join(homedir(), '.dsh'),
  'profiles', 'desktop', 'node_modules', '@piaobo_gz', 'dafeiyu-buchibaifan',
)
const fixtureHelper = process.env.CT_FIXTURE_HELPER || join(plugin, 'runtime', 'helper.py.bak')
const fixtureJs = process.env.CT_FIXTURE_HELPER_PROCESS || join(plugin, 'src', 'helper-process.js.bak')
const fixturesReady = existsSync(fixtureHelper) && existsSync(fixtureJs)
const skip = fixturesReady ? false : '找不到原始插件夹具（先装插件，或设置 CT_FIXTURE_HELPER / CT_FIXTURE_HELPER_PROCESS）'

const tempDirs = []
after(() => {
  for (const dir of tempDirs) rmSync(dir, { recursive: true, force: true })
})

const sha256 = (file) => createHash('sha256').update(readFileSync(file)).digest('hex')

/** 造一个临时插件副本：原始 helper.py / helper-process.js + 一个假的打包 exe。 */
function makePluginCopy({ breakAnchor = false } = {}) {
  const dir = mkdtempSync(join(tmpdir(), 'dafeiyu-ct-'))
  tempDirs.push(dir)
  mkdirSync(join(dir, 'runtime', 'bin', 'win32-x64'), { recursive: true })
  mkdirSync(join(dir, 'src'), { recursive: true })
  copyFileSync(fixtureHelper, join(dir, 'runtime', 'helper.py'))
  copyFileSync(fixtureJs, join(dir, 'src', 'helper-process.js'))
  writeFileSync(join(dir, 'runtime', 'bin', 'win32-x64', 'dsh-dafeiyu-helper.exe'), 'fake-bundled-helper')

  if (breakAnchor) {
    const file = join(dir, 'runtime', 'helper.py')
    const text = readFileSync(file, 'utf8').replace(
      '                self._start_balance_fetch(relative_x, relative_y, pet_width, pet_height)',
      '                self._start_balance_fetch(relative_x, relative_y, 1, 1)',
    )
    writeFileSync(file, text, 'utf8')
  }
  return dir
}

function run(script, dir, extraArgs = [], env = {}) {
  const result = spawnSync(process.execPath, [script, '--plugin', dir, ...extraArgs], {
    encoding: 'utf8',
    windowsHide: true,
    env: { ...process.env, ...env },
  })
  return { code: result.status, out: `${result.stdout}${result.stderr}` }
}

function snapshot(dir) {
  return {
    helper: sha256(join(dir, 'runtime', 'helper.py')),
    js: sha256(join(dir, 'src', 'helper-process.js')),
    exe: existsSync(join(dir, 'runtime', 'bin', 'win32-x64', 'dsh-dafeiyu-helper.exe')),
    disabled: existsSync(join(dir, 'runtime', 'bin', 'win32-x64', 'dsh-dafeiyu-helper.exe.disabled')),
    manifest: existsSync(join(dir, '.dafeiyu-course-tasks.json')),
  }
}

describe('install / uninstall 安全性', { skip }, () => {
  test('全新安装：打补丁、停用 exe、写清单', () => {
    const dir = makePluginCopy()
    const before = snapshot(dir)
    const { code, out } = run(installScript, dir)
    assert.equal(code, 0, out)
    const after = snapshot(dir)
    assert.match(readFileSync(join(dir, 'runtime', 'helper.py'), 'utf8'), /def fetch_pending_tasks/)
    assert.match(readFileSync(join(dir, 'src', 'helper-process.js'), 'utf8'), /function localPython\(\)/)
    assert.notEqual(after.helper, before.helper)
    assert.notEqual(after.js, before.js)
    assert.equal(after.exe, false, '内置 exe 应被改名')
    assert.equal(after.disabled, true)
    assert.equal(after.manifest, true)
    assert.ok(existsSync(join(dir, 'runtime', 'helper.py.bak-course-tasks')), '应留下备份')
  })

  test('重复安装：幂等，不改文件', () => {
    const dir = makePluginCopy()
    assert.equal(run(installScript, dir).code, 0)
    const first = snapshot(dir)
    const { code, out } = run(installScript, dir)
    assert.equal(code, 0, out)
    assert.match(out, /无需改动/)
    assert.deepEqual(snapshot(dir), first)
  })

  test('缺 PySide6：预检失败且不写任何文件', () => {
    const dir = makePluginCopy()
    const before = snapshot(dir)

    const venv = mkdtempSync(join(tmpdir(), 'dafeiyu-venv-'))
    tempDirs.push(venv)
    const created = spawnSync('py', ['-3', '-m', 'venv', venv], { encoding: 'utf8', windowsHide: true })
    if (created.status !== 0) {
      console.log('跳过：无法创建测试用 venv')
      return
    }
    const venvPython = join(venv, 'Scripts', 'python.exe')
    if (!existsSync(venvPython)) {
      console.log('跳过：venv 里没有 python.exe')
      return
    }

    const { code, out } = run(installScript, dir, [], { DSH_DAFEIYU_PYTHON: venvPython })
    assert.notEqual(code, 0, '缺依赖时应当失败')
    assert.match(out, /PySide6/)
    assert.deepEqual(snapshot(dir), before, '预检失败不能留下半安装')
  })

  test('插件版本不兼容：锚点缺失时失败且不写文件', () => {
    const dir = makePluginCopy({ breakAnchor: true })
    const before = snapshot(dir)
    const { code, out } = run(installScript, dir)
    assert.notEqual(code, 0)
    assert.match(out, /找不到锚点/)
    assert.deepEqual(snapshot(dir), before)
  })

  test('卸载：还原原始字节、恢复 exe、删除清单', () => {
    const dir = makePluginCopy()
    const original = snapshot(dir)
    assert.equal(run(installScript, dir).code, 0)
    const { code, out } = run(uninstallScript, dir)
    assert.equal(code, 0, out)
    const restored = snapshot(dir)
    assert.equal(restored.helper, original.helper)
    assert.equal(restored.js, original.js)
    assert.equal(restored.exe, true)
    assert.equal(restored.disabled, false)
    assert.equal(restored.manifest, false)
    assert.equal(existsSync(join(dir, 'runtime', 'helper.py.bak-course-tasks')), false, '备份应被清理')
  })

  test('卸载：文件被外部改过时跳过，--force 才覆盖', () => {
    const dir = makePluginCopy()
    const original = snapshot(dir)
    assert.equal(run(installScript, dir).code, 0)

    const helperFile = join(dir, 'runtime', 'helper.py')
    writeFileSync(helperFile, `${readFileSync(helperFile, 'utf8')}\n# upstream update\n`, 'utf8')
    const modified = sha256(helperFile)

    const first = run(uninstallScript, dir)
    assert.equal(first.code, 0, first.out)
    assert.match(first.out, /被改过/)
    assert.equal(sha256(helperFile), modified, '不能覆盖外部改动')
    assert.equal(snapshot(dir).js, original.js, '没被外部改过的文件照常还原')
    assert.equal(snapshot(dir).manifest, true, '有冲突时保留清单')

    const forced = run(uninstallScript, dir, ['--force'])
    assert.equal(forced.code, 0, forced.out)
    assert.equal(snapshot(dir).helper, original.helper)
    assert.equal(snapshot(dir).manifest, false)
  })

  test('没有清单时按标记还原（兼容模式）', () => {
    const dir = makePluginCopy()
    const original = snapshot(dir)
    assert.equal(run(installScript, dir).code, 0)
    rmSync(join(dir, '.dafeiyu-course-tasks.json'), { force: true })

    const { code, out } = run(uninstallScript, dir)
    assert.equal(code, 0, out)
    assert.match(out, /兼容模式/)
    assert.equal(snapshot(dir).helper, original.helper)
    assert.equal(snapshot(dir).js, original.js)
    assert.equal(snapshot(dir).exe, true)
  })

  test('--dry-run 不写文件', () => {
    const dir = makePluginCopy()
    const before = snapshot(dir)
    const { code, out } = run(installScript, dir, ['--dry-run'])
    assert.equal(code, 0, out)
    assert.deepEqual(snapshot(dir), before)
  })
})
