#!/usr/bin/env node
/**
 * 还原 install.mjs 做出的改动。
 *
 * 安全模型：优先读安装清单 `.dafeiyu-course-tasks.json`，逐个文件比对哈希：
 *   - 当前内容 == 安装时写入的内容 → 用备份还原；
 *   - 当前内容 == 安装前的内容   → 已经是原始状态，只清理备份；
 *   - 其他（插件更新过、被手工改过）→ 默认跳过并警告，避免用旧备份覆盖新版本；--force 强制还原。
 *
 * 用法：
 *   node uninstall.mjs
 *   node uninstall.mjs --plugin <目录>
 *   node uninstall.mjs --force        文件被外部改过时也强制还原
 *   node uninstall.mjs --dry-run      只报告将做什么
 */

import { createHash } from 'node:crypto'
import {
  existsSync, readFileSync, renameSync, rmSync, writeFileSync,
} from 'node:fs'
import { join, resolve } from 'node:path'

const BACKUP_SUFFIX = '.bak-course-tasks'
const MANIFEST_NAME = '.dafeiyu-course-tasks.json'

const args = process.argv.slice(2)
const flag = (name) => args.includes(name)
const option = (name, fallback) => {
  const index = args.indexOf(name)
  return index >= 0 && args[index + 1] ? args[index + 1] : fallback
}

const log = (message) => console.log(message)
const warn = (message) => console.warn(`[注意] ${message}`)
const sha256 = (value) => createHash('sha256').update(value).digest('hex')

function writeAtomic(file, content) {
  const temporary = `${file}.tmp-${process.pid}`
  try {
    writeFileSync(temporary, content, 'utf8')
    renameSync(temporary, file)
  } finally {
    rmSync(temporary, { force: true })
  }
}

const dshHome = process.env.DSH_HOME || join(process.env.USERPROFILE || '', '.dsh')
const pluginDir = resolve(option('--plugin', join(dshHome, 'profiles', 'desktop', 'node_modules', '@piaobo_gz', 'dafeiyu-buchibaifan')))
const manifestPath = join(pluginDir, MANIFEST_NAME)
const bundledExe = join(pluginDir, 'runtime', 'bin', 'win32-x64', 'dsh-dafeiyu-helper.exe')
const disabledExe = `${bundledExe}.disabled`
const dryRun = flag('--dry-run')
const force = flag('--force')

const MARKERS = {
  'runtime/helper.py': 'def fetch_pending_tasks',
  'src/helper-process.js': 'function localPython()',
}

function restoreFile(relativePath, expectedAfter, reason) {
  const file = join(pluginDir, relativePath)
  const backup = file + BACKUP_SUFFIX
  if (!existsSync(file)) {
    warn(`${relativePath} 不存在，跳过`)
    return 'skipped'
  }
  if (!existsSync(backup)) {
    warn(`${relativePath} 没有备份（可能已被还原过），跳过`)
    return 'skipped'
  }

  const current = readFileSync(file)
  const currentHash = sha256(current)

  if (expectedAfter && currentHash !== expectedAfter) {
    if (!force) {
      warn(`${relativePath} 在安装之后被改过（${reason}），为免用旧备份覆盖新版本，已跳过；需要强制还原时加 --force`)
      return 'conflict'
    }
    warn(`${relativePath} 已被外部修改，按 --force 强制还原`)
  }

  if (dryRun) {
    log(`将还原 ${relativePath}`)
    return 'restored'
  }
  writeAtomic(file, readFileSync(backup))
  rmSync(backup, { force: true })
  log(`已还原 ${relativePath}`)
  return 'restored'
}

if (!existsSync(pluginDir)) {
  console.error(`\n[失败] 找不到插件目录：${pluginDir}\n`)
  process.exit(1)
}

const results = []
let manifest

if (existsSync(manifestPath)) {
  manifest = JSON.parse(readFileSync(manifestPath, 'utf8'))
  log(`读取安装清单：${manifest.installedAt}（${manifest.version}）`)
  for (const entry of manifest.files ?? []) {
    results.push(restoreFile(entry.path, entry.after, '插件更新或被手工修改'))
  }
} else {
  warn('没有安装清单，退回按标记判断的兼容模式')
  for (const [relativePath, marker] of Object.entries(MARKERS)) {
    const file = join(pluginDir, relativePath)
    if (!existsSync(file) || !existsSync(file + BACKUP_SUFFIX)) {
      log(`跳过 ${relativePath}（没有补丁或没有备份）`)
      continue
    }
    if (!readFileSync(file, 'utf8').includes(marker)) {
      warn(`${relativePath} 看起来不是本工具改的，跳过`)
      continue
    }
    results.push(restoreFile(relativePath, undefined, '兼容模式'))
  }
}

if (existsSync(disabledExe) && !existsSync(bundledExe)) {
  if (dryRun) {
    log('将恢复内置 helper exe')
  } else {
    renameSync(disabledExe, bundledExe)
    log('已恢复内置 helper exe')
  }
} else if (!existsSync(disabledExe) && !existsSync(bundledExe)) {
  warn('内置 helper exe 和它的 .disabled 都不在，插件可能不是打包版')
}

const conflicts = results.filter((result) => result === 'conflict').length
if (manifest && !conflicts && !dryRun) {
  rmSync(manifestPath, { force: true })
  log('已删除安装清单')
}

if (conflicts) {
  log(`\n完成，但有 ${conflicts} 个文件因为被外部改过而跳过。确认要覆盖时加 --force。`)
} else if (dryRun) {
  log('\n（--dry-run）没有改动任何文件。')
} else {
  log('\n还原完成，重开 DSH 生效。')
}
