import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router-dom'
import { AuthSessionProvider } from './context/AuthSessionContext'
import { BookingProvider } from './context/BookingContext'
import { NotificationProvider } from './context/NotificationContext'
import './index.css'
import App from './App.tsx'

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <BrowserRouter>
      <AuthSessionProvider>
        <BookingProvider>
          <NotificationProvider>
            <App />
          </NotificationProvider>
        </BookingProvider>
      </AuthSessionProvider>
    </BrowserRouter>
  </StrictMode>,
)
