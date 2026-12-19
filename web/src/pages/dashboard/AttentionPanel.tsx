import { ChevronRight, Clock, PackageX } from 'lucide-react'
import { useState, type KeyboardEvent } from 'react'
import { Link } from 'react-router-dom'
import { Card, CardHeader } from '@/components/ui/card'
import { ErrorState, Skeleton } from '@/components/ui/feedback'
import { formatCurrency, formatDateTime, formatInteger } from '@/lib/format'
import { cn } from '@/lib/utils'
import type { OrderSummary, PagedResult, Product } from '@/types/api'
import { useCriticalStock, usePendingOrders } from './queries'

type TabKey = 'stock' | 'pending'

function daysSince(value: string) {
  return Math.floor((Date.now() - new Date(value).getTime()) / 86_400_000)
}

function ListSkeleton() {
  return (
    <div className="space-y-2 px-5 py-2">
      {Array.from({ length: 4 }, (_, i) => (
        <Skeleton key={i} className="h-11" />
      ))}
    </div>
  )
}

function CriticalStockList({ data }: { data: PagedResult<Product> }) {
  if (data.items.length === 0) {
    return <p className="px-5 py-4 text-sm text-ink-faint">Nenhum produto ativo no mínimo ou abaixo.</p>
  }
  return (
    <ul className="px-3">
      {data.items.map((product) => {
        const ratio = product.minStock > 0 ? Math.min(product.stockQuantity / product.minStock, 1) : 0
        const empty = product.stockQuantity === 0
        return (
          <li key={product.id} className="rounded-lg px-2 py-2">
            <div className="flex items-baseline justify-between gap-3">
              <p className="truncate text-sm font-medium">{product.name}</p>
              <p className="num shrink-0 text-xs text-ink-soft">
                <span className={cn('font-semibold', empty ? 'text-negative' : 'text-warning')}>
                  {formatInteger(product.stockQuantity)}
                </span>{' '}
                / mín. {formatInteger(product.minStock)}
              </p>
            </div>
            <div className="mt-1.5 flex items-center gap-2">
              <span className="w-16 shrink-0 text-[11px] text-ink-faint">{product.sku}</span>
              <div className="h-1 flex-1 overflow-hidden rounded-full bg-surface-muted" aria-hidden>
                <div
                  className={cn('h-full rounded-full', empty ? 'bg-negative' : 'bg-warning')}
                  style={{ width: `${Math.max(ratio * 100, 3)}%` }}
                />
              </div>
            </div>
          </li>
        )
      })}
    </ul>
  )
}

function PendingOrdersList({ data }: { data: PagedResult<OrderSummary> }) {
  if (data.items.length === 0) {
    return <p className="px-5 py-4 text-sm text-ink-faint">Nenhum pedido aguardando confirmação.</p>
  }
  return (
    <ul className="px-3">
      {data.items.map((order) => {
        const age = daysSince(order.orderDate)
        return (
          <li key={order.id}>
            <Link
              to={`/pedidos/${order.id}`}
              className="flex items-center justify-between gap-3 rounded-lg px-2 py-2 hover:bg-surface-muted"
            >
              <div className="min-w-0">
                <p className="truncate text-sm font-medium">
                  <span className="num text-ink-faint">#{order.id}</span> {order.customerName}
                </p>
                <p className="num text-xs text-ink-faint">
                  {formatDateTime(order.orderDate)} · {order.itemCount} {order.itemCount === 1 ? 'item' : 'itens'}
                </p>
              </div>
              <div className="shrink-0 text-right">
                <p className="num text-sm font-medium">{formatCurrency(order.total)}</p>
                <p className={cn('text-xs', age >= 7 ? 'font-medium text-warning' : 'text-ink-faint')}>
                  {age === 0 ? 'hoje' : age === 1 ? 'há 1 dia' : `há ${age} dias`}
                </p>
              </div>
            </Link>
          </li>
        )
      })}
    </ul>
  )
}

export function AttentionPanel({ categoryId }: { categoryId?: number }) {
  const [tab, setTab] = useState<TabKey>('stock')
  const critical = useCriticalStock(categoryId)
  const pending = usePendingOrders()

  const tabs = [
    { key: 'stock' as const, label: 'Estoque crítico', icon: PackageX, count: critical.data?.totalCount },
    { key: 'pending' as const, label: 'Pendentes', icon: Clock, count: pending.data?.totalCount },
  ]
  const active = tab === 'stock' ? critical : pending
  const seeAll = tab === 'stock' ? '/produtos?estoque=critico&situacao=ativos' : '/pedidos?status=Pending'

  function handleKeyDown(event: KeyboardEvent) {
    if (event.key !== 'ArrowRight' && event.key !== 'ArrowLeft') return
    const next = tab === 'stock' ? 'pending' : 'stock'
    setTab(next)
    document.getElementById(`atencao-aba-${next}`)?.focus()
  }

  return (
    <Card className="flex min-w-0 flex-col">
      <CardHeader title="Precisa de atenção agora" description="Estoque atual e pedidos mais antigos sem confirmação" />

      <div
        role="tablist"
        aria-label="Pendências"
        className="mx-5 mt-3 flex gap-1 border-b border-line"
        onKeyDown={handleKeyDown}
      >
        {tabs.map(({ key, label, icon: Icon, count }) => {
          const selected = tab === key
          return (
            <button
              key={key}
              id={`atencao-aba-${key}`}
              type="button"
              role="tab"
              aria-selected={selected}
              aria-controls="atencao-painel"
              tabIndex={selected ? 0 : -1}
              onClick={() => setTab(key)}
              className={cn(
                '-mb-px flex items-center gap-1.5 border-b-2 px-2 pb-2 text-xs font-semibold transition-colors',
                selected ? 'border-brand text-brand-ink' : 'border-transparent text-ink-faint hover:text-ink',
              )}
            >
              <Icon className="size-3.5" aria-hidden />
              {label}
              {count !== undefined && (
                <span
                  className={cn(
                    'num rounded-full px-1.5 text-[11px]',
                    selected ? 'bg-brand-soft text-brand-ink' : 'bg-surface-muted text-ink-soft',
                  )}
                >
                  {count}
                </span>
              )}
            </button>
          )
        })}
      </div>

      <div id="atencao-painel" role="tabpanel" aria-labelledby={`atencao-aba-${tab}`} className="flex-1 py-2">
        {active.error ? (
          <ErrorState error={active.error} onRetry={() => active.refetch()} />
        ) : tab === 'stock' && critical.data ? (
          <CriticalStockList data={critical.data} />
        ) : tab === 'pending' && pending.data ? (
          <PendingOrdersList data={pending.data} />
        ) : (
          <ListSkeleton />
        )}
      </div>

      <Link
        to={seeAll}
        className="flex items-center justify-center gap-1 border-t border-line py-3 text-xs font-medium text-brand-ink hover:bg-surface-muted"
      >
        Ver todos <ChevronRight className="size-3.5" aria-hidden />
      </Link>
    </Card>
  )
}
