import fs from 'node:fs'
import path from 'node:path'
import process from 'node:process'
import { fileURLToPath } from 'node:url'

const currentDir = path.dirname(fileURLToPath(import.meta.url))
const repoRoot = path.resolve(currentDir, '..', '..')
const frontendRoot = path.join(repoRoot, 'app', 'src')
const outputDir = process.env.FRONTEND_OUTPUT_DIR || path.join(repoRoot, 'artifacts', 'frontend-quality')
const outputPath = path.join(outputDir, 'hardcoded-color-report.json')

const supportedExtensions = new Set(['.css', '.scss', '.ts', '.tsx', '.js', '.jsx'])
const ignoreFiles = new Set([
  path.join(frontendRoot, 'styles', 'tokens.css'),
])

const hexPattern = /#[0-9A-Fa-f]{3,8}\b/g

function stripComments(content, extension) {
  if (extension === '.css' || extension === '.scss') {
    return content.replace(/\/\*[\s\S]*?\*\//g, '')
  }

  if (extension === '.ts' || extension === '.tsx' || extension === '.js' || extension === '.jsx') {
    const withoutBlock = content.replace(/\/\*[\s\S]*?\*\//g, '')
    return withoutBlock.replace(/(^|[^:\\])\/\/.*$/gm, '$1')
  }

  return content
}

function collectFiles(root) {
  const files = []
  const queue = [root]

  while (queue.length > 0) {
    const current = queue.pop()
    const entries = fs.readdirSync(current, { withFileTypes: true })

    for (const entry of entries) {
      const fullPath = path.join(current, entry.name)
      if (entry.isDirectory()) {
        queue.push(fullPath)
        continue
      }

      if (!entry.isFile()) {
        continue
      }

      const extension = path.extname(entry.name).toLowerCase()
      if (supportedExtensions.has(extension) && !ignoreFiles.has(fullPath)) {
        files.push(fullPath)
      }
    }
  }

  return files
}

function indexToLineColumn(content, index) {
  const upToMatch = content.slice(0, index)
  const lines = upToMatch.split('\n')
  const line = lines.length
  const column = lines[lines.length - 1].length + 1
  return { line, column }
}

function collectViolations(filePath) {
  const extension = path.extname(filePath).toLowerCase()
  const raw = fs.readFileSync(filePath, 'utf8')
  const content = stripComments(raw, extension)
  const violations = []

  let match
  while ((match = hexPattern.exec(content)) !== null) {
    const location = indexToLineColumn(content, match.index)
    const lineText = content.split('\n')[location.line - 1]?.trim() ?? ''

    violations.push({
      file: path.relative(repoRoot, filePath).replaceAll('\\\\', '/'),
      line: location.line,
      column: location.column,
      value: match[0],
      snippet: lineText.slice(0, 180),
    })
  }

  return violations
}

function main() {
  const startedAtUtc = new Date().toISOString()
  const files = collectFiles(frontendRoot)
  const violations = files.flatMap((file) => collectViolations(file))

  const report = {
    startedAtUtc,
    completedAtUtc: new Date().toISOString(),
    frontendRoot: path.relative(repoRoot, frontendRoot).replaceAll('\\\\', '/'),
    scannedFileCount: files.length,
    scannedExtensions: Array.from(supportedExtensions),
    ignoredFiles: Array.from(ignoreFiles).map((value) => path.relative(repoRoot, value).replaceAll('\\\\', '/')),
    totalViolations: violations.length,
    violations,
  }

  fs.mkdirSync(outputDir, { recursive: true })
  fs.writeFileSync(outputPath, JSON.stringify(report, null, 2), 'utf8')

  console.log(`Wrote hard-coded color report: ${outputPath}`)

  if (violations.length > 0) {
    console.error(`Design token gate failed: found ${violations.length} hard-coded hex color value(s).`)
    const preview = violations.slice(0, 20)
    for (const item of preview) {
      console.error(`${item.file}:${item.line}:${item.column} ${item.value} ${item.snippet}`)
    }
    process.exit(1)
  }

  console.log('Hard-coded color scan passed.')
}

main()
