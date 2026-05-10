import { useEffect, useRef } from 'react'
import SafeRichText from '../common/SafeRichText'
import type { ChatMessage } from '../../types/conversationalIntake'

interface AiChatThreadProps {
  messages: ChatMessage[]
  isTyping: boolean
}

function formatTime(date: Date): string {
  return date.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })
}

/**
 * Renders the scrollable chat message list with AI/patient bubbles.
 * The outer `role="log"` with `aria-live="polite"` announces new messages
 * to screen readers without interrupting ongoing speech (UXR-204).
 */
export default function AiChatThread({ messages, isTyping }: AiChatThreadProps) {
  const bottomRef = useRef<HTMLDivElement>(null)

  // Auto-scroll to newest message whenever the thread grows or typing starts
  useEffect(() => {
    bottomRef.current?.scrollIntoView({ behavior: 'smooth' })
  }, [messages.length, isTyping])

  return (
    <div
      className="ai-chat-messages"
      role="log"
      aria-label="Intake conversation"
      aria-live="polite"
      aria-atomic="false"
    >
      {messages.map((msg) => (
        <div key={msg.id} className={`chat-bubble-row ${msg.role}`}>
          <div className={`chat-bubble ${msg.role}`} aria-label={msg.role === 'ai' ? 'AI message' : 'Your message'}>
            <div>
              <SafeRichText value={msg.text} />
            </div>
            <div className="chat-bubble-meta">
              {msg.role === 'ai' && (
                <>
                  <span className="ai-badge">🤖 AI Assisted</span>
                  {' · '}
                </>
              )}
              <span>{formatTime(msg.timestamp)}</span>
            </div>
          </div>
        </div>
      ))}

      {/* Typing indicator — visible within 1 second of message send (UXR-503, AC-1) */}
      {isTyping && (
        <div className="typing-indicator" role="status" aria-label="AI is responding">
          <div className="typing-dot" />
          <div className="typing-dot" />
          <div className="typing-dot" />
        </div>
      )}

      {/* Sentinel for scroll-to-bottom */}
      <div ref={bottomRef} aria-hidden="true" />
    </div>
  )
}
