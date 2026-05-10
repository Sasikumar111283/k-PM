/* @vitest-environment jsdom */

import { describe, expect, it } from 'vitest'
import { sanitizeHtml } from './sanitizeHtml'

describe('sanitizeHtml', () => {
  it('removes script tags and event handlers', () => {
    const dirty = '<img src=x onerror=alert(1)><script>alert(2)</script><p onclick="x()">safe</p>'
    const clean = sanitizeHtml(dirty)

    expect(clean).not.toContain('<script')
    expect(clean).not.toContain('onerror')
    expect(clean).not.toContain('onclick')
    expect(clean).toContain('<p>safe</p>')
  })

  it('strips javascript protocol from links', () => {
    const dirty = '<a href="javascript:alert(1)">click</a>'
    const clean = sanitizeHtml(dirty)

    expect(clean).toContain('<a>click</a>')
    expect(clean).not.toContain('javascript:')
  })

  it('preserves allowed formatting tags', () => {
    const dirty = '<p><strong>Bold</strong> and <em>emphasis</em> with <code>code</code></p>'
    const clean = sanitizeHtml(dirty)

    expect(clean).toContain('<strong>Bold</strong>')
    expect(clean).toContain('<em>emphasis</em>')
    expect(clean).toContain('<code>code</code>')
  })
})
