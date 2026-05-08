import { useLocation } from 'react-router-dom'
import AppRouter from './router/AppRouter'
import './App.css'

export default function App() {
  const location = useLocation()
  const isPublicRoute =
    location.pathname === '/register' ||
    location.pathname === '/verify-email' ||
    location.pathname === '/login'

  return (
    <div className={isPublicRoute ? 'public-layout' : 'app-layout'}>
      {isPublicRoute && (
        <header className="public-header">
          <div className="public-logo">
            Patient<span>Access</span>
          </div>
        </header>
      )}

      <AppRouter />
    </div>
  )
}

