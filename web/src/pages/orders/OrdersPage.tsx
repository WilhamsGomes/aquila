import { ArrowDown, ArrowUp, ArrowUpDown, CalendarDays, Loader2, Plus, User, X } from 'lucide-react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { useAuth } from '@/auth/context'
import { can } from '@/auth/permissions'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { EmptyState, ErrorState, Skeleton } from '@/components/ui/feedback'
import { fieldClass } from '@/components/ui/field'
import { Pagination } from '@/components/ui/pagination'
import { SearchSelect } from '@/components/ui/search-select'
import { StatusBadge } from '@/components/ui/status-badge'
import { formatCurrency, formatDateTime, formatDocument, formatInteger } from '@/lib/format'
import { cn } from '@/lib/utils'
import type { Customer, OrderSortField, OrderStatus, OrderSummary } from '@/types/api'
import { useOrderFilters, type OrderListFilters } from './filters'
import { searchCustomers, useCustomer, useOrderCount, useOrders } from './queries'

const statusTabs: { status: OrderStatus | undefined; label: string }[] = [
  { status: undefined, label: 'Todos' },
  { status: 'Pending', label: 'Pendentes' },
  { status: 'Confirmed', label: 'Confirmados' },
  { status: 'Cancelled', label: 'Cancelados' },
]

function StatusTab({
  filters,
  status,
  label,
  onSelect,
}: {
  filters: OrderListFilters
  status: OrderStatus | undefined
  label: string
  onSelect: () => void
}) {
  const count = useOrderCount(filters, status)
  const selected = filters.status === status
  return (
    <button
      type="button"
      role="tab"
      aria-selected={selected}
      onClick={onSelect}
      className={cn(
        '-mb-px flex shrink-0 items-center gap-1.5 border-b-2 px-3 pb-2.5 text-sm font-medium transition-colors',
        selected ? 'border-brand text-brand-ink' : 'border-transparent text-ink-soft hover:text-ink',
      )}
    >
      {label}
      {count.data !== undefined && (
        <span
          className={cn(
            'num rounded-full px-1.5 text-xs',
            selected ? 'bg-brand-soft text-brand-ink' : 'bg-surface-muted text-ink-faint',
          )}
        >
          {formatInteger(count.data)}
        </span>
      )}
    </button>
  )
}

function SortHeader({
  field,
  label,
  filters,
  onSort,
  align = 'left',
  className,
}: {
  field: OrderSortField
  label: string
  filters: OrderListFilters
  onSort: (field: OrderSortField) => void
  align?: 'left' | 'right'
  className?: string
}) {
  const active = filters.sortBy === field
  const Icon = !active ? ArrowUpDown : filters.sortDirection === 'Asc' ? ArrowUp : ArrowDown
  return (
    <th
      scope="col"
      aria-sort={active ? (filters.sortDirection === 'Asc' ? 'ascending' : 'descending') : 'none'}
      className={cn('px-4 py-2.5 font-medium', align === 'right' ? 'text-right' : 'text-left', className)}
    >
      <button
        type="button"
        onClick={() => onSort(field)}
        className={cn(
          'inline-flex items-center gap-1 hover:text-ink',
          active && 'text-ink',
          align === 'right' && 'flex-row-reverse',
        )}
      >
        {label}
        <Icon className={cn('size-3.5', !active && 'opacity-40')} aria-hidden />
      </button>
    </th>
  )
}

