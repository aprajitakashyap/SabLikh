import axios, { AxiosError, type InternalAxiosRequestConfig } from 'axios'

const apiBaseUrl =
  (import.meta.env.VITE_API_BASE_URL as string | undefined) ?? 'http://localhost:5000'

export const apiClient = axios.create({
  baseURL: apiBaseUrl,
  withCredentials: true,
  headers: {
    'Content-Type': 'application/json',
  },
})

let getAccessToken = () => ''
let refreshAccessToken = async () => ''
let handleAuthFailure: () => void = () => {}

export function configureApiClient(config: {
  getToken: () => string
  refresh: () => Promise<string>
  onAuthFailure: () => void
}) {
  getAccessToken = config.getToken
  refreshAccessToken = config.refresh
  handleAuthFailure = config.onAuthFailure
}

type RetriableRequestConfig = InternalAxiosRequestConfig & { _retry?: boolean }

apiClient.interceptors.request.use((config) => {
  const token = getAccessToken()
  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  }

  return config
})

let refreshPromise: Promise<string> | null = null

apiClient.interceptors.response.use(
  (response) => response,
  async (error: AxiosError) => {
    const status = error.response?.status
    const request = error.config as RetriableRequestConfig | undefined

    if (!request || status !== 401 || request._retry || request.url?.includes('/api/v1/auth/')) {
      return Promise.reject(error)
    }

    request._retry = true

    try {
      refreshPromise ??= refreshAccessToken()
      const token = await refreshPromise
      request.headers = request.headers ?? {}
      request.headers.Authorization = `Bearer ${token}`
      return apiClient(request)
    } catch (refreshError) {
      handleAuthFailure()
      return Promise.reject(refreshError)
    } finally {
      refreshPromise = null
    }
  },
)
