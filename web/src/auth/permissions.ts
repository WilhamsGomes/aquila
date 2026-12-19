import type { UserRole } from '@/types/api'

export const permissions = {
  manageRegistrations: ['Admin'],
  viewData: ['Admin', 'Operator', 'Manager'],
  operateOrders: ['Admin', 'Operator'],
  viewDashboard: ['Admin', 'Manager'],
} satisfies Record<string, UserRole[]>

export type Permission = keyof typeof permissions

export function can(role: UserRole | undefined, permission: Permission) {
  return role !== undefined && (permissions[permission] as UserRole[]).includes(role)
}

export const roleLabel: Record<UserRole, string> = {
  Admin: 'Administrador',
  Operator: 'Operador',
  Manager: 'Gestor',
}

export function homePath(role: UserRole) {
  return can(role, 'viewDashboard') ? '/dashboard' : '/pedidos'
}
