import { useSystemHealth } from '../../../state/systemHealthStore'
import './AiAvailabilityBanner.css'

export default function AiAvailabilityBanner() {
  const { showAiUnavailableBanner, aiDetail } = useSystemHealth()

  if (!showAiUnavailableBanner) {
    return null
  }

  return (
    <div className="ai-availability-banner" role="status" aria-live="polite">
      <p>
        <strong>AI features temporarily unavailable.</strong> Manual intake, booking, and queue workflows remain available.
      </p>
      {aiDetail && <p className="ai-availability-banner-detail">{aiDetail}</p>}
    </div>
  )
}
