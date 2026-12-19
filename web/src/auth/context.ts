import { createContext, useContext } from 'react'
import type { AuthenticatedUser, AuthResult } from '@/types/api'

export interface AuthState {
  user: AuthenticatedUser | null
  expired: boolean
  login: (email: string, password: string) => Promise<AuthResult>
  logout: () => void
}

export const AuthContext = createContext<AuthState | null>(null)

export function useAuth() {
  const context = useContext(AuthContext)
  if (!context) throw new Error('useAuth precisa estar dentro de AuthProvider')
  return context
}
