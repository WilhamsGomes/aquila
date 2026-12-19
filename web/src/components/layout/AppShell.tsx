import { LogOut } from 'lucide-react'
import { NavLink, Outlet } from 'react-router-dom'
import { useAuth } from '@/auth/context'
import { can, roleLabel } from '@/auth/permissions'
import { Button } from '@/components/ui/button'
import { cn } from '@/lib/utils'
import { LogoMark } from './Logo'
import { navItems } from './navigation'

function initials(name: string) {
  const parts = name.trim().split(/\s+/)
  return ((parts[0]?.[0] ?? '') + (parts.length > 1 ? parts[parts.length - 1][0] : '')).toUpperCase()
}

export function AppShell() {
  const { user, logout } = useAuth()
  if (!user) return null
  const items = navItems.filter((item) => can(user.role, item.permission))

  return (
    <div className="min-h-dvh md:pl-[84px]">
      <aside className="fixed inset-y-0 left-0 z-30 hidden w-[84px] flex-col items-center border-r border-line bg-surface py-4 md:flex">
        <LogoMark />
        <nav aria-label="Principal" className="mt-8 flex w-full flex-col gap-1 px-2">
          {items.map(({ to, label, icon: Icon }) => (
            <NavLink
              key={to}
              to={to}
              className={({ isActive }) =>
                cn(
                  'flex flex-col items-center gap-1 rounded-xl py-2.5 text-[11px] font-medium transition-colors',
                  isActive ? 'bg-brand-soft text-brand-ink' : 'text-ink-faint hover:bg-surface-muted hover:text-ink',
                )
              }
            >
              <Icon className="size-5" aria-hidden />
              {label}
            </NavLink>
          ))}
        </nav>
      </aside>

      <header className="sticky top-0 z-20 border-b border-line bg-canvas/85 backdrop-blur">
        <div className="mx-auto flex h-16 max-w-[1440px] items-center justify-between gap-4 px-4 sm:px-6">
          <div className="flex items-center gap-2 md:hidden">
            <LogoMark className="size-8" />
            <span className="font-semibold">Aquila</span>
          </div>
          <p className="hidden text-sm text-ink-faint md:block">Aquila · Gestão de vendas</p>
          <div className="flex items-center gap-3">
            <div className="hidden text-right sm:block">
              <p className="text-sm font-medium leading-tight">{user.name}</p>
              <p className="text-xs text-ink-faint">{roleLabel[user.role]}</p>
            </div>
            <span
              aria-hidden
              className="grid size-9 place-items-center rounded-full bg-brand text-xs font-semibold text-white"
            >
              {initials(user.name)}
            </span>
            <Button variant="ghost" size="icon" onClick={logout} aria-label="Sair" title="Sair">
              <LogOut />
            </Button>
          </div>
        </div>
      </header>

      <main className="mx-auto max-w-[1440px] px-4 pb-24 pt-6 sm:px-6 md:pb-10">
        <Outlet />
      </main>

      <nav
        aria-label="Principal"
        className="fixed inset-x-0 bottom-0 z-30 flex border-t border-line bg-surface md:hidden"
      >
        {items.map(({ to, label, icon: Icon }) => (
          <NavLink
            key={to}
            to={to}
            className={({ isActive }) =>
              cn(
                'flex flex-1 flex-col items-center gap-1 py-2 text-[11px] font-medium',
                isActive ? 'text-brand-ink' : 'text-ink-faint',
              )
            }
          >
            <Icon className="size-5" aria-hidden />
            {label}
          </NavLink>
        ))}
      </nav>
    </div>
  )
}
