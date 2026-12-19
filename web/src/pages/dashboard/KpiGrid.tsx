import { AlertTriangle, ChevronRight } from 'lucide-react'
import { Link } from 'react-router-dom'
import { GrowthBadge } from '@/components/ui/growth-badge'
import { ErrorState, Skeleton } from '@/components/ui/feedback'
import { formatCurrency, formatDateOnly, formatInteger } from '@/lib/format'
import { cn } from '@/lib/utils'
import type { DashboardSummary } from '@/types/api'

function periodLabel(summary: DashboardSummary) {
  const short = { day: '2-digit', month: '2-digit' } as const
  return `${formatDateOnly(summary.previousPeriod.from, short)} a ${formatDateOnly(summary.previousPeriod.to, short)}`
}

function Kpi({
  label,
  value,
  previous,
  growth,
}: {
  label: string
  value: string
  previous: string
  growth: number | null
}) {
  return (
    <div className="flex flex-col justify-between gap-3 rounded-card border border-line bg-surface p-4">
      <p className="text-xs font-medium text-ink-soft">{label}</p>
      <div>
        <div className="flex flex-wrap items-center justify-between gap-x-2 gap-y-1">
          <p className="num text-xl font-semibold tracking-tight sm:text-2xl">{value}</p>
          <GrowthBadge value={growth} />
        </div>
        <p className="num mt-1 text-xs text-ink-faint">Anterior: {previous}</p>
      </div>
    </div>
  )
}

export function KpiGrid({
  summary,
  isLoading,
  error,
  onRetry,
}: {
  summary?: DashboardSummary
  isLoading: boolean
  error: unknown
  onRetry: () => void
}) {
  if (error && !summary) {
    return (
      <div className="rounded-card border border-line bg-surface">
        <ErrorState error={error} onRetry={onRetry} />
      </div>
    )
  }

  if (isLoading || !summary) {
    return (
      <div className="grid grid-cols-2 gap-3 lg:grid-cols-4 xl:grid-cols-[1.6fr_repeat(4,1fr)]">
        {Array.from({ length: 5 }, (_, i) => (
          <Skeleton
            key={i}
            className={cn('h-[132px] rounded-card', i === 0 && 'col-span-2 lg:col-span-4 xl:col-span-1')}
          />
        ))}
      </div>
    )
  }

  const { current, previous } = summary
  const critical = summary.criticalStockProducts

  return (
    <div className="grid grid-cols-2 gap-3 lg:grid-cols-4 xl:grid-cols-[1.6fr_repeat(4,1fr)]">
      <div className="relative overflow-hidden rounded-card bg-brand p-5 text-white col-span-2 lg:col-span-4 xl:col-span-1">
        <div className="flex items-start justify-between gap-2">
          <p className="text-xs font-medium text-white/80">Faturamento líquido</p>
          <GrowthBadge value={summary.revenueGrowth} inverted />
        </div>
        <p className="num mt-3 text-[32px] font-semibold leading-none tracking-tight">
          {formatCurrency(current.revenue)}
        </p>
        <p className="num mt-3 text-xs text-white/75">
          {formatCurrency(previous.revenue)} de {periodLabel(summary)}
        </p>
        <div
          aria-hidden
          className="pointer-events-none absolute -bottom-16 -right-10 size-44 rounded-full border-[28px] border-white/8"
        />
      </div>

      <Kpi
        label="Pedidos confirmados"
        value={formatInteger(current.orders)}
        previous={formatInteger(previous.orders)}
        growth={summary.ordersGrowth}
      />
      <Kpi
        label="Ticket médio"
        value={formatCurrency(current.averageTicket)}
        previous={formatCurrency(previous.averageTicket)}
        growth={summary.averageTicketGrowth}
      />
      <Kpi
        label="Clientes com compra"
        value={formatInteger(current.activeCustomers)}
        previous={formatInteger(previous.activeCustomers)}
        growth={summary.activeCustomersGrowth}
      />

      <Link
        to="/produtos?estoque=critico&situacao=ativos"
        className={cn(
          'group flex flex-col justify-between gap-3 rounded-card border p-4 transition-colors',
          critical > 0
            ? 'border-warning/30 bg-warning-soft hover:border-warning/60'
            : 'border-line bg-surface hover:border-line-strong',
        )}
      >
        <div className="flex items-start justify-between gap-2">
          <p className="text-xs font-medium text-ink-soft">Estoque crítico</p>
          {critical > 0 && <AlertTriangle className="size-4 text-warning" aria-hidden />}
        </div>
        <div>
          <p className="num text-xl font-semibold tracking-tight sm:text-2xl">{formatInteger(critical)}</p>
          <p className="mt-1 flex items-center text-xs text-ink-soft">
            {critical === 1 ? 'produto no mínimo ou abaixo' : 'produtos no mínimo ou abaixo'}
            <ChevronRight className="size-3.5 transition-transform group-hover:translate-x-0.5" aria-hidden />
          </p>
        </div>
      </Link>
    </div>
  )
}
