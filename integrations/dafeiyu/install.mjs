#!/usr/bin/env node
/**
 * 把「课程任务」接进大肥鱼桌面宠物。
 *
 * 安全模型：
 *   1. 预检（不写任何文件）：插件结构、两处补丁的锚点、Python / PySide6 版本、写权限；
 *   2. 应用（事务式）：备份 → 原子写文件 → 停用内置 exe → 写安装清单；任一步失败全部回滚；
 *   3. 清单 `.dafeiyu-course-tasks.json` 记录改动前后的哈希，卸载据此判断文件有没有被外部改过。
 *
 * 用法：
 *   node install.mjs                  预检并安装（自动找 DSH desktop profile）
 *   node install.mjs --dry-run        只预检、打印将要做的改动，不写文件
 *   node install.mjs --plugin <目录>   指定插件目录
 *   node install.mjs --install-deps   缺 PySide6 时先自动安装，装好后再改文件
 *   node install.mjs --skip-deps      跳过依赖检查（仅用于测试/特殊环境）
 *
 * 退出码：0 成功/无需改动；1 预检失败或应用失败（已回滚）；2 用法错误。
 */

import { spawnSync } from 'node:child_process'
import { createHash } from 'node:crypto'
import {
  accessSync, constants as fsConstants, copyFileSync, existsSync,
  readFileSync, renameSync, rmSync, writeFileSync,
} from 'node:fs'
import { join, resolve } from 'node:path'

const TOOL = 'dafeiyu-course-tasks'
const VERSION = '0.2.0'
const BACKUP_SUFFIX = '.bak-course-tasks'
const MANIFEST_NAME = '.dafeiyu-course-tasks.json'
const REQUIRED_PYTHON = [3, 10, 0]
const REQUIRED_PYSIDE = [6, 7, 0]

const args = process.argv.slice(2)
const flag = (name) => args.includes(name)
const option = (name, fallback) => {
  const index = args.indexOf(name)
  return index >= 0 && args[index + 1] ? args[index + 1] : fallback
}

const log = (message) => console.log(message)
const warn = (message) => console.warn(`[注意] ${message}`)
const problems = []

function usageExit(message) {
  console.error(`\n[用法错误] ${message}\n`)
  process.exit(2)
}

if (flag('--help') || flag('-h')) {
  log(readFileSync(new URL(import.meta.url), 'utf8').split('*/')[0].split('/**')[1] || '')
  process.exit(0)
}

function fail(message) {
  console.error(`\n[失败] ${message}\n`)
  process.exit(1)
}

const sha256 = (value) => createHash('sha256').update(value).digest('hex')
const toVersion = (text) => {
  const match = String(text || '').match(/(\d+)\.(\d+)(?:\.(\d+))?/)
  return match ? [Number(match[1]), Number(match[2]), Number(match[3] || 0)] : undefined
}
const atLeast = (actual, required) => {
  for (let index = 0; index < required.length; index += 1) {
    const a = actual[index] ?? 0
    const b = required[index]
    if (a > b) return true
    if (a < b) return false
  }
  return true
}
const show = (version) => (version ? version.join('.') : '未知')

function writeAtomic(file, content) {
  const temporary = `${file}.tmp-${process.pid}`
  try {
    writeFileSync(temporary, content, 'utf8')
    renameSync(temporary, file)
  } finally {
    rmSync(temporary, { force: true })
  }
}

function defaultPluginDir() {
  const dshHome = process.env.DSH_HOME || join(process.env.USERPROFILE || '', '.dsh')
  return join(dshHome, 'profiles', 'desktop', 'node_modules', '@piaobo_gz', 'dafeiyu-buchibaifan')
}

const pluginDir = resolve(option('--plugin', defaultPluginDir()))
const helperPy = join(pluginDir, 'runtime', 'helper.py')
const helperProcess = join(pluginDir, 'src', 'helper-process.js')
const bundledExe = join(pluginDir, 'runtime', 'bin', 'win32-x64', 'dsh-dafeiyu-helper.exe')
const disabledExe = `${bundledExe}.disabled`
const manifestPath = join(pluginDir, MANIFEST_NAME)

// ---------------------------------------------------------------- 补丁内容

