import {
  createContext,
  useContext,
  useEffect,
  useMemo,
  useState,
  type PropsWithChildren,
} from 'react'
import { toast } from 'sonner'

import { apiClient, configureApiClient } from '@/lib/http'
import type { AccessTokenResponse, RegisterResponse, User } from '@/lib/types'

type AuthContextValue = {
  user: User | null
  accessToken: string
  isAuthenticated: boolean
  isBootstrapping: boolean
  login: (email: string, password: string) => Promise<void>
  register: (email: string, password: string) => Promise<void>
  logout: () => Promise<void>
  refreshSession: () => Promise<string>
}

const AuthContext = createContext<AuthContextValue | null>(null)

export function AuthProvider({ children }: PropsWithChildren) {
  const [user, setUser] = useState<User | null>(null)
  const [accessToken, setAccessToken] = useState('')
  const [isBootstrapping, setIsBootstrapping] = useState(true)

  const applyAuthResponse = (response: AccessTokenResponse) => {
    setAccessToken(response.accessToken)
    setUser(response.user)
  }

  const clearAuthState = () => {
    setAccessToken('')
    setUser(null)
  }

  const refreshSession = async () => {
    const response = await apiClient.post<AccessTokenResponse>('/api/v1/auth/refresh')
    applyAuthResponse(response.data)
    return response.data.accessToken
  }

  useEffect(() => {
    configureApiClient({
      getToken: () => accessToken,
      refresh: refreshSession,
      onAuthFailure: clearAuthState,
    })
  }, [accessToken])

  useEffect(() => {
    let cancelled = false

    const bootstrap = async () => {
      try {
        const token = await refreshSession()
        if (!cancelled && token) {
          setIsBootstrapping(false)
        }
      } catch {
        if (!cancelled) {
          clearAuthState()
          setIsBootstrapping(false)
        }
      }
    }

    void bootstrap()

    return () => {
      cancelled = true
    }
  }, [])

  const value = useMemo<AuthContextValue>(
    () => ({
      user,
      accessToken,
      isAuthenticated: Boolean(accessToken && user),
      isBootstrapping,
      login: async (email: string, password: string) => {
        const response = await apiClient.post<AccessTokenResponse>('/api/v1/auth/login', {
          email,
          password,
        })
        applyAuthResponse(response.data)
      },
      register: async (email: string, password: string) => {
        await apiClient.post<RegisterResponse>('/api/v1/auth/register', { email, password })
        const response = await apiClient.post<AccessTokenResponse>('/api/v1/auth/login', {
          email,
          password,
        })
        applyAuthResponse(response.data)
        toast.success('SabLikh make new cave. You inside now.')
      },
      logout: async () => {
        try {
          await apiClient.post('/api/v1/auth/logout')
        } finally {
          clearAuthState()
        }
      },
      refreshSession,
    }),
    [accessToken, isBootstrapping, user],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth() {
  const context = useContext(AuthContext)

  if (!context) {
    throw new Error('useAuth must be used inside AuthProvider')
  }

  return context
}
