const STEPS = ['Select Type', 'Pick Slot', 'Insurance', 'Review', 'Confirm']

interface BookingStepIndicatorProps {
  currentStep: 1 | 2 | 3 | 4 | 5
}

export default function BookingStepIndicator({ currentStep }: BookingStepIndicatorProps) {
  return (
    <nav className="booking-step-indicator" aria-label="Booking progress">
      {STEPS.map((label, index) => {
        const stepNumber = index + 1
        const isActive = stepNumber === currentStep
        const isCompleted = stepNumber < currentStep

        return (
          <div key={label} className="booking-step">
            <div
              className={[
                'booking-step-circle',
                isActive ? 'booking-step-circle-active' : '',
                isCompleted ? 'booking-step-circle-completed' : '',
                !isActive && !isCompleted ? 'booking-step-circle-upcoming' : '',
              ]
                .filter(Boolean)
                .join(' ')}
              aria-current={isActive ? 'step' : undefined}
            >
              {isCompleted ? '✓' : stepNumber}
            </div>
            <span
              className={`booking-step-label${isActive ? ' booking-step-label-active' : ''}`}
            >
              {label}
            </span>
            {index < STEPS.length - 1 && (
              <div className={`booking-step-line${isCompleted ? ' booking-step-line-done' : ''}`} />
            )}
          </div>
        )
      })}
    </nav>
  )
}
