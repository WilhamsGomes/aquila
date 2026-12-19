import { lazy, Suspense } from 'react'
import { Route, Routes } from 'react-router-dom'
import { HomeRedirect, RequireAuth, RequirePermission } from '@/auth/guards'
import { AppShell } from '@/components/layout/AppShell'
import { LoginPage } from '@/pages/LoginPage'
import { CustomersPage } from '@/pages/customers/CustomersPage'
import { PendingPage } from '@/pages/PendingPage'
import { NewOrderPage } from '@/pages/orders/NewOrderPage'
import { OrderDetailPage } from '@/pages/orders/OrderDetailPage'
import { OrdersPage } from '@/pages/orders/OrdersPage'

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
          <Route element={<RequirePermission permission="operateOrders" />}>
            <Route path="/pedidos/novo" element={<NewOrderPage />} />
          </Route>
          <Route element={<RequirePermission permission="viewData" />}>
            <Route path="/pedidos" element={<OrdersPage />} />
            <Route path="/pedidos/:id" element={<OrderDetailPage />} />
            <Route path="/clientes" element={<CustomersPage />} />
            <Route path="/produtos/*" element={<PendingPage title="Produtos" />} />
          </Route>
        </Route>
      </Route>
      <Route path="*" element={<HomeRedirect />} />
    </Routes>
  )
}
