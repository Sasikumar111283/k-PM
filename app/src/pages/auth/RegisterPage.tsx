import { useNavigate } from 'react-router-dom'
import RegistrationForm from '../../components/auth/RegistrationForm'
import '../../styles/accessibility.css'
import './auth.css'

export default function RegisterPage() {
  const navigate = useNavigate()

  function handleRegistrationComplete(email: string): void {
    const query = new URLSearchParams({ email })
    navigate(`/verify-email?${query.toString()}`)
  }

  return (
    <main className="public-page">
      <section className="auth-panel" aria-labelledby="register-title">
        <h1 id="register-title">Create your account</h1>
        <p className="auth-subtitle">
          Join the platform to book appointments and manage your health records.
        </p>
        <RegistrationForm onRegistrationComplete={handleRegistrationComplete} />
      </section>
    </main>
  )
}
