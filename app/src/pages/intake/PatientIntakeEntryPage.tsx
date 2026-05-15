import { Navigate, Link } from 'react-router-dom'
import { useBookingContext } from '../../context/BookingContext'
import { resolveNextIntakeAppointmentId } from './patientIntakeEntry'
import '../../styles/accessibility.css'
import '../../components/intake/ai-intake.css'

export default function PatientIntakeEntryPage() {
  const { appointmentSummaries } = useBookingContext()
  const appointmentId = resolveNextIntakeAppointmentId(appointmentSummaries)

  if (appointmentId) {
    return <Navigate to={`/patient/intake/${appointmentId}`} replace />
  }

  return (
    <section className="ai-intake-page" aria-labelledby="patient-intake-entry-title">
      <header className="ai-intake-header">
        <div className="ai-intake-header-info">
          <h1 id="patient-intake-entry-title">Health Intake</h1>
          <p>Select or book an appointment to complete intake.</p>
        </div>
        <div role="group" aria-label="Intake method" className="intake-mode-toggle">
          <button type="button" className="intake-mode-btn active" aria-pressed={true} disabled>
            AI Chat
          </button>
          <button type="button" className="intake-mode-btn" aria-pressed={false} disabled>
            Manual Form
          </button>
        </div>
      </header>

      <div className="ai-chat-container">
        <div className="ai-chat-messages" role="status" aria-live="polite">
          <div className="chat-bubble-row ai">
            <div className="chat-bubble ai">
              <div>
                Schedule your next appointment to start the guided Health Intake experience.
              </div>
              <div className="chat-bubble-meta">AI Chat preview</div>
            </div>
          </div>
          <div className="chat-bubble-row ai">
            <div className="chat-bubble ai">
              <div>
                Once an upcoming visit is available, this screen will show your appointment details,
                the guided intake conversation, and the save action from SCR-008.
              </div>
              <div className="chat-bubble-meta">Appointment required</div>
            </div>
          </div>
        </div>
      </div>

      <footer className="ai-intake-footer">
        <div style={{ marginLeft: 'auto', display: 'flex', gap: '0.75rem', flexWrap: 'wrap' }}>
          <Link to="/patient/appointments" className="intake-entry-link-secondary">
            View appointments
          </Link>
          <Link to="/patient/appointments/slots" className="ai-intake-submit-btn intake-entry-link-primary">
            Book appointment
          </Link>
        </div>
      </footer>
    </section>
  )
}
