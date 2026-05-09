import type { WalkInPatientMatchResponse, WalkInLinkMode } from '../../types/walkInBooking'

interface WalkInPatientMatchPickerProps {
  linkMode: WalkInLinkMode
  onLinkModeChange: (mode: WalkInLinkMode) => void
  searchValue: string
  onSearchValueChange: (value: string) => void
  onSearch: () => void
  isSearching: boolean
  matches: WalkInPatientMatchResponse[]
  selectedPatientId: string | null
  onSelectPatient: (patientId: string) => void
  disabled?: boolean
}

export default function WalkInPatientMatchPicker({
  linkMode,
  onLinkModeChange,
  searchValue,
  onSearchValueChange,
  onSearch,
  isSearching,
  matches,
  selectedPatientId,
  onSelectPatient,
  disabled = false,
}: WalkInPatientMatchPickerProps) {
  return (
    <section className="walkin-card" aria-labelledby="walkin-link-mode-heading">
      <h2 id="walkin-link-mode-heading">Patient lookup</h2>
      <p className="walkin-card-subtitle">Choose whether to link an existing patient or create a new record.</p>

      <fieldset className="walkin-mode-fieldset" disabled={disabled}>
        <legend>Link mode</legend>
        <label className="walkin-radio-option" htmlFor="walkin-link-mode-create">
          <input
            id="walkin-link-mode-create"
            type="radio"
            name="walkin-link-mode"
            checked={linkMode === 'create-new'}
            onChange={() => onLinkModeChange('create-new')}
          />
          Create new patient profile from walk-in demographics
        </label>
        <label className="walkin-radio-option" htmlFor="walkin-link-mode-existing">
          <input
            id="walkin-link-mode-existing"
            type="radio"
            name="walkin-link-mode"
            checked={linkMode === 'link-existing'}
            onChange={() => onLinkModeChange('link-existing')}
          />
          Link to existing patient profile
        </label>
      </fieldset>

      {linkMode === 'link-existing' && (
        <div className="walkin-match-panel">
          <div className="walkin-inline-actions">
            <div className="walkin-form-group walkin-search-group">
              <label htmlFor="walkin-patient-search">Search patient by name or phone</label>
              <input
                id="walkin-patient-search"
                type="search"
                value={searchValue}
                onChange={(event) => onSearchValueChange(event.target.value)}
                placeholder="e.g. Sarah Johnson or 5551234567"
              />
            </div>
            <button
              type="button"
              className="slot-button-secondary"
              onClick={onSearch}
              disabled={isSearching || !searchValue.trim()}
            >
              {isSearching ? 'Searching...' : 'Search'}
            </button>
          </div>

          {matches.length === 0 ? (
            <p className="walkin-helper">No matches yet. Search to view suggestions.</p>
          ) : (
            <ul className="walkin-match-list" role="listbox" aria-label="Suggested patient matches">
              {matches.map((match) => (
                <li key={match.patientId}>
                  <label className="walkin-match-item" htmlFor={`walkin-match-${match.patientId}`}>
                    <input
                      id={`walkin-match-${match.patientId}`}
                      type="radio"
                      name="walkin-selected-patient"
                      checked={selectedPatientId === match.patientId}
                      onChange={() => onSelectPatient(match.patientId)}
                    />
                    <span>
                      <strong>{match.fullName}</strong>
                      <span>{match.phoneNumber ?? 'No phone'}{match.email ? ` | ${match.email}` : ''}</span>
                    </span>
                  </label>
                </li>
              ))}
            </ul>
          )}
        </div>
      )}
    </section>
  )
}
