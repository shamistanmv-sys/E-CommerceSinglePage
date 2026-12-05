const TOKEN_KEY = 'um.accessToken'
const EXPIRES_KEY = 'um.expiresAt'

/** Access token persistence. Expired tokens are treated as missing. */
export const tokenStorage = {
  get(): string | null {
    const token = localStorage.getItem(TOKEN_KEY)
    const expiresAt = localStorage.getItem(EXPIRES_KEY)
    if (!token || !expiresAt) return null
    if (new Date(expiresAt).getTime() <= Date.now()) {
      this.clear()
      return null
    }
    return token
  },

  getExpiresAt(): Date | null {
    const value = localStorage.getItem(EXPIRES_KEY)
    return value ? new Date(value) : null
  },

  set(token: string, expiresAt: string) {
    localStorage.setItem(TOKEN_KEY, token)
    localStorage.setItem(EXPIRES_KEY, expiresAt)
  },

  clear() {
    localStorage.removeItem(TOKEN_KEY)
    localStorage.removeItem(EXPIRES_KEY)
  },
}
