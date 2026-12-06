import axios, { AxiosError } from 'axios'
import i18n from '@/i18n'
import type { ProblemDetails } from '@/types/api'
import { tokenStorage } from './tokenStorage'

/** Fired when the API rejects the stored token; AuthContext listens and signs the user out. */
export const UNAUTHORIZED_EVENT = 'auth:unauthorized'

export const apiClient = axios.create({
  baseURL: '/api',
  headers: { Accept: 'application/json' },
  // Arrays/undefined are skipped; booleans and numbers are sent as-is.
  paramsSerializer: { indexes: null },
})

apiClient.interceptors.request.use((config) => {
  const token = tokenStorage.get()
  if (token) config.headers.Authorization = `Bearer ${token}`
  // The API answers (error messages) in the language the user selected.
  config.headers['Accept-Language'] = i18n.resolvedLanguage ?? i18n.language
  return config
})

apiClient.interceptors.response.use(
  (response) => response,
  (error: AxiosError) => {
    const isLogin = error.config?.url?.includes('/auth/login')
    if (error.response?.status === 401 && !isLogin && tokenStorage.get()) {
      tokenStorage.clear()
      window.dispatchEvent(new Event(UNAUTHORIZED_EVENT))
    }
    return Promise.reject(error)
  },
)

function getProblem(error: unknown): ProblemDetails | undefined {
  if (error instanceof AxiosError && error.response?.data && typeof error.response.data === 'object') {
    return error.response.data as ProblemDetails
  }
  return undefined
}

export function getErrorStatus(error: unknown): number | undefined {
  return error instanceof AxiosError ? error.response?.status : undefined
}

/** A user-facing message for any API error (the backend already answers in the Accept-Language language). */
export function getErrorMessage(error: unknown, fallback?: string): string {
  if (error instanceof AxiosError && !error.response) {
    return i18n.t('errors.network')
  }

  const problem = getProblem(error)
  if (problem?.errors) {
    const first = Object.values(problem.errors).flat()[0]
    if (first) return first
  }
  return problem?.detail ?? problem?.title ?? fallback ?? i18n.t('errors.generic')
}

/** Field errors from a 400 ValidationProblemDetails response, keyed by camelCase property name. */
export function getFieldErrors(error: unknown): Record<string, string> {
  const errors = getProblem(error)?.errors ?? {}
  return Object.fromEntries(
    Object.entries(errors)
      .filter(([, messages]) => messages.length > 0)
      .map(([field, messages]) => [field, messages[0]]),
  )
}
