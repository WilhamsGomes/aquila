import { useQueryClient } from '@tanstack/react-query'
import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { api, onUnauthorized, sessionStore, setAccessToken } from '@/lib/api'
import type { AuthResult } from '@/types/api'
import { AuthContext, type AuthState } from './context'

function loadSession(): AuthResult | null {
  const session = sessionStore.read<AuthResult>()
  if (!session || new Date(session.expiresAt).getTime() <= Date.now()) {
    sessionStore.clear()
    return null
  }
  setAccessToken(session.accessToken)
  return session
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient()
  const [session, setSession] = useState<AuthResult | null>(loadSession)
  const [expired, setExpired] = useState(false)

  const logout = useCallback(
    (reason?: 'expired') => {
      sessionStore.clear()
      setAccessToken(null)
      setSession(null)
      setExpired(reason === 'expired')
      queryClient.clear()
    },
    [queryClient],
  )

  useEffect(() => {
    onUnauthorized(() => logout('expired'))
  }, [logout])

  useEffect(() => {
    if (!session) return
    const remaining = new Date(session.expiresAt).getTime() - Date.now()
    const timer = window.setTimeout(() => logout('expired'), Math.max(remaining, 0))
    return () => window.clearTimeout(timer)
  }, [session, logout])

  const login = useCallback(async (email: string, password: string) => {
    const result = await api<AuthResult>('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify({ email, password }),
    })
    sessionStore.write(result)
    setAccessToken(result.accessToken)
    setExpired(false)
    setSession(result)
    return result
  }, [])

  const value = useMemo<AuthState>(
    () => ({ user: session?.user ?? null, expired, login, logout: () => logout() }),
    [session, expired, login, logout],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
