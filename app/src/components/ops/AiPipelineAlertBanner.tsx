/**
 * AI Pipeline Alert Banner
 * 
 * Persistent operational alert banner displayed when AI circuit breaker opens.
 * Never auto-dismisses; requires explicit acknowledgment or reset.
 * 
 * UXR-603 compliant: friendly fallback messaging, no raw error codes.
 */

import React, { useState } from "react";
import { acknowledgeAlert, resetCircuit } from "../../services/aiCircuitStatusApi";
import type { AiCircuitUIStatus } from "../../types/aiCircuitStatus";

interface AiPipelineAlertBannerProps {
  /** Derived circuit status from backend */
  uiStatus: AiCircuitUIStatus;

  /** Callback when alert state changes (acknowledged/reset) */
  onAlertStateChange?: () => Promise<void>;

  /** Optional CSS class for custom styling */
  className?: string;
}

export const AiPipelineAlertBanner: React.FC<AiPipelineAlertBannerProps> = ({
  uiStatus,
  onAlertStateChange,
  className = "",
}) => {
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  // Don't render if no alert data or alert not active
  if (!uiStatus.alertData || !uiStatus.showAlert) {
    return null;
  }

  const handleAcknowledge = async () => {
    setIsSubmitting(true);
    setErrorMessage(null);

    try {
      await acknowledgeAlert("Alert acknowledged by staff");
      await onAlertStateChange?.();
    } catch (error) {
      const message =
        error instanceof Error ? error.message : "Failed to acknowledge alert";
      setErrorMessage(message);
      console.error("Acknowledge error:", error);
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleReset = async () => {
    setIsSubmitting(true);
    setErrorMessage(null);

    try {
      await resetCircuit("Circuit manually reset by staff");
      await onAlertStateChange?.();
    } catch (error) {
      const message =
        error instanceof Error ? error.message : "Failed to reset circuit";
      setErrorMessage(message);
      console.error("Reset error:", error);
    } finally {
      setIsSubmitting(false);
    }
  };

  // Critical alert styling per designsystem.md
  const alertClassName =
    uiStatus.alertData.severity === "critical"
      ? "alert-critical"
      : "alert-info";

  return (
    <>
      {/* Main alert banner */}
      <div
        className={`ai-pipeline-alert-banner alert ${alertClassName} ${className}`}
        role="alert"
        aria-live="assertive"
        aria-atomic="true"
      >
        <div className="alert-icon">
          {uiStatus.alertData.severity === "critical" ? "â›”" : "â„¹"}
        </div>

        <div className="alert-content">
          <div className="alert-title">{uiStatus.alertData.title}</div>
          <div className="alert-message">{uiStatus.alertData.message}</div>

          {/* Additional info for open state */}
          {uiStatus.state === "Open" &&
            uiStatus.minutesUntilRecovery !== null &&
            uiStatus.minutesUntilRecovery > 0 && (
              <div className="alert-meta">
                Recovery probe eligible in ~{uiStatus.minutesUntilRecovery}{" "}
                minutes
              </div>
            )}

          {/* Error message from action failure */}
          {errorMessage && (
            <div className="alert-error-message">
              <span style={{ fontSize: "12px", opacity: 0.8 }}>
                âš ï¸ {errorMessage}
              </span>
            </div>
          )}
        </div>

        {/* Action buttons */}
        <div className="alert-actions">
          {uiStatus.state === "Open" && (
            <>
              <button
                onClick={handleAcknowledge}
                disabled={isSubmitting}
                className="btn btn-sm alert-action-acknowledge"
                title="Acknowledge alert and continue work"
                aria-label="Acknowledge alert"
              >
                {isSubmitting ? "Acknowledging..." : "Acknowledge"}
              </button>
              <button
                onClick={handleReset}
                disabled={isSubmitting}
                className="btn btn-sm btn-primary alert-action-reset"
                title="Manually reset circuit to attempt recovery"
                aria-label="Reset circuit"
              >
                {isSubmitting ? "Resetting..." : "Reset Circuit"}
              </button>
            </>
          )}
        </div>
      </div>

      {/* Styling */}
      <style>{`
        .ai-pipeline-alert-banner {
          display: flex;
          align-items: flex-start;
          gap: var(--space-4);
          padding: var(--space-4);
          border-radius: var(--radius-base);
          border-left: 4px solid;
          background: var(--color-critical-bg, var(--color-semantic-critical-bg));
          border-color: var(--color-critical, var(--color-semantic-critical));
          margin-bottom: var(--space-4);
        }

        .ai-pipeline-alert-banner.alert-info {
          background: var(--color-info-bg, var(--color-semantic-info-bg));
          border-color: var(--color-info, var(--color-semantic-info));
        }

        .ai-pipeline-alert-banner .alert-icon {
          font-size: 20px;
          flex-shrink: 0;
          margin-top: 2px;
        }

        .ai-pipeline-alert-banner .alert-content {
          flex: 1;
          min-width: 0;
        }

        .ai-pipeline-alert-banner .alert-title {
          font-size: 14px;
          font-weight: 600;
          color: var(--color-neutral-900, var(--color-neutral-900));
          margin-bottom: var(--space-1);
        }

        .ai-pipeline-alert-banner .alert-message {
          font-size: 14px;
          color: var(--color-neutral-700, var(--color-neutral-700));
          line-height: 1.5;
        }

        .ai-pipeline-alert-banner .alert-meta {
          font-size: 12px;
          color: var(--color-neutral-500, var(--color-neutral-500));
          margin-top: var(--space-2);
          font-style: italic;
        }

        .ai-pipeline-alert-banner .alert-error-message {
          margin-top: var(--space-2);
          padding: var(--space-2);
          background: rgba(0, 0, 0, 0.05);
          border-radius: 4px;
          color: var(--color-critical, var(--color-semantic-critical));
        }

        .ai-pipeline-alert-banner .alert-actions {
          display: flex;
          gap: var(--space-2);
          flex-shrink: 0;
          align-items: center;
        }

        .ai-pipeline-alert-banner .alert-action-acknowledge {
          background: var(--color-neutral-white, var(--color-neutral-white));
          color: var(--color-neutral-900, var(--color-neutral-900));
          border: 1px solid var(--color-neutral-300, var(--color-neutral-300));
          padding: 6px 12px;
          font-size: 12px;
          font-weight: 500;
          border-radius: var(--radius-sm, 4px);
          cursor: pointer;
          transition: all 150ms ease;
        }

        .ai-pipeline-alert-banner .alert-action-acknowledge:hover:not(:disabled) {
          background: var(--color-neutral-100, var(--color-neutral-100));
          border-color: var(--color-neutral-500, var(--color-neutral-500));
        }

        .ai-pipeline-alert-banner .alert-action-acknowledge:disabled,
        .ai-pipeline-alert-banner .alert-action-reset:disabled {
          opacity: 0.6;
          cursor: not-allowed;
        }

        .ai-pipeline-alert-banner .alert-action-reset {
          padding: 6px 12px;
          font-size: 12px;
          font-weight: 500;
          border-radius: var(--radius-sm, 4px);
          cursor: pointer;
          transition: all 150ms ease;
        }

        /* Responsive: stack on smaller screens */
        @media (max-width: 768px) {
          .ai-pipeline-alert-banner {
            flex-direction: column;
            align-items: stretch;
          }

          .ai-pipeline-alert-banner .alert-actions {
            flex-direction: column;
            width: 100%;
          }

          .ai-pipeline-alert-banner .alert-action-acknowledge,
          .ai-pipeline-alert-banner .alert-action-reset {
            width: 100%;
          }
        }
      `}</style>
    </>
  );
};

export default AiPipelineAlertBanner;

