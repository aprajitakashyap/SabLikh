import { lazy, Suspense } from 'react'
import { Navigate, Route, Routes } from 'react-router-dom'

import { useAuth } from '@/providers/auth-provider'

const LoginPage = lazy(async () => ({
  default: (await import('@/pages/login-page')).LoginPage,
}))

const RegisterPage = lazy(async () => ({
  default: (await import('@/pages/register-page')).RegisterPage,
}))

const WorkspacePage = lazy(async () => ({
  default: (await import('@/pages/workspace-page')).WorkspacePage,
}))

function ProtectedRoute() {
  const { isAuthenticated, isBootstrapping } = useAuth()

  if (isBootstrapping) {
    return (
      <div className="flex min-h-screen items-center justify-center px-6">
        <div className="rounded-3xl border border-border/70 bg-card/80 px-6 py-4 text-sm text-muted-foreground shadow-lg backdrop-blur">
          SabLikh wake up. Checking cave door...
        </div>
      </div>
    )
  }

  return isAuthenticated ? <WorkspacePage /> : <Navigate to="/login" replace />
}

export default function App() {
  const { isAuthenticated } = useAuth()

  return (
    <Suspense
      fallback={
        <div className="flex min-h-screen items-center justify-center px-6">
          <div className="rounded-3xl border border-border/70 bg-card/80 px-6 py-4 text-sm text-muted-foreground shadow-lg backdrop-blur">
            Cave load...
          </div>
        </div>
      }
    >
      <Routes>
        <Route
          path="/login"
          element={isAuthenticated ? <Navigate to="/app" replace /> : <LoginPage />}
        />
        <Route
          path="/register"
          element={isAuthenticated ? <Navigate to="/app" replace /> : <RegisterPage />}
        />
        <Route path="/app" element={<ProtectedRoute />} />
        <Route
          path="*"
          element={<Navigate to={isAuthenticated ? '/app' : '/login'} replace />}
        />
      </Routes>
    </Suspense>
  )
}
