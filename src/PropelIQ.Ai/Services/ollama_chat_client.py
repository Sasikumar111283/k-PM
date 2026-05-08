from __future__ import annotations

import time
from collections import deque
from dataclasses import dataclass
from urllib.parse import urlparse

import httpx


class OllamaClientError(Exception):
    pass


class OllamaUnavailableError(OllamaClientError):
    pass


class OllamaTimeoutError(OllamaClientError):
    pass


@dataclass(slots=True)
class CircuitBreakerConfig:
    failure_threshold: int
    window_seconds: int
    open_seconds: int


class CircuitBreaker:
    def __init__(self, config: CircuitBreakerConfig) -> None:
        self._config = config
        self._failures: deque[float] = deque()
        self._opened_until: float = 0.0

    def can_execute(self) -> bool:
        return time.time() >= self._opened_until

    def record_success(self) -> None:
        self._failures.clear()

    def record_failure(self) -> None:
        now = time.time()
        self._failures.append(now)
        while self._failures and now - self._failures[0] > self._config.window_seconds:
            self._failures.popleft()
        if len(self._failures) >= self._config.failure_threshold:
            self._opened_until = now + self._config.open_seconds


class OllamaChatClient:
    def __init__(
        self,
        base_url: str,
        model_name: str,
        timeout_seconds: int,
        breaker_config: CircuitBreakerConfig,
    ) -> None:
        parsed = urlparse(base_url)
        if parsed.hostname not in {"localhost", "127.0.0.1"}:
            raise ValueError("Only local Ollama hosts are allowed")

        self._base_url = base_url.rstrip("/")
        self._model_name = model_name
        self._timeout_seconds = timeout_seconds
        self._breaker = CircuitBreaker(breaker_config)

    async def chat_structured(self, messages: list[dict[str, str]], schema: dict) -> tuple[dict, int]:
        if not self._breaker.can_execute():
            raise OllamaUnavailableError("Circuit breaker is open")

        payload = {
            "model": self._model_name,
            "messages": messages,
            "stream": False,
            "format": schema,
        }

        try:
            async with httpx.AsyncClient(timeout=self._timeout_seconds) as client:
                response = await client.post(f"{self._base_url}/api/chat", json=payload)
                response.raise_for_status()
                body = response.json()
        except httpx.TimeoutException as exc:
            self._breaker.record_failure()
            raise OllamaTimeoutError("Ollama timeout") from exc
        except httpx.HTTPError as exc:
            self._breaker.record_failure()
            raise OllamaUnavailableError("Ollama HTTP failure") from exc

        message = body.get("message", {})
        content = message.get("content")
        if not isinstance(content, (str, dict)):
            self._breaker.record_failure()
            raise OllamaClientError("Invalid Ollama response payload")

        usage_block = body.get("usage", {})
        prompt_tokens = int(usage_block.get("prompt_tokens", 0))

        if isinstance(content, str):
            import json

            parsed_content = json.loads(content)
        else:
            parsed_content = content

        self._breaker.record_success()
        return parsed_content, prompt_tokens
