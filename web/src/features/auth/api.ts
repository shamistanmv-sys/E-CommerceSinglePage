import { apiClient } from '@/services/apiClient'
import type { AuthResponse, ChangePasswordRequest, CurrentUser, LoginRequest } from '@/types/api'

export const authApi = {
  login: (request: LoginRequest) => apiClient.post<AuthResponse>('/auth/login', request).then((r) => r.data),
  me: () => apiClient.get<CurrentUser>('/auth/me').then((r) => r.data),
  changePassword: (request: ChangePasswordRequest) => apiClient.post<void>('/auth/change-password', request),
}

export const ADMIN_ROLE = 'Admin'
