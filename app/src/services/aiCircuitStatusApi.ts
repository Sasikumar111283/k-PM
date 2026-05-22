/**
 * AI Circuit Breaker Status API Client
 * 
 * Provides methods to fetch circuit state, acknowledge alerts, and reset breaker.
 * Maps backend responses to UI-friendly contracts.
 */

import { apiRequest } from "./httpClient";
import type {
  AiCircuitState,
  AiCircuitResetRequest,
  AiCircuitAcknowledgeRequest,
  AiCircuitUIStatus,
} from "../types/aiCircuitStatus";

const API_BASE = "/api/v1/staff";

/**
 * Fetch current circuit breaker state and alert status.
 */
export async function getCircuitState(): Promise<AiCircuitState> {
  try {
    const response = await apiRequest<AiCircuitState>(
      `${API_BASE}/ai/circuit-breaker/state`,
      { method: "GET" }
    );
    return response;
  } catch (error) {
    console.error("Failed to fetch circuit state:", error);
    // Graceful fallback: assume circuit is closed if unreachable
    return {
      id: "",
      state: "Closed",
      consecutiveFailureCount: 0,
      lastFailureAtUtc: null,
      openedAtUtc: null,
      lastTransitionAtUtc: new Date().toISOString(),
      transitionReason: null,
      isAlertActive: false,
      alertCreatedAtUtc: null,
      acknowledgedByUserId: null,
      acknowledgedAtUtc: null,
      acknowledgmentReason: null,
      minutesUntilHalfOpenEligible: null,
    };
  }
}

/**
 * Acknowledge circuit alert without resetting the breaker.
 * Marks alert as acknowledged but circuit remains in current state.
 */
export async function acknowledgeAlert(
  reason: string
): Promise<AiCircuitState> {
  const payload: AiCircuitAcknowledgeRequest = { reason };
  return apiRequest<AiCircuitState>(
    `${API_BASE}/ai/circuit-breaker/acknowledge-alert`,
    {
      method: "POST",
      body: payload,
    }
  );
}

/**
 * Manually reset circuit breaker to Closed state.
 * Operational intervention endpoint for staff to recover from circuit open.
 */
export async function resetCircuit(reason: string): Promise<AiCircuitState> {
  const payload: AiCircuitResetRequest = { reason };
  return apiRequest<AiCircuitState>(
    `${API_BASE}/ai/circuit-breaker/reset`,
    {
      method: "POST",
      body: payload,
    }
  );
}

/**
 * Derive UI-friendly status from circuit state.
 * Handles all transitions: Closed → Open → HalfOpen → Closed.
 */
export function deriveUIStatus(state: AiCircuitState): AiCircuitUIStatus {
  const isProcessingBlocked = state.state === "Open";
  const showAlert = state.isAlertActive;

  // Determine user-friendly message based on circuit state
  let statusMessage = "AI Pipeline Active";
  let alertData: AiCircuitUIStatus["alertData"] = null;

  if (state.state === "Open") {
    statusMessage = "AI Pipeline Unavailable — Manual Coding Active";
    if (showAlert) {
      alertData = {
        severity: "critical",
        title: "AI Pipeline Unavailable",
        message:
          "The AI clinical pipeline is currently unavailable. Manual coding mode is active. All documents are retained in the queue and will process when the system recovers.",
        ctaLabel: "Acknowledge",
        isAcknowledging: false,
      };
    }
  } else if (state.state === "HalfOpen") {
    statusMessage = "AI Pipeline Recovering — Testing Recovery";
    alertData = {
      severity: "info",
      title: "AI Pipeline Recovering",
      message:
        "The system is testing recovery. Document processing is paused. Processing will resume once recovery is confirmed.",
    };
  } else if (state.state === "Closed") {
    statusMessage = "AI Pipeline Active";
  }

  return {
    isProcessingBlocked,
    showAlert,
    statusMessage,
    state: state.state,
    minutesUntilRecovery: state.minutesUntilHalfOpenEligible,
    alertData,
  };
}

/**
 * Poll circuit state at regular intervals for real-time updates.
 * Useful for detecting circuit transitions in the UI.
 */
export async function startCircuitStatePolling(
  interval: number = 30000, // 30 seconds default
  onStateChange?: (newState: AiCircuitState) => void
): Promise<() => void> {
  let lastState: AiCircuitState | null = null;
  let isPolling = true;

  const poll = async () => {
    if (!isPolling) return;

    try {
      const currentState = await getCircuitState();

      // Notify only on actual changes
      if (
        lastState === null ||
        lastState.state !== currentState.state ||
        lastState.isAlertActive !== currentState.isAlertActive
      ) {
        onStateChange?.(currentState);
      }

      lastState = currentState;
    } catch (error) {
      console.error("Polling error:", error);
    }

    if (isPolling) {
      setTimeout(poll, interval);
    }
  };

  // Start polling immediately
  poll();

  // Return cleanup function to stop polling
  return () => {
    isPolling = false;
  };
}