const taskCard = `    except ValueError:
        return False, "余额查询失败", "返回数据无法解析"


# 课程任务面板的数据目录：课程面板把缓存和完成状态都放在这里。
TASK_PANEL_DATA = Path(os.environ.get("LOCALAPPDATA") or Path.home()) / "CourseTaskPanel"


def _format_task_deadline(deadline_ms: Any) -> str:
    """把毫秒时间戳渲染成「今天 23:59 / 明天 08:00 / 12-15 23:59」，未知就留空。"""
    try:
        value = int(deadline_ms)
    except (TypeError, ValueError):
        return ""
    if value <= 0 or value > 253402300799999:
        return ""
    moment = time.localtime(value / 1000)
    today = time.localtime()
    if (moment.tm_year, moment.tm_yday) == (today.tm_year, today.tm_yday):
        return "今天 " + time.strftime("%H:%M", moment)
    tomorrow = time.localtime(time.time() + 86400)
    if (moment.tm_year, moment.tm_yday) == (tomorrow.tm_year, tomorrow.tm_yday):
        return "明天 " + time.strftime("%H:%M", moment)
    return time.strftime("%m-%d %H:%M", moment)


def fetch_pending_tasks(limit: int = 3) -> tuple[int, str]:
    """读取课程任务面板的缓存，汇总未完成任务。

    返回 (未完成数量, 明细文本)。缓存不存在时返回 (0, "")，调用方可以退回余额卡片。
    """
    tasks_path = TASK_PANEL_DATA / "tasks.json"
    try:
        payload = json.loads(tasks_path.read_text(encoding="utf-8-sig"))
    except (OSError, ValueError):
        return 0, ""
    tasks = payload.get("tasks") if isinstance(payload, dict) else payload
    if not isinstance(tasks, list):
        return 0, ""

    done: set[str] = set()
    try:
        saved = json.loads((TASK_PANEL_DATA / "done.json").read_text(encoding="utf-8-sig"))
    except (OSError, ValueError):
        saved = None
    if isinstance(saved, list):
        done = {str(item) for item in saved}

    pending = [
        task for task in tasks
        if isinstance(task, dict) and str(task.get("id")) not in done
    ]

    def sort_key(task: dict) -> tuple[int, int]:
        try:
            deadline = int(task.get("deadline") or 0)
        except (TypeError, ValueError):
            deadline = 0
        return (0, deadline) if deadline > 0 else (1, 0)

    pending.sort(key=sort_key)
    if not pending:
        return 0, ""

    lines = []
    for index, task in enumerate(pending[:limit], start=1):
        title = str(task.get("title") or "未命名任务").strip()
        when = _format_task_deadline(task.get("deadline"))
        lines.append(f"{index}. {title}" + (f"（{when}）" if when else ""))
    detail = " · ".join(lines)
    if len(pending) > limit:
        detail += f" · 还有 {len(pending) - limit} 项"
    return len(pending), detail


class EventRecorder:`

const clickBranch = `            if fresh_session:
                # 有未完成的课程任务就先报任务；没有就维持原来的余额卡片。
                pending_count, pending_detail = fetch_pending_tasks()
                if pending_count > 0:
                    self.model.play_overlay("head_pat")
                    self._show_overlay(
                        f"还有 {pending_count} 个任务没交",
                        pending_detail,
                        "SUCCESS",
                        6000,
                    )
                    return
                self._start_balance_fetch(relative_x, relative_y, pet_width, pet_height)
                return`

const pythonSelection = `// [course-tasks patch] 课程任务卡片要改 runtime/helper.py，而打包的 exe 换不掉脚本，
// 所以内置 exe 不在时优先用本机 Python 跑源码版（需要 pip install PySide6）。
function localPython() {
  const configured = process.env.DSH_DAFEIYU_PYTHON
  if (configured) return configured
  const local = process.env.LOCALAPPDATA
  if (process.platform === 'win32' && local) {
    for (const version of ['Python314', 'Python313', 'Python312', 'Python311']) {
      const candidate = join(local, 'Programs', 'Python', version, 'python.exe')
      if (existsSync(candidate)) return candidate
    }
  }
  return undefined
}

function defaultCommand() {
  if (process.platform === 'win32' && existsSync(bundledHelperPath)) return bundledHelperPath
  const python = localPython()
  if (python) return python
  return process.platform === 'win32' ? 'py' : 'python3'
}`

