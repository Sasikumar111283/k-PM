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

  await page.evaluate(() => {
    localStorage.setItem(
      'propeliq.booking.slot-search.v1',
      JSON.stringify({
        appointmentSummaries: [
          {
            appointmentId: 'scr008-demo-appointment',
            appointmentType: 0,
            appointmentTypeLabel: 'General Check-up',
            slotStartDateTimeUtc: '2026-01-22T09:00:00.000Z',
            slotEndDateTimeUtc: '2026-01-22T09:30:00.000Z',
            status: 'Confirmed',
            bookedAtUtc: '2025-12-20T10:00:00.000Z',
            cancellationReason: null,
          },
        ],
      }),
    )
  })

  await page.goto('http://localhost:5173/patient/intake/scr008-demo-appointment', {
    waitUntil: 'networkidle',
  })
  await page.getByRole('heading', { name: 'Health Intake' }).waitFor({ timeout: 15000 })

  const pageText = await page.locator('body').innerText()
  const summary = {
    url: page.url(),
    hasHeader: pageText.includes('Health Intake'),
    hasAppointmentMetadata: pageText.includes('General Check-up') && pageText.includes('Jan 22, 2026'),
    hasManualToggle: pageText.includes('Manual Form'),
    hasPatientBadge: pageText.includes('Patient'),
    hasSaveAction: pageText.includes('Save intake & return to appointments'),
    hasGreeting: pageText.includes('Hi Sarah Johnson!') || pageText.includes('health intake assistant'),
    excerpt: pageText.slice(0, 1400),
  }

  await page.screenshot({
    path: '../artifacts/frontend-quality/health-intake-appointment-live-validation.png',
    fullPage: true,
  })
  await fs.writeFile(
    '../artifacts/frontend-quality/health-intake-appointment-live-validation.json',
    JSON.stringify(summary, null, 2),
  )

  console.log(JSON.stringify(summary, null, 2))
} catch (error) {
  console.error(error)
  process.exitCode = 1
} finally {
  await browser.close()
}
