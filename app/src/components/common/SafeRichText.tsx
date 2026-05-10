import { Fragment, type ReactNode } from 'react'
import { hasPotentialHtml, isSafeHref, sanitizeHtml } from '../../security/sanitizeHtml'

interface SafeRichTextProps {
  value: string
}

const INLINE_TAGS = new Set(['strong', 'em', 'u', 'code', 'a', 'br'])
const BLOCK_TAGS = new Set(['p', 'pre', 'ul', 'ol', 'li', 'blockquote'])

function renderNode(node: ChildNode, key: string): ReactNode {
  if (node.nodeType === Node.TEXT_NODE) {
    return node.textContent
  }

  if (node.nodeType !== Node.ELEMENT_NODE) {
    return null
  }

  const element = node as HTMLElement
  const tagName = element.tagName.toLowerCase()

  if (!INLINE_TAGS.has(tagName) && !BLOCK_TAGS.has(tagName)) {
    return <Fragment key={key}>{Array.from(element.childNodes).map((child, index) => renderNode(child, `${key}-${index}`))}</Fragment>
  }

  const children = Array.from(element.childNodes).map((child, index) => renderNode(child, `${key}-${index}`))

  if (tagName === 'a') {
    const href = element.getAttribute('href') ?? ''
    const safeHref = isSafeHref(href) ? href : undefined
    const target = element.getAttribute('target') === '_blank' ? '_blank' : undefined

    return (
      <a key={key} href={safeHref} target={target} rel={target ? 'noopener noreferrer' : undefined}>
        {children}
      </a>
    )
  }

  if (tagName === 'br') {
    return <br key={key} />
  }

  if (tagName === 'p') {
    return <p key={key}>{children}</p>
  }

  if (tagName === 'pre') {
    return <pre key={key}>{children}</pre>
  }

  if (tagName === 'ul') {
    return <ul key={key}>{children}</ul>
  }

  if (tagName === 'ol') {
    return <ol key={key}>{children}</ol>
  }

  if (tagName === 'li') {
    return <li key={key}>{children}</li>
  }

  if (tagName === 'blockquote') {
    return <blockquote key={key}>{children}</blockquote>
  }

  if (tagName === 'strong') {
    return <strong key={key}>{children}</strong>
  }

  if (tagName === 'em') {
    return <em key={key}>{children}</em>
  }

  if (tagName === 'u') {
    return <u key={key}>{children}</u>
  }

  if (tagName === 'code') {
    return <code key={key}>{children}</code>
  }

  return <Fragment key={key}>{children}</Fragment>
}

export default function SafeRichText({ value }: SafeRichTextProps) {
  if (!value) {
    return null
  }

  if (!hasPotentialHtml(value)) {
    return <>{value}</>
  }

  const sanitized = sanitizeHtml(value)

  if (typeof window === 'undefined') {
    return <>{sanitized}</>
  }

  const parser = new DOMParser()
  const doc = parser.parseFromString(sanitized, 'text/html')

  return <>{Array.from(doc.body.childNodes).map((node, index) => renderNode(node, `safe-rich-${index}`))}</>
}
