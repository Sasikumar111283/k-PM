/**
 * Manual Coding Required Card
 * 
 * Fallback-mode CTA component displayed on SCR-017 (Patient 360Â°) and
 * code verification screens when AI circuit is open.
 * 
 * Indicates that manual code entry is required and AI assistance is unavailable.
 */

import React from "react";

interface ManualCodingRequiredCardProps {
  /** Call when user clicks "Use Manual Coding" CTA */
  onUseManuallyCodingClick?: () => void;

  /** Optional CSS class for custom styling */
  className?: string;

  /** Whether to show in compact mode (for inline placement) */
  compact?: boolean;
}

export const ManualCodingRequiredCard: React.FC<
  ManualCodingRequiredCardProps
> = ({ onUseManuallyCodingClick, className = "", compact = false }) => {
  return (
    <>
      {compact ? (
        // Compact inline variant for embedding in existing pages
        <div
          className={`manual-coding-card compact ${className}`}
          role="complementary"
          aria-label="Manual coding required notification"
        >
          <div className="card-badge">
            <span className="badge-icon">ðŸ”¨</span>
            <span className="badge-text">Manual Coding Required</span>
          </div>
          <p className="card-description">
            AI code suggestions are temporarily unavailable. You can continue
            with manual code entry.
          </p>
          {onUseManuallyCodingClick && (
            <button
              onClick={onUseManuallyCodingClick}
              className="btn btn-sm btn-secondary"
              title="Switch to manual code entry form"
              aria-label="Use manual coding"
            >
              Use Manual Entry
            </button>
          )}
        </div>
      ) : (
        // Full card variant for standalone display
        <div
          className={`manual-coding-card ${className}`}
          role="complementary"
          aria-label="Manual coding required notification"
        >
          <div className="card-header">
            <span className="header-icon">ðŸ”¨</span>
            <h3 className="header-title">Manual Coding Required</h3>
          </div>

          <div className="card-body">
            <p className="card-description">
              The AI code suggestion system is temporarily unavailable due to
              system maintenance. You can continue by entering codes manually.
            </p>

            <div className="info-list">
              <div className="info-item">
                <span className="info-icon">âœ“</span>
                <span className="info-text">All documents are safely queued</span>
              </div>
              <div className="info-item">
                <span className="info-icon">âœ“</span>
                <span className="info-text">Manual entry is fully supported</span>
              </div>
              <div className="info-item">
                <span className="info-icon">âœ“</span>
                <span className="info-text">System will resume automatically</span>
              </div>
            </div>
          </div>

          <div className="card-footer">
            {onUseManuallyCodingClick && (
              <button
                onClick={onUseManuallyCodingClick}
                className="btn btn-primary"
                title="Switch to manual code entry"
                aria-label="Use manual coding"
              >
                Use Manual Code Entry
              </button>
            )}
          </div>
        </div>
      )}

      <style>{`
        .manual-coding-card {
          background: var(--color-info-bg, var(--color-semantic-info-bg));
          border: 1px solid var(--color-info, var(--color-semantic-info));
          border-radius: var(--radius-base, 8px);
          padding: var(--space-4);
          margin-bottom: var(--space-4);
        }

        .manual-coding-card.compact {
          padding: var(--space-3);
          display: flex;
          align-items: center;
          gap: var(--space-3);
          flex-wrap: wrap;
        }

        .manual-coding-card .card-header {
          display: flex;
          align-items: center;
          gap: var(--space-2);
          margin-bottom: var(--space-4);
        }

        .manual-coding-card .header-icon {
          font-size: 24px;
        }

        .manual-coding-card .header-title {
          font-size: 16px;
          font-weight: 600;
          color: var(--color-neutral-900, var(--color-neutral-900));
          margin: 0;
        }

        .manual-coding-card .card-badge {
          display: flex;
          align-items: center;
          gap: var(--space-2);
          margin-bottom: var(--space-2);
        }

        .manual-coding-card .badge-icon {
          font-size: 18px;
        }

        .manual-coding-card .badge-text {
          font-size: 13px;
          font-weight: 600;
          color: var(--color-info, var(--color-semantic-info));
        }

        .manual-coding-card .card-body {
          margin-bottom: var(--space-4);
        }

        .manual-coding-card .card-description {
          font-size: 14px;
          color: var(--color-neutral-700, var(--color-neutral-700));
          line-height: 1.5;
          margin: 0 0 var(--space-3) 0;
        }

        .manual-coding-card .info-list {
          display: flex;
          flex-direction: column;
          gap: var(--space-2);
        }

        .manual-coding-card .info-item {
          display: flex;
          align-items: center;
          gap: var(--space-2);
          font-size: 13px;
          color: var(--color-neutral-700, var(--color-neutral-700));
        }

        .manual-coding-card .info-icon {
          font-size: 14px;
          color: var(--color-semantic-success, var(--color-semantic-success));
          flex-shrink: 0;
        }

        .manual-coding-card .card-footer {
          display: flex;
          gap: var(--space-2);
        }

        .manual-coding-card .btn {
          flex: 1;
        }

        .manual-coding-card.compact .btn {
          flex: 0 1 auto;
          white-space: nowrap;
        }

        /* Responsive adjustments */
        @media (max-width: 768px) {
          .manual-coding-card {
            padding: var(--space-3);
          }

          .manual-coding-card.compact {
            flex-direction: column;
            align-items: stretch;
          }

          .manual-coding-card.compact .card-badge {
            width: 100%;
          }

          .manual-coding-card .card-footer {
            flex-direction: column;
          }

          .manual-coding-card .btn {
            width: 100%;
          }
        }
      `}</style>
    </>
  );
};

export default ManualCodingRequiredCard;