const targets = [
  {
    file: helperPy,
    label: 'runtime/helper.py',
    edits: [
      {
        anchor: `    except ValueError:
        return False, "余额查询失败", "返回数据无法解析"


class EventRecorder:`,
        replacement: taskCard,
        applied: (text) => text.includes('def fetch_pending_tasks'),
        name: '新增 fetch_pending_tasks()',
      },
      {
        anchor: `            if fresh_session:
                self._start_balance_fetch(relative_x, relative_y, pet_width, pet_height)
                return`,
        replacement: clickBranch,
        applied: (text) => text.includes('pending_count, pending_detail = fetch_pending_tasks()'),
        name: '点击分支改为先报任务',
      },
    ],
  },
  {
    file: helperProcess,
    label: 'src/helper-process.js',
    edits: [
      {
        anchor: `import { dirname, resolve } from 'node:path'`,
        replacement: `import { dirname, join, resolve } from 'node:path'`,
        applied: (text) => text.includes(`import { dirname, join, resolve } from 'node:path'`),
        name: '补 join 导入',
      },
      {
        anchor: `function defaultCommand() {
  if (process.platform === 'win32' && existsSync(bundledHelperPath)) return bundledHelperPath
  return process.env.DSH_DAFEIYU_PYTHON || (process.platform === 'win32' ? 'py' : 'python3')
}`,
        replacement: pythonSelection,
        applied: (text) => text.includes('function localPython()'),
        name: '内置 exe 缺失时用本机 Python',
      },
    ],
  },
]

// ---------------------------------------------------------------- 预检

log(`插件目录：${pluginDir}`)

for (const target of targets) {
  if (!existsSync(target.file)) problems.push(`找不到 ${target.label}（插件没装，或 --plugin 指错了）`)
}

const plan = []
if (!problems.length) {
  for (const target of targets) {
    const original = readFileSync(target.file, 'utf8')
    const eol = original.includes('\r\n') ? '\r\n' : '\n'
    const withEol = (value) => value.split('\n').join(eol)
    let text = original
    const edits = []
    for (const edit of target.edits) {
      if (edit.applied(text)) continue
      const anchor = withEol(edit.anchor)
      if (!text.includes(anchor)) {
        problems.push(`${target.label} 里找不到锚点「${edit.anchor.split('\n')[0].trim()}」——插件版本可能已经变了`)
        continue
      }
      text = text.replace(anchor, withEol(edit.replacement))
      edits.push(edit.name)
    }
    if (edits.length) plan.push({ target, original, patched: text, edits, eol })
  }
}

for (const target of targets) {
  if (!existsSync(target.file)) continue
  try {
    accessSync(target.file, fsConstants.W_OK)
  } catch {
    problems.push(`${target.label} 不可写（权限不足或被占用）`)
  }
}

function probeEnvironment() {
  const script = [
    'import json, sys',
    'info = {"python": "%d.%d.%d" % sys.version_info[:3]}',
    'try:',
    '    import PySide6',
    '    info["pyside"] = PySide6.__version__',
    'except Exception:',
    '    info["pyside"] = None',
    'print(json.dumps(info))',
  ].join('\n')
  const candidates = [process.env.DSH_DAFEIYU_PYTHON, 'py', 'python', 'python3'].filter(Boolean)
  for (const command of candidates) {
    const argv = command === 'py' ? ['-3', '-c', script] : ['-c', script]
    const result = spawnSync(command, argv, { encoding: 'utf8', windowsHide: true })
    if (result.status !== 0 || !result.stdout) continue
    try {
      const info = JSON.parse(result.stdout.trim().split('\n').pop())
      return { command, python: info.python, pyside: info.pyside }
    } catch {
      continue
    }
  }
  return undefined
}

