import type { WalkInPatientMatchResponse } from '../../types/walkInBooking'

interface WalkInPatientMatchPickerProps {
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
  searchValue,
  onSearchValueChange,
  onSearch,
  isSearching,
  matches,
  selectedPatientId,
  onSelectPatient,
  disabled = false,
}: WalkInPatientMatchPickerProps) {
  const selectedMatch = matches.find((match) => match.patientId === selectedPatientId) ?? null

  return (
    <section className="walkin-card" aria-labelledby="walkin-link-mode-heading">
      <h2 id="walkin-link-mode-heading">Patient lookup</h2>
      <p className="walkin-card-subtitle">Search existing patient. Leave blank to create a new patient record.</p>

      <div className="walkin-inline-actions">
        <div className="walkin-form-group walkin-search-group">
          <label htmlFor="walkin-patient-search">Search existing patient</label>
          <input
            id="walkin-patient-search"
            type="search"
            value={searchValue}
            onChange={(event) => onSearchValueChange(event.target.value)}
            placeholder="Name, DOB, or Patient ID…"
            disabled={disabled}
          />
          <p className="walkin-helper">Leave blank to create a new patient record.</p>
        </div>

        <button
          type="button"
          className="slot-button-secondary"
          onClick={onSearch}
          disabled={disabled || isSearching || !searchValue.trim()}
        >
          {isSearching ? 'Searching...' : 'Search existing patient'}
        </button>
      </div>

      {selectedMatch && (
        <div className="walkin-match-highlight" role="status" aria-live="polite">
          <div className="walkin-match-highlight-row">
            <div>
              <div className="walkin-match-name">{selectedMatch.fullName}</div>
              <div className="walkin-match-meta">
                {selectedMatch.patientId}
                {' · '}
                {selectedMatch.phoneNumber ?? 'No phone'}
                {selectedMatch.email ? ` · ${selectedMatch.email}` : ''}
              </div>
            </div>
            <span className="walkin-match-badge">Found</span>
          </div>
        </div>
      )}

      {matches.length > 0 && (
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
                  <span>
                    {match.phoneNumber ?? 'No phone'}{match.email ? ` | ${match.email}` : ''}
                  </span>
                </span>
              </label>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}
