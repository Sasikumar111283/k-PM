interface WaitlistCalloutProps {
  onJoinWaitlist: () => void
}

export default function WaitlistCallout({ onJoinWaitlist }: WaitlistCalloutProps) {
  return (
    <div className="slot-empty-state" role="status" aria-live="polite">
      <h3>No slots available in this date range</h3>
      <p>
        You can still secure priority access when new appointments open by joining the waitlist.
      </p>
      <p className="slot-helper-text">
        If multiple patients are notified for the same opening, booking is still first-come-first-served.
      </p>
      <button type="button" className="slot-button-secondary" onClick={onJoinWaitlist}>
        Join waitlist
      </button>
    </div>
  )
}
