import { useMemo, useState } from 'react'
import LateArrivalNoteModal from './LateArrivalNoteModal'
import styles from './MarkArrivedAction.module.css'
import type { UserRole } from '../../types/authSession'
import { canCurrentUserMarkArrived, isArrivedStatus } from '../../types/staffAppointments'

interface MarkArrivedActionProps {
  appointmentLabel: string
  appointmentStatus: string
  slotStartDateTimeUtc?: string | null
  currentUserRole: UserRole | null | undefined
  isSubmitting: boolean
  onSubmit: (lateArrivalNote?: string) => Promise<boolean>
  primaryLabel?: string
  arrivedLabel?: string
  submittingLabel?: string
  showHelperText?: boolean
}

function formatScheduledAt(value?: string | null): string {
  if (!value) {
    return 'time unavailable'
  }

  return new Date(value).toLocaleString([], {
    dateStyle: 'medium',
    timeStyle: 'short',
  })
}

export default function MarkArrivedAction({
  appointmentLabel,
  appointmentStatus,
  slotStartDateTimeUtc,
  currentUserRole,
  isSubmitting,
  onSubmit,
  primaryLabel,
  arrivedLabel,
  submittingLabel,
  showHelperText = true,
}: MarkArrivedActionProps) {
  const [isModalOpen, setIsModalOpen] = useState(false)
  const isRoleAllowed = canCurrentUserMarkArrived(currentUserRole)
  const isAlreadyArrived = isArrivedStatus(appointmentStatus)

  const isLateArrival = useMemo(() => {
    if (!slotStartDateTimeUtc) {
      return false
    }

    return Date.parse(slotStartDateTimeUtc) < Date.now()
  }, [slotStartDateTimeUtc])

  async function handlePrimaryAction(): Promise<void> {
    if (!isRoleAllowed || isSubmitting) {
      return
    }

    if (isAlreadyArrived) {
      await onSubmit(undefined)
      return
    }

    setIsModalOpen(true)
  }

  return (
    <div className={styles.wrapper}>
      <button
        type="button"
        className={isAlreadyArrived ? 'slot-button-secondary' : 'slot-button-primary'}
        onClick={() => void handlePrimaryAction()}
        disabled={!isRoleAllowed || isSubmitting}
        aria-disabled={!isRoleAllowed || isSubmitting}
      >
        {isSubmitting
          ? (submittingLabel ?? 'Updating...')
          : isAlreadyArrived
            ? (arrivedLabel ?? 'Already arrived')
            : (primaryLabel ?? 'Mark arrived')}
      </button>

      {showHelperText && !isRoleAllowed && (
        <p className={`${styles.helper} ${styles.helperBlocked}`}>
          Only staff can trigger the arrived action from this screen.
        </p>
      )}

      {showHelperText && isRoleAllowed && isLateArrival && !isAlreadyArrived && (
        <p className={`${styles.helper} ${styles.helperLate}`}>
          Scheduled time has passed. Add an optional note during confirmation if needed.
        </p>
      )}

      {showHelperText && isRoleAllowed && isAlreadyArrived && (
        <p className={styles.helper}>Selecting this again returns a safe no-op confirmation.</p>
      )}

      <LateArrivalNoteModal
        open={isModalOpen}
        appointmentLabel={appointmentLabel}
        scheduledAtLabel={formatScheduledAt(slotStartDateTimeUtc)}
        isLateArrival={isLateArrival}
        isSubmitting={isSubmitting}
        onConfirm={onSubmit}
        onDismiss={() => setIsModalOpen(false)}
      />
    </div>
  )
}