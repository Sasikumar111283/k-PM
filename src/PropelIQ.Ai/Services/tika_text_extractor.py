from __future__ import annotations

from dataclasses import dataclass


class TikaExtractionError(Exception):
    def __init__(self, message: str, retryable: bool = True) -> None:
        super().__init__(message)
        self.retryable = retryable


@dataclass(slots=True)
class TikaExtractorConfig:
    server_endpoint: str
    timeout_seconds: int
    min_usable_text_length: int


class TikaTextExtractor:
    def __init__(self, config: TikaExtractorConfig) -> None:
        self._config = config

    def extract_text(self, pdf_bytes: bytes) -> str:
        if not pdf_bytes:
            return ""

        try:
            from tika import parser
        except Exception as exc:
            raise TikaExtractionError(
                "Apache Tika dependency is unavailable",
                retryable=True,
            ) from exc

        try:
            parsed = parser.from_buffer(
                pdf_bytes,
                service="text",
                serverEndpoint=self._config.server_endpoint,
                requestOptions={"timeout": self._config.timeout_seconds},
            )
        except Exception as exc:
            raise TikaExtractionError(
                "Apache Tika extraction failed",
                retryable=True,
            ) from exc

        if not isinstance(parsed, dict):
            raise TikaExtractionError("Apache Tika returned an invalid payload", retryable=True)

        content = parsed.get("content")
        if not isinstance(content, str):
            return ""

        normalized = " ".join(content.split())
        if len(normalized) < self._config.min_usable_text_length:
            return ""

        return normalized
