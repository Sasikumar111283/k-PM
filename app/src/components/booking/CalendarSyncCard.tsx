import type {
  CalendarAuthorizationCallbackState,
  CalendarConnectionState,
  CalendarProvider,
} from '../../types/calendarSync'

interface CalendarSyncCardProps {
  connections: CalendarConnectionState[]
  isLoading: boolean
  isAuthorizing: boolean
  launchError: string | null
  callbackState: CalendarAuthorizationCallbackState
  onConnect: (provider: CalendarProvider) => void
  onDismissLaunchError: () => void
}

function toProviderLabel(provider: CalendarProvider): string {
  return provider === 'Google' ? 'Google Calendar' : 'Outlook Calendar'
}

export default function CalendarSyncCard({
  connections,
  isLoading,
  isAuthorizing,
  launchError,
  callbackState,
  onConnect,
  onDismissLaunchError,
}: CalendarSyncCardProps) {
  const providers: CalendarProvider[] = ['Google', 'Microsoft']

  return (
    <section className="insurance-result-card" aria-labelledby="calendar-sync-title">
      <div className="insurance-result-row">
        <h2 id="calendar-sync-title">Add to your calendar</h2>
      </div>
      <p className="insurance-disclaimer">
        Connect Google Calendar or Outlook to keep this booking in your personal schedule.
      </p>

      {isLoading && (
        <div className="calendar-sync-skeleton" aria-busy="true" aria-live="polite">
          Loading calendar connection status...
        </div>
      )}

      {!isLoading && (
        <ul className="calendar-sync-provider-list" aria-live="polite">
          {providers.map((provider) => {
            const connection = connections.find((item) => item.provider === provider)
            const isConnected = Boolean(connection?.isAuthorized && !connection?.isRevoked)
            const label = toProviderLabel(provider)

            return (
              <li key={provider} className="calendar-sync-provider-row">
                <div>
                  <p className="calendar-sync-provider-name">{label}</p>
                  <p className="calendar-sync-provider-status">
                    {isConnected ? 'Connected' : 'Not connected'}
                  </p>
                </div>

                <button
                  type="button"
                  className="slot-button-secondary"
                  disabled={isAuthorizing}
                  onClick={() => onConnect(provider)}
                >
                  {isConnected ? 'Reconnect' : 'Connect'}
                </button>
              </li>
            )
          })}
        </ul>
      )}

      {callbackState.code === 'CALENDAR_AUTHORIZED' && callbackState.provider && (
        <div className="slot-banner slot-banner-success" role="status" aria-live="polite">
          {toProviderLabel(callbackState.provider)} linked successfully.
        </div>
      )}

      {launchError && (
        <div className="slot-banner slot-banner-info slot-banner-action" role="status" aria-live="polite">
          <p>{launchError}</p>
          <div className="slot-banner-actions">
            <button type="button" className="slot-button-ghost" onClick={onDismissLaunchError}>
              Dismiss
            </button>
          </div>
        </div>
      )}
    </section>
  )
}