function CustomerFilter({ customerId, onChange }: { customerId?: number; onChange: (id?: number) => void }) {
  const customer = useCustomer(customerId)
  if (customerId) {
    return (
      <span className="inline-flex h-9 items-center gap-2 rounded-lg border border-brand/30 bg-brand-soft pl-3 pr-1 text-sm text-brand-ink">
        <User className="size-4" aria-hidden />
        <span className="max-w-56 truncate">{customer.data?.name ?? `Cliente ${customerId}`}</span>
        <button
          type="button"
          aria-label="Remover filtro de cliente"
          onClick={() => onChange(undefined)}
          className="grid size-7 place-items-center rounded-md hover:bg-brand/10"
        >
          <X className="size-4" />
        </button>
      </span>
    )
  }
  return (
    <SearchSelect<Customer>
      queryKey="order-filter-customers"
      fetchOptions={(search) => searchCustomers(search, false)}
      getKey={(c) => c.id}
      onSelect={(c) => onChange(c.id)}
      placeholder="Filtrar por cliente"
      emptyText="Nenhum cliente encontrado."
      className="w-full sm:w-64 [&_input]:h-9"
      renderOption={(c) => (
        <div className="min-w-0">
          <p className="truncate">
            {c.name}
            {!c.active && <span className="ml-2 text-xs text-ink-faint">inativo</span>}
          </p>
          <p className="num truncate text-xs text-ink-faint">{formatDocument(c.document)}</p>
        </div>
      )}
    />
  )
}

function MobileRow({ order, back }: { order: OrderSummary; back: string }) {
  return (
    <li>
      <Link to={`/pedidos/${order.id}`} state={{ back }} className="block px-4 py-3 hover:bg-surface-muted">
        <div className="flex items-start justify-between gap-3">
          <div className="min-w-0">
            <p className="truncate text-sm font-medium">
              <span className="num text-ink-faint">#{order.id}</span> {order.customerName}
            </p>
            <p className="num mt-0.5 text-xs text-ink-faint">
              {formatDateTime(order.orderDate)} · {order.itemCount} {order.itemCount === 1 ? 'item' : 'itens'}
            </p>
          </div>
          <p className="num shrink-0 text-sm font-semibold">{formatCurrency(order.total)}</p>
        </div>
        <div className="mt-2">
          <StatusBadge status={order.status} />
        </div>
      </Link>
    </li>
  )
}

