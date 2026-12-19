import { lazy, Suspense } from 'react'
import { Route, Routes } from 'react-router-dom'
import { HomeRedirect, RequireAuth, RequirePermission } from '@/auth/guards'
import { AppShell } from '@/components/layout/AppShell'
import { LoginPage } from '@/pages/LoginPage'
import { PendingPage } from '@/pages/PendingPage'

const DashboardPage = lazy(() => import('@/pages/dashboard/DashboardPage').then((m) => ({ default: m.DashboardPage })))

export function App() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route element={<RequireAuth />}>
        <Route element={<AppShell />}>
          <Route element={<RequirePermission permission="viewDashboard" />}>
            <Route
              path="/dashboard"
              element={
                <Suspense fallback={null}>
                  <DashboardPage />
                </Suspense>
              }
            />
          </Route>
          <Route element={<RequirePermission permission="viewData" />}>
            <Route path="/pedidos/*" element={<PendingPage title="Pedidos" />} />
            <Route path="/clientes/*" element={<PendingPage title="Clientes" />} />
            <Route path="/produtos/*" element={<PendingPage title="Produtos" />} />
          </Route>
        </Route>
      </Route>
      <Route path="*" element={<HomeRedirect />} />
    </Routes>
  )
}
