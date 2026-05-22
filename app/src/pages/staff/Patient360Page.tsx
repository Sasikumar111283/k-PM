import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { patient360TabOrder, type Patient360Category } from '../../types/patient360Tabbed'
import '../../styles/accessibility.css'
import './patient-360.css'

const tabs: Patient360Category[] = [...patient360TabOrder]

interface VitalRow {
  field: string
  value: string
  meta: string
  review: string
  source: string
}

const vitalsRows: VitalRow[] = [
  {
    field: 'Blood Pressure',
    value: '118/76',
    meta: 'mmHg · Jan 8, 2026',
    review: '✓ Confirmed',
    source: '🧑 Staff',
  },
  {
    field: 'Weight',
    value: '68.2 kg',
    meta: 'Jan 8, 2026',
    review: '🤖 AI Extracted',
    source: '',
  },
  {
    field: 'Heart Rate',
    value: '72 bpm',
    meta: 'Jan 8, 2026',
    review: '✓ Confirmed',
    source: '',
  },
  {
    field: 'Temperature',
    value: '36.8°C',
    meta: 'Jan 8, 2026',
    review: '🤖 AI Extracted',
    source: '',
  },
  {
    field: 'SpO₂',
    value: '98%',
    meta: 'Jan 8, 2026',
    review: '✓ Confirmed',
    source: '',
  },
  {
    field: 'BMI',
    value: '23.4',
    meta: 'Normal range',
    review: '⏳ Pending',
    source: '',
  },
]

export default function Patient360Page() {
  const { patientId } = useParams<{ patientId: string }>()
  const [activeTab, setActiveTab] = useState<Patient360Category>('Vitals')

  useEffect(() => {
    document.title = 'Patient 360 | PatientAccess'
  }, [])

  return (
    <section className="patient360-contract-page" aria-labelledby="patient-360-title">
      <header className="patient360-contract-header">
        <div className="patient360-contract-header-main">
          <Link to="/staff/dashboard" className="patient360-contract-back-link">
            ← Back
          </Link>
          <h1 id="patient-360-title" className="patient360-contract-title">
            Patient 360° — Sarah Johnson
          </h1>
          <Link
            to={patientId ? `/staff/patients/${encodeURIComponent(patientId)}/code-verification` : '/staff/code-verification'}
            className="patient360-contract-code-link"
          >
            ✓ Code Verification
          </Link>
        </div>

        <div className="patient360-contract-provider">
          <span>Provider</span>
          <span className="patient360-contract-provider-avatar" aria-hidden="true">
            MC
          </span>
        </div>
      </header>

      <article className="patient360-contract-summary-card" aria-label="Patient summary">
        <div className="patient360-contract-patient-row">
          <span className="patient360-contract-patient-avatar" aria-hidden="true">
            SJ
          </span>
          <div>
            <h2>Sarah Johnson</h2>
            <p>PAT-0000123 · DOB Apr 15, 1990 (35 yrs) · Female</p>
            <p>BCBS BCB123456789</p>
          </div>
        </div>
        <div className="patient360-contract-badges">
          <span className="patient360-pill patient360-pill-risk">✓ Low Risk</span>
          <span className="patient360-pill patient360-pill-ai">🤖 AI Assessed</span>
          <span className="patient360-pill patient360-pill-status">Confirmed · Jan 22</span>
        </div>
      </article>

      <div className="patient360-contract-alert" role="alert">
        <span aria-hidden="true">⚠️</span>
        <p>Drug interaction flagged: Lisinopril + Potassium supplement — potential hyperkalaemia risk. 🤖 AI Detected</p>
      </div>

      <div className="patient360-contract-tabs" role="tablist" aria-label="Patient 360 tabs">
        {tabs.map((tab) => (
          <button
            key={tab}
            id={`patient360-contract-tab-${tab.toLowerCase()}`}
            type="button"
            className="patient360-contract-tab-button"
            role="tab"
            aria-selected={activeTab === tab}
            aria-controls={`patient360-contract-panel-${tab.toLowerCase()}`}
            onClick={() => setActiveTab(tab)}
          >
            {tab}
          </button>
        ))}
      </div>

      <div
        id={`patient360-contract-panel-${activeTab.toLowerCase()}`}
        className="patient360-contract-panel"
        role="tabpanel"
        aria-labelledby={`patient360-contract-tab-${activeTab.toLowerCase()}`}
      >
        {activeTab === 'Vitals' ? (
          <ul className="patient360-contract-vitals-list" aria-label="Vitals details">
            {vitalsRows.map((row) => (
              <li key={row.field} className="patient360-contract-vital-item">
                <div>
                  <p className="patient360-contract-vital-field">{row.field}</p>
                  <p className="patient360-contract-vital-value">{row.value}</p>
                  <p className="patient360-contract-vital-meta">{row.meta}</p>
                </div>
                <div className="patient360-contract-vital-status-wrap">
                  <span className="patient360-contract-vital-status">{row.review}</span>
                  {row.source && <span className="patient360-contract-vital-source">{row.source}</span>}
                </div>
              </li>
            ))}
          </ul>
        ) : (
          <div className="patient360-contract-placeholder" role="status" aria-live="polite">
            {activeTab} content is intentionally hidden for this strict parity view.
          </div>
        )}
      </div>

      <p className="patient360-contract-legend">
        🤖 = AI-extracted from documents · ✓ = Staff-confirmed · ⏳ = Pending review
      </p>
    </section>
  )
}