export function OrdersPage() {
  const { user } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const back = `/pedidos${location.search}`
  const { filters, update, toggleSort } = useOrderFilters()
  const orders = useOrders(filters)
  const canCreate = can(user?.role, 'operateOrders')
  const hasFilters = Boolean(filters.from || filters.to || filters.customerId)

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-2xl font-semibold tracking-tight">Pedidos</h1>
          <p className="mt-1 text-sm text-ink-soft">
            Pendentes ainda não mexem no estoque. A baixa acontece na confirmação.
          </p>
        </div>
        {canCreate && (
          <Button onClick={() => navigate('/pedidos/novo')}>
            <Plus /> Novo pedido
          </Button>
        )}
      </div>

      <Card>
        <div
          role="tablist"
          aria-label="Situação"
          className="flex gap-1 overflow-x-auto overflow-y-hidden border-b border-line px-2 pt-3 [scrollbar-width:none]"
        >
          {statusTabs.map((tab) => (
            <StatusTab
              key={tab.label}
              filters={filters}
              status={tab.status}
              label={tab.label}
              onSelect={() => update({ status: tab.status })}
            />
          ))}
        </div>

        <div className="flex flex-wrap items-center gap-3 border-b border-line px-4 py-3">
          <div className="flex w-full items-center gap-2 sm:w-auto">
            <CalendarDays className="size-4 shrink-0 text-ink-faint" aria-hidden />
            <label className="sr-only" htmlFor="pedidos-de">
              Data inicial
            </label>
            <input
              id="pedidos-de"
              type="date"
              value={filters.from ?? ''}
              max={filters.to}
              onChange={(e) => update({ from: e.target.value || undefined })}
              className={cn(fieldClass, 'num min-w-0 flex-1 sm:flex-none')}
            />
            <span className="text-xs text-ink-faint">até</span>
            <label className="sr-only" htmlFor="pedidos-ate">
              Data final
            </label>
            <input
              id="pedidos-ate"
              type="date"
              value={filters.to ?? ''}
              min={filters.from}
              onChange={(e) => update({ to: e.target.value || undefined })}
              className={cn(fieldClass, 'num min-w-0 flex-1 sm:flex-none')}
            />
          </div>
          <CustomerFilter customerId={filters.customerId} onChange={(customerId) => update({ customerId })} />
          {hasFilters && (
            <Button
              variant="ghost"
              size="sm"
              onClick={() => update({ from: undefined, to: undefined, customerId: undefined })}
            >
              Limpar filtros
            </Button>
          )}
          {orders.isFetching && !orders.isLoading && (
            <Loader2 className="size-4 animate-spin text-brand" aria-label="Atualizando" />
          )}
        </div>

        {orders.error && !orders.data ? (
          <ErrorState error={orders.error} onRetry={() => orders.refetch()} />
        ) : orders.isLoading || !orders.data ? (
          <div className="space-y-2 p-4">
            {Array.from({ length: 8 }, (_, i) => (
              <Skeleton key={i} className="h-11" />
            ))}
          </div>
        ) : orders.data.items.length === 0 ? (
          <EmptyState className="py-12 text-center">
            {hasFilters || filters.status ? 'Nenhum pedido com esses filtros.' : 'Nenhum pedido cadastrado ainda.'}
          </EmptyState>
        ) : (
          <>
            <ul className="divide-y divide-line lg:hidden">
              {orders.data.items.map((order) => (
                <MobileRow key={order.id} order={order} back={back} />
              ))}
            </ul>

            <div className="hidden overflow-x-auto lg:block">
              <table className="w-full table-fixed text-sm">
                <thead className="bg-surface-muted text-xs text-ink-faint">
                  <tr>
                    <SortHeader field="Id" label="Pedido" filters={filters} onSort={toggleSort} className="w-24" />
                    <SortHeader field="OrderDate" label="Data" filters={filters} onSort={toggleSort} className="w-32" />
                    <SortHeader field="Customer" label="Cliente" filters={filters} onSort={toggleSort} />
                    <th scope="col" className="hidden w-36 px-4 py-2.5 text-left font-medium lg:table-cell">
                      Registrado por
                    </th>
                    <th scope="col" className="w-16 px-4 py-2.5 text-right font-medium">
                      Itens
                    </th>
                    <th scope="col" className="w-36 px-4 py-2.5 text-left font-medium">
                      Situação
                    </th>
                    <th scope="col" className="hidden w-32 px-4 py-2.5 text-right font-medium lg:table-cell">
                      Desconto
                    </th>
                    <SortHeader
                      field="Total"
                      label="Total"
                      filters={filters}
                      onSort={toggleSort}
                      align="right"
                      className="w-36"
                    />
                  </tr>
                </thead>
                <tbody>
                  {orders.data.items.map((order) => (
                    <tr
                      key={order.id}
                      onClick={() => navigate(`/pedidos/${order.id}`, { state: { back } })}
                      className="cursor-pointer border-t border-line/70 hover:bg-surface-muted"
                    >
                      <td className="px-4 py-2.5">
                        <Link
                          to={`/pedidos/${order.id}`}
                          state={{ back }}
                          onClick={(e) => e.stopPropagation()}
                          className="num font-medium text-brand-ink hover:underline"
                        >
                          #{order.id}
                        </Link>
                      </td>
                      <td className="num px-4 py-2.5 text-ink-soft">{formatDateTime(order.orderDate)}</td>
                      <td className="px-4 py-2.5">
                        <p className="truncate font-medium">{order.customerName}</p>
                      </td>
                      <td className="hidden truncate px-4 py-2.5 text-ink-soft lg:table-cell">{order.userName}</td>
                      <td className="num px-4 py-2.5 text-right">{order.itemCount}</td>
                      <td className="px-4 py-2.5">
                        <StatusBadge status={order.status} />
                      </td>
                      <td className="num hidden px-4 py-2.5 text-right text-ink-soft lg:table-cell">
                        {order.discount > 0 ? `− ${formatCurrency(order.discount)}` : '—'}
                      </td>
                      <td className="num px-4 py-2.5 text-right font-semibold">{formatCurrency(order.total)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            <div className="border-t border-line">
              <Pagination
                page={orders.data.page}
                pageSize={orders.data.pageSize}
                totalCount={orders.data.totalCount}
                totalPages={orders.data.totalPages}
                onChange={(page) => update({ page })}
              />
            </div>
          </>
        )}
      </Card>
    </div>
  )
}
