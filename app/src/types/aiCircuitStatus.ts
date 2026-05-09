/**
 * Circuit Breaker Status and Health Check
 * 
 * Contracts for retrieving and managing circuit breaker state from backend APIs.
 * Backend source: src/PropelIQ.Api/Modules/AiResilience/Models/AiCircuitStateDto.cs
 */

/**
 * Current circuit breaker state and operational alert metadata.
 */
export interface AiCircuitState {
  id: string;
  state: "Closed" | "Open" | "HalfOpen";
  consecutiveFailureCount: number;
  lastFailureAtUtc: string | null;
  openedAtUtc: string | null;
  lastTransitionAtUtc: string;
  transitionReason: string | null;
  isAlertActive: boolean;
  alertCreatedAtUtc: string | null;
  acknowledgedByUserId: string | null;
  acknowledgedAtUtc: string | null;
  acknowledgmentReason: string | null;
  minutesUntilHalfOpenEligible: number | null;
}

/**
 * Request payload for resetting circuit breaker state.
 */
export interface AiCircuitResetRequest {
  reason: string;
}

/**
 * Request payload for acknowledging an operational alert.
 */
export interface AiCircuitAcknowledgeRequest {
  reason: string;
}

/**
 * Derived circuit status for UI use.
 */
export interface AiCircuitUIStatus {
  /** True if circuit is open and blocking processing */
  isProcessingBlocked: boolean;
  
  /** True if alert is active and unacknowledged */
  showAlert: boolean;
  
  /** Human-readable status message */
  statusMessage: string;
  
  /** Current transition state */
  state: "Closed" | "Open" | "HalfOpen";
  
  /** Minutes until half-open probe is eligible (if open) */
  minutesUntilRecovery: number | null;
  
  /** Alert data for display */
  alertData: {
    severity: "critical" | "info";
    title: string;
    message: string;
    ctaLabel?: string;
    ctaAction?: () => Promise<void>;
    isAcknowledging?: boolean;
  } | null;
}
