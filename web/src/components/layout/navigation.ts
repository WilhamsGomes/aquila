import { LayoutDashboard, Package, ShoppingCart, Users, type LucideIcon } from 'lucide-react'
import type { Permission } from '@/auth/permissions'

export interface NavItem {
  to: string
  label: string
  icon: LucideIcon
  permission: Permission
}

export const navItems: NavItem[] = [
  { to: '/dashboard', label: 'Painel', icon: LayoutDashboard, permission: 'viewDashboard' },
  { to: '/pedidos', label: 'Pedidos', icon: ShoppingCart, permission: 'viewData' },
  { to: '/clientes', label: 'Clientes', icon: Users, permission: 'viewData' },
  { to: '/produtos', label: 'Produtos', icon: Package, permission: 'viewData' },
]
