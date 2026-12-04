import { request } from './request'

export const register = (credentials) => request('/auth/register', { method: 'POST', body: credentials })
export const login = (credentials) => request('/auth/login', { method: 'POST', body: credentials })
export const logout = () => request('/auth/logout', { method: 'POST', body: {} })

export async function getSession(signal) {
  try {
    return await request('/auth/me', { signal })
  } catch (error) {
    if (error.status === 401) return null
    throw error
  }
}
