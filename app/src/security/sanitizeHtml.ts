import createDOMPurify from 'dompurify'

const ALLOWED_TAGS = [
  'p',
  'br',
  'strong',
  'em',
  'u',
  'code',
  'pre',
  'ul',
  'ol',
  'li',
  'blockquote',
  'a',
] as const

const ALLOWED_ATTR = ['href', 'title', 'target', 'rel'] as const

export function sanitizeHtml(input: string): string {
  if (!input) {
    return ''
  }

  if (typeof window === 'undefined') {
    return input
  }

  const purifier = createDOMPurify(window)

  return purifier.sanitize(input, {
    ALLOWED_TAGS: [...ALLOWED_TAGS],
    ALLOWED_ATTR: [...ALLOWED_ATTR],
    ALLOW_DATA_ATTR: false,
    FORBID_TAGS: ['script', 'style', 'iframe', 'object', 'embed', 'form', 'input', 'button'],
    FORBID_ATTR: ['style'],
  })
}

export function hasPotentialHtml(input: string): boolean {
  return /<[^>]+>/.test(input)
}

export function isSafeHref(href: string): boolean {
  const trimmed = href.trim().toLowerCase()
  return (
    trimmed.startsWith('/')
    || trimmed.startsWith('#')
    || trimmed.startsWith('http://')
    || trimmed.startsWith('https://')
    || trimmed.startsWith('mailto:')
    || trimmed.startsWith('tel:')
  )
}
