import fs from 'node:fs'
import path from 'node:path'
import process from 'node:process'
import { fileURLToPath } from 'node:url'

const currentDir = path.dirname(fileURLToPath(import.meta.url))
const repoRoot = path.resolve(currentDir, '..', '..')

const tokenSources = [
  path.join(repoRoot, '.propel', 'context', 'docs', 'designsystem.md'),
  path.join(repoRoot, '.propel', 'context', 'wireframes', 'Hi-Fi', 'shared.css'),
]

function extractColorTokens(content) {
  const tokens = new Map()
  const tokenPattern = /--([a-z0-9-]+)\s*:\s*(#[0-9a-fA-F]{6})\s*;/g

  let match = tokenPattern.exec(content)
  while (match) {
    tokens.set(match[1], match[2].toUpperCase())
    match = tokenPattern.exec(content)
  }

  return tokens
}

function loadColorTokens() {
  const merged = new Map()

  for (const source of tokenSources) {
    if (!fs.existsSync(source)) {
      continue
    }

    const content = fs.readFileSync(source, 'utf8')
    const tokens = extractColorTokens(content)

    for (const [name, value] of tokens) {
      merged.set(name, value)
    }
  }

  return merged
}

function hexToRgb(hex) {
  const clean = hex.replace('#', '')
  const value = Number.parseInt(clean, 16)

  return {
    r: (value >> 16) & 255,
    g: (value >> 8) & 255,
    b: value & 255,
  }
}

function toLinear(channel) {
  const s = channel / 255
  return s <= 0.03928 ? s / 12.92 : ((s + 0.055) / 1.055) ** 2.4
}

function luminance(hex) {
  const { r, g, b } = hexToRgb(hex)
  return 0.2126 * toLinear(r) + 0.7152 * toLinear(g) + 0.0722 * toLinear(b)
}

function contrastRatio(foreground, background) {
  const l1 = luminance(foreground)
  const l2 = luminance(background)
  const [bright, dark] = l1 > l2 ? [l1, l2] : [l2, l1]
  return (bright + 0.05) / (dark + 0.05)
}

const requiredChecks = [
  {
    id: 'text-primary-on-white',
    foreground: 'color-neutral-900',
    background: 'color-white',
    minRatio: 4.5,
  },
  {
    id: 'text-secondary-on-white',
    foreground: 'color-neutral-700',
    background: 'color-white',
    minRatio: 4.5,
  },
  {
    id: 'text-primary-brand-on-white',
    foreground: 'color-brand-primary',
    background: 'color-white',
    minRatio: 4.5,
  },
  {
    id: 'text-info-on-white',
    foreground: 'color-info',
    background: 'color-white',
    minRatio: 4.5,
  },
  {
    id: 'text-critical-on-white',
    foreground: 'color-critical',
    background: 'color-white',
    minRatio: 4.5,
  },
  {
    id: 'focus-ring-primary-light-on-white',
    foreground: 'color-brand-primary-light',
    background: 'color-white',
    minRatio: 3,
  },
  {
    id: 'focus-ring-primary-on-neutral-100',
    foreground: 'color-brand-primary',
    background: 'color-neutral-100',
    minRatio: 3,
  },
]

const tokens = loadColorTokens()

if (tokens.size === 0) {
  console.error('No design tokens were found for contrast validation.')
  process.exit(1)
}

let hasFailure = false

console.log('Accessibility token contrast checks:')

for (const check of requiredChecks) {
  const foreground = tokens.get(check.foreground)
  const background = tokens.get(check.background)

  if (!foreground || !background) {
    hasFailure = true
    console.error(
      `FAIL ${check.id}: missing token(s) foreground=${check.foreground} background=${check.background}`,
    )
    continue
  }

  const ratio = contrastRatio(foreground, background)
  const passed = ratio >= check.minRatio

  if (!passed) {
    hasFailure = true
  }

  const status = passed ? 'PASS' : 'FAIL'
  console.log(
    `${status} ${check.id}: ${foreground} on ${background} ratio=${ratio.toFixed(2)} required>=${check.minRatio}`,
  )
}

if (hasFailure) {
  console.error('Contrast validation failed. Merge is blocked until token ratios meet thresholds.')
  process.exit(1)
}

console.log('Contrast validation passed.')
