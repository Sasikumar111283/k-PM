from __future__ import annotations

from dataclasses import dataclass


class OcrExtractionError(Exception):
    def __init__(self, message: str, retryable: bool = True) -> None:
        super().__init__(message)
        self.retryable = retryable


@dataclass(slots=True)
class OcrConfig:
    max_pages: int
    timeout_seconds: int
    min_usable_text_length: int


class TesseractOcrService:
    def __init__(self, config: OcrConfig) -> None:
        self._config = config

    def extract_text(self, pdf_bytes: bytes) -> str:
        if not pdf_bytes:
            return ""

        try:
            from pdf2image import convert_from_bytes
            import pytesseract
        except Exception as exc:
            raise OcrExtractionError(
                "OCR dependencies are unavailable",
                retryable=True,
            ) from exc

        try:
            pages = convert_from_bytes(pdf_bytes, fmt="png", thread_count=1)
        except Exception as exc:
            raise OcrExtractionError("Failed to render PDF for OCR", retryable=True) from exc

        text_chunks: list[str] = []
        for page in pages[: self._config.max_pages]:
            try:
                text_chunks.append(
                    pytesseract.image_to_string(page, timeout=self._config.timeout_seconds)
                )
            except Exception as exc:
                raise OcrExtractionError("Tesseract OCR failed", retryable=True) from exc

        normalized = " ".join("\n".join(text_chunks).split())
        if len(normalized) < self._config.min_usable_text_length:
            return ""

        return normalized
