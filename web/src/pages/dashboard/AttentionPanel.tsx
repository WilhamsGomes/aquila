import { ChevronRight } from 'lucide-react'
import { useState, type KeyboardEvent } from 'react'
import { Link } from 'react-router-dom'
import { Card, CardHeader } from '@/components/ui/card'
import { ErrorState, Skeleton } from '@/components/ui/feedback'
import { formatCurrency, formatDateOnly, formatDateTime, formatInteger } from '@/lib/format'
import { cn } from '@/lib/utils'
import type { OrderSummary, PagedResult, Product, StockForecast } from '@/types/api'
import { useCriticalStock, usePendingOrders, useStockForecast } from './queries'

type TabKey = 'stock' | 'forecast' | 'pending'

const FORECAST_LIMIT = 5
const decimal = new Intl.NumberFormat('pt-BR', { maximumFractionDigits: 2 })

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

function StockForecastList({ data }: { data: StockForecast }) {
  if (data.items.length === 0) {
    return (
      <p className="px-5 py-4 text-sm text-ink-faint">
        Nenhum produto deve esgotar nos próximos {data.horizonDays} dias no ritmo atual de vendas.
      </p>
    )
  }
  return (
    <ul className="px-3">
      {data.items.slice(0, FORECAST_LIMIT).map((item) => {
        const empty = item.stockQuantity === 0
        const days = Math.floor(item.coverageDays)
        const urgent = days <= 7
        return (
          <li key={item.productId} className="rounded-lg px-2 py-2">
            <div className="flex items-baseline justify-between gap-3">
              <p className="truncate text-sm font-medium">{item.productName}</p>
              <p
                className={cn(
                  'num shrink-0 text-xs font-semibold',
                  empty || urgent ? 'text-negative' : 'text-warning',
                )}
              >
                {empty ? 'Esgotado' : days === 0 ? 'esgota hoje' : days === 1 ? 'em 1 dia' : `em ${days} dias`}
              </p>
            </div>
            <div className="mt-0.5 flex items-baseline justify-between gap-3 text-xs text-ink-faint">
              <p className="num truncate">
                {item.sku} · estoque {formatInteger(item.stockQuantity)} · {decimal.format(item.dailyDemand)} un./dia
              </p>
              {!empty && (
                <p className="num shrink-0">{formatDateOnly(item.stockoutDate, { day: '2-digit', month: '2-digit' })}</p>
              )}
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
  const forecast = useStockForecast(categoryId)
  const pending = usePendingOrders()

  const tabs = [
    { key: 'stock' as const, label: 'Estoque crítico', count: critical.data?.totalCount },
    { key: 'forecast' as const, label: 'Ruptura', count: forecast.data?.items.length },
    { key: 'pending' as const, label: 'Pendentes', count: pending.data?.totalCount },
  ]
  const active = tab === 'stock' ? critical : tab === 'forecast' ? forecast : pending
  const seeAll = tab === 'stock' ? '/produtos?estoque=critico&situacao=ativos' : tab === 'pending' ? '/pedidos?status=Pending' : null

  function handleKeyDown(event: KeyboardEvent) {
    if (event.key !== 'ArrowRight' && event.key !== 'ArrowLeft') return
    const index = tabs.findIndex((t) => t.key === tab)
    const step = event.key === 'ArrowRight' ? 1 : -1
    const next = tabs[(index + step + tabs.length) % tabs.length].key
    setTab(next)
    document.getElementById(`atencao-aba-${next}`)?.focus()
  }

  return (
    <Card className="flex min-w-0 flex-col">
      <CardHeader title="Precisa de atenção agora" description="Estoque atual, previsão de ruptura e pedidos mais antigos sem confirmação" />

      <div
        role="tablist"
        aria-label="Pendências"
        className="mx-5 mt-3 flex gap-1 border-b border-line"
        onKeyDown={handleKeyDown}
      >
        {tabs.map(({ key, label, count }) => {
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
                '-mb-px flex shrink-0 items-center gap-1.5 whitespace-nowrap border-b-2 px-2 pb-2 text-xs font-semibold transition-colors',
                selected ? 'border-brand text-brand-ink' : 'border-transparent text-ink-faint hover:text-ink',
              )}
            >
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
        ) : tab === 'forecast' && forecast.data ? (
          <StockForecastList data={forecast.data} />
        ) : tab === 'pending' && pending.data ? (
          <PendingOrdersList data={pending.data} />
        ) : (
          <ListSkeleton />
        )}
      </div>

      {seeAll ? (
        <Link
          to={seeAll}
          className="flex items-center justify-center gap-1 border-t border-line py-3 text-xs font-medium text-brand-ink hover:bg-surface-muted"
        >
          Ver todos <ChevronRight className="size-3.5" aria-hidden />
        </Link>
      ) : (
        <p className="border-t border-line px-5 py-3 text-center text-xs text-ink-faint">
          {forecast.data && forecast.data.items.length > FORECAST_LIMIT
            ? `Mostrando ${FORECAST_LIMIT} de ${forecast.data.items.length} · `
            : ''}
          Média de vendas dos últimos {forecast.data?.windowDays ?? 30} dias
        </p>
      )}
    </Card>
  )
}
