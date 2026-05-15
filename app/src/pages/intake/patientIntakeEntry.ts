import type { PatientAppointmentItem } from '../../types/patientAppointments'

function isEligibleForIntake(appointment: PatientAppointmentItem, nowMs: number): boolean {
  return (
    appointment.status.trim().toLowerCase() !== 'cancelled' &&
    Date.parse(appointment.slotEndDateTimeUtc) > nowMs
  )
}

export function resolveNextIntakeAppointmentId(
  appointments: PatientAppointmentItem[],
  nowMs = Date.now(),
): string | null {
  const nextAppointment = appointments
    .filter((appointment) => isEligibleForIntake(appointment, nowMs))
    .sort(
      (left, right) => Date.parse(left.slotStartDateTimeUtc) - Date.parse(right.slotStartDateTimeUtc),
    )[0]

  return nextAppointment?.appointmentId ?? null
}
