import { chromium } from 'playwright'
import fs from 'node:fs/promises'

const browser = await chromium.launch({ headless: true })
const page = await browser.newPage({ viewport: { width: 1440, height: 1100 } })

try {
  await page.goto('http://localhost:5173/login', { waitUntil: 'networkidle' })
  await page.fill('#loginEmail', 'patient@propeliq.dev')
  await page.fill('#loginPassword', 'Patient@12345!')
  await page.getByRole('button', { name: 'Sign in' }).click()
  await page.waitForLoadState('networkidle')

  const healthIntakeLink = page.getByRole('link', { name: /Health Intake/i })
  await healthIntakeLink.click()
  await page.waitForLoadState('networkidle')
  await page.getByRole('heading', { name: 'Health Intake' }).waitFor()

  const pageText = await page.locator('body').innerText()
  const summary = {
    url: page.url(),
    hasHeader: pageText.includes('Health Intake'),
    hasManualToggle: pageText.includes('Manual Form'),
    hasPatientBadge: pageText.includes('Patient'),
    hasSaveAction: pageText.includes('Save intake & return to appointments'),
    hasGreeting: pageText.includes('health intake assistant'),
    excerpt: pageText.slice(0, 1200),
  }

  await page.screenshot({
    path: '../artifacts/frontend-quality/health-intake-live-validation.png',
    fullPage: true,
  })
  await fs.writeFile(
    '../artifacts/frontend-quality/health-intake-live-validation.json',
    JSON.stringify(summary, null, 2),
  )

  console.log(JSON.stringify(summary, null, 2))
} finally {
  await browser.close()
}