let environment
if (!flag('--skip-deps')) {
  environment = probeEnvironment()
  if (!environment) {
    problems.push('找不到可用的 Python（需要 3.10+）。装好后重试，或用 DSH_DAFEIYU_PYTHON 指定解释器')
  } else {
    const pythonVersion = toVersion(environment.python)
    if (!pythonVersion || !atLeast(pythonVersion, REQUIRED_PYTHON)) {
      problems.push(`Python 版本过低：${environment.python}（需要 ${show(REQUIRED_PYTHON)}+）`)
    }
    const pysideVersion = toVersion(environment.pyside)
    if (!pysideVersion) {
      if (flag('--install-deps')) {
        const pipArgs = environment.command === 'py'
          ? ['-3', '-m', 'pip', 'install', 'PySide6>=6.7,<7']
          : ['-m', 'pip', 'install', 'PySide6>=6.7,<7']
        log(`正在安装 PySide6（${environment.command}）…`)
        const install = spawnSync(environment.command, pipArgs, { stdio: 'inherit', windowsHide: true })
        if (install.status !== 0) fail('PySide6 安装失败，未改动任何文件。')
        environment = probeEnvironment()
        if (!environment || !toVersion(environment.pyside)) fail('PySide6 装好了但导入仍然失败，未改动任何文件。')
      } else {
        problems.push('没有 PySide6。先执行 `py -3 -m pip install "PySide6>=6.7,<7"`，或加 --install-deps 让脚本代装')
      }
    } else if (!atLeast(pysideVersion, REQUIRED_PYSIDE)) {
      problems.push(`PySide6 版本过低：${environment.pyside}（需要 ${show(REQUIRED_PYSIDE)}+）`)
    }
  }
} else {
  warn('已跳过依赖检查（--skip-deps），安装后宠物可能起不来')
}

if (problems.length) {
  console.error('')
  for (const problem of problems) console.error(`  ✗ ${problem}`)
  fail('预检未通过，未改动任何文件。')
}

if (!plan.length) {
  log('补丁都已经在，无需改动。')
  if (!existsSync(manifestPath)) log('提示：没有找到安装清单，卸载将退回「按标记判断」的兼容模式。')
} else {
  log('计划改动：')
  for (const item of plan) {
    for (const edit of item.edits) log(`  • ${item.target.label}：${edit}`)
  }
  if (existsSync(bundledExe)) log('  • 停用内置 helper exe → 改为跑源码版')
  if (environment) log(`  • 依赖：Python ${environment.python} / PySide6 ${environment.pyside ?? '跳过'}`)
}

if (flag('--dry-run')) {
  log('\n（--dry-run）没有写入任何文件。')
  process.exit(0)
}

// ---------------------------------------------------------------- 应用 + 回滚

const applied = []
let exeRenamed = false

function rollback() {
  for (const item of applied.reverse()) {
    try {
      writeAtomic(item.file, item.original)
    } catch (error) {
      console.error(`  ! 回滚 ${item.file} 失败：${error.message}`)
    }
  }
  if (exeRenamed) {
    try {
      if (existsSync(disabledExe) && !existsSync(bundledExe)) renameSync(disabledExe, bundledExe)
    } catch (error) {
      console.error(`  ! 恢复内置 exe 失败：${error.message}`)
    }
  }
  try {
    rmSync(manifestPath, { force: true })
  } catch {}
}

try {
  for (const item of plan) {
    const backup = item.target.file + BACKUP_SUFFIX
    copyFileSync(item.target.file, backup)
    writeAtomic(item.target.file, item.patched)
    applied.push({ file: item.target.file, original: item.original })
  }

  if (existsSync(bundledExe)) {
    renameSync(bundledExe, disabledExe)
    exeRenamed = true
  }

  const manifest = {
    tool: TOOL,
    version: VERSION,
    installedAt: new Date().toISOString(),
    pluginDir,
    files: plan.map((item) => ({
      path: item.target.label,
      backup: `${item.target.label}${BACKUP_SUFFIX}`,
      before: sha256(item.original),
      after: sha256(item.patched),
    })),
    exe: exeRenamed ? { original: 'runtime/bin/win32-x64/dsh-dafeiyu-helper.exe', renamedTo: 'runtime/bin/win32-x64/dsh-dafeiyu-helper.exe.disabled' } : null,
    environment: environment ? { python: environment.python, pyside: environment.pyside } : null,
  }
  writeAtomic(manifestPath, `${JSON.stringify(manifest, null, 2)}\n`)
} catch (error) {
  rollback()
  fail(`应用过程中出错，已回滚：${error.message}`)
}

log(`
安装完成：改动 ${plan.length} 个文件${exeRenamed ? '，已停用内置 exe' : ''}。

接下来：
  1. 彻底退出 DSH 桌面端再打开（让插件重新拉起宠物进程）；
  2. 打开「课程任务面板」，用「Edge 登录」登录课堂派 / 学习通，点刷新同步一次；
  3. 点一下大肥鱼：有未完成任务时气泡显示「还有 N 个任务没交」+ 前三条明细。

还原：node uninstall.mjs`)
