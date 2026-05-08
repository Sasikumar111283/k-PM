interface UserSearchPanelProps {
  query: string
  isSearching: boolean
  onQueryChange: (value: string) => void
  onSubmit: () => void
  onCreateUser: () => void
}

export default function UserSearchPanel({
  query,
  isSearching,
  onQueryChange,
  onSubmit,
  onCreateUser,
}: UserSearchPanelProps) {
  return (
    <div className="admin-search-panel">
      <form
        className="admin-search-form"
        role="search"
        onSubmit={(event) => {
          event.preventDefault()
          onSubmit()
        }}
      >
        <label htmlFor="admin-user-search" className="admin-search-label">
          Search users
        </label>
        <div className="admin-search-input-wrap">
          <span className="admin-search-icon" aria-hidden="true">
            🔍
          </span>
          <input
            id="admin-user-search"
            type="search"
            className="admin-search-input"
            placeholder="Search by name or email"
            value={query}
            onChange={(event) => onQueryChange(event.target.value)}
          />
        </div>
        <button type="submit" className="admin-button-secondary" disabled={isSearching}>
          {isSearching ? 'Searching...' : 'Search'}
        </button>
      </form>

      <button type="button" className="admin-button-primary" onClick={onCreateUser}>
        + Add User
      </button>
    </div>
  )
}
