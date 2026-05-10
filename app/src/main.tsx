import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router-dom'
import '@fontsource-variable/inter/wght.css'
import { AuthSessionProvider } from './context/AuthSessionContext'
import { BookingProvider } from './context/BookingContext'
import { NotificationProvider } from './context/NotificationContext'
import { StaffQueueProvider } from './context/StaffQueueContext'
import './index.css'
import App from './App.tsx'

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <BrowserRouter>
      <AuthSessionProvider>
        <BookingProvider>
          <StaffQueueProvider>
            <NotificationProvider>
              <App />
            </NotificationProvider>
          </StaffQueueProvider>
        </BookingProvider>
      </AuthSessionProvider>
    </BrowserRouter>
  </StrictMode>,
)
