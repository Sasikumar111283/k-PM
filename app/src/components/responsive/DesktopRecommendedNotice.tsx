import './DesktopRecommendedNotice.css'

interface DesktopRecommendedNoticeProps {
  heading: string
  details: string
}

export default function DesktopRecommendedNotice({ heading, details }: DesktopRecommendedNoticeProps) {
  return (
    <div className="desktop-recommended-notice" role="status" aria-live="polite">
      <p>
        <strong>{heading}</strong> {details}
      </p>
    </div>
  )
}
