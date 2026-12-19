import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useAuth } from './context'
import { can, homePath, type Permission } from './permissions'

export function RequireAuth() {
  const { user } = useAuth()
  const location = useLocation()
  if (!user) return <Navigate to="/login" replace state={{ from: location.pathname + location.search }} />
  return <Outlet />
}

export function RequirePermission({ permission }: { permission: Permission }) {
  const { user } = useAuth()
  if (!user) return null
  if (!can(user.role, permission)) return <Navigate to={homePath(user.role)} replace />
  return <Outlet />
}

export function HomeRedirect() {
  const { user } = useAuth()
  return <Navigate to={user ? homePath(user.role) : '/login'} replace />
}
