import { BarChart3, Table2 } from 'lucide-react'
import { useMemo, useState } from 'react'
import {
  Bar,
  BarChart,
  CartesianGrid,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
  type TooltipContentProps,
} from 'recharts'
import { Card, CardHeader } from '@/components/ui/card'
import { EmptyState, ErrorState, Skeleton } from '@/components/ui/feedback'
import { formatCompactCurrency, formatCurrency, formatDateOnly, formatInteger } from '@/lib/format'
import { cn } from '@/lib/utils'
import type { RevenueEvolution, RevenueGranularity } from '@/types/api'

interface Row {
  label: string
  fullLabel: string
  previousLabel: string
  current: number
  previous: number
  currentOrders: number
  previousOrders: number
}

function pointLabel(period: string, granularity: RevenueGranularity, full: boolean) {
  if (granularity === 'Month') {
    return formatDateOnly(
      period,
      full ? { month: 'long', year: 'numeric' } : { month: 'short', year: '2-digit' },
    ).replace('.', '')
  }
  return formatDateOnly(
    period,
    full ? { weekday: 'short', day: '2-digit', month: '2-digit' } : { day: '2-digit', month: '2-digit' },
  )
}

function toRows(data: RevenueEvolution): Row[] {
  return data.current.map((point, index) => {
    const previous = data.previous[index]
    return {
      label: pointLabel(point.period, data.granularity, false),
      fullLabel: pointLabel(point.period, data.granularity, true),
      previousLabel: previous ? pointLabel(previous.period, data.granularity, true) : '',
      current: point.revenue,
      previous: previous?.revenue ?? 0,
      currentOrders: point.orders,
      previousOrders: previous?.orders ?? 0,
    }
  })
}

function ChartTooltip({ active, payload }: TooltipContentProps) {
  const row = payload?.[0]?.payload as Row | undefined
  if (!active || !row) return null
  return (
    <div className="min-w-48 rounded-lg border border-line bg-surface px-3 py-2 text-xs shadow-lg shadow-ink/5">
      <p className="font-semibold capitalize text-ink">{row.fullLabel}</p>
      <div className="mt-1.5 flex items-center justify-between gap-4">
        <span className="flex items-center gap-1.5 text-ink-soft">
          <span className="size-2 rounded-sm bg-brand" aria-hidden /> Atual
        </span>
        <span className="num font-medium text-ink">{formatCurrency(row.current)}</span>
      </div>
      <p className="num text-right text-ink-faint">{formatInteger(row.currentOrders)} pedidos</p>
      <div className="mt-1.5 flex items-center justify-between gap-4 border-t border-line pt-1.5">
        <span className="flex items-center gap-1.5 text-ink-soft">
          <span className="size-2 rounded-sm bg-context" aria-hidden />{' '}
          <span className="capitalize">{row.previousLabel}</span>
        </span>
        <span className="num font-medium text-ink">{formatCurrency(row.previous)}</span>
      </div>
      <p className="num text-right text-ink-faint">{formatInteger(row.previousOrders)} pedidos</p>
    </div>
  )
}

function Legend() {
  return (
    <div className="flex items-center gap-4 text-xs text-ink-soft">
      <span className="flex items-center gap-1.5">
        <span className="size-2.5 rounded-sm bg-brand" aria-hidden /> Período atual
      </span>
      <span className="flex items-center gap-1.5">
        <span className="size-2.5 rounded-sm bg-context" aria-hidden /> Período anterior
      </span>
    </div>
  )
}

export function RevenueChart({
  data,
  isLoading,
  error,
  onRetry,
}: {
  data?: RevenueEvolution
  isLoading: boolean
  error: unknown
  onRetry: () => void
}) {
  const [view, setView] = useState<'chart' | 'table'>('chart')
  const rows = useMemo(() => (data ? toRows(data) : []), [data])
  const hasSales = rows.some((row) => row.current > 0 || row.previous > 0)
  const unit = data?.granularity === 'Month' ? 'Mensal' : 'Diário'

  return (
    <Card className="flex min-w-0 flex-col">
      <CardHeader
        title="Faturamento no período"
        description={data ? `${unit} · comparado ao mesmo intervalo imediatamente anterior` : undefined}
        action={
          <div className="flex items-center gap-3">
            <Legend />
            <div className="flex rounded-lg border border-line p-0.5">
              <button
                type="button"
                aria-label="Ver gráfico"
                aria-pressed={view === 'chart'}
                onClick={() => setView('chart')}
                className={cn(
                  'rounded-md p-1.5',
                  view === 'chart' ? 'bg-brand-soft text-brand-ink' : 'text-ink-faint hover:text-ink',
                )}
              >
                <BarChart3 className="size-4" />
              </button>
              <button
                type="button"
                aria-label="Ver tabela"
                aria-pressed={view === 'table'}
                onClick={() => setView('table')}
                className={cn(
                  'rounded-md p-1.5',
                  view === 'table' ? 'bg-brand-soft text-brand-ink' : 'text-ink-faint hover:text-ink',
                )}
              >
                <Table2 className="size-4" />
              </button>
            </div>
          </div>
        }
      />

      <div className="flex flex-1 flex-col px-2 pb-3 pt-4 [&>*]:flex-1">
        {error && !data ? (
          <ErrorState error={error} onRetry={onRetry} />
        ) : isLoading || !data ? (
          <Skeleton className="mx-3 h-80" />
        ) : !hasSales ? (
          <EmptyState className="grid h-80 place-items-center">Nenhuma venda confirmada neste período.</EmptyState>
        ) : view === 'table' ? (
          <div className="max-h-80 overflow-auto px-3">
            <table className="w-full text-sm">
              <thead className="sticky top-0 bg-surface text-xs text-ink-faint">
                <tr className="border-b border-line">
                  <th className="py-2 text-left font-medium">Período</th>
                  <th className="py-2 text-right font-medium">Atual</th>
                  <th className="py-2 text-right font-medium">Anterior</th>
                </tr>
              </thead>
              <tbody className="num">
                {rows.map((row) => (
                  <tr key={row.fullLabel} className="border-b border-line/60 last:border-0">
                    <td className="py-1.5 capitalize text-ink-soft">{row.fullLabel}</td>
                    <td className="py-1.5 text-right">{formatCurrency(row.current)}</td>
                    <td className="py-1.5 text-right text-ink-soft">{formatCurrency(row.previous)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        ) : (
          <div
            className="relative h-full min-h-80"
            role="img"
            aria-label="Gráfico de barras do faturamento por período, atual e anterior"
          >
            <div className="absolute inset-0">
              <ResponsiveContainer width="100%" height="100%">
                <BarChart
                  data={rows}
                  barGap={2}
                  barCategoryGap={rows.length > 20 ? '18%' : '28%'}
                  margin={{ left: 4, right: 12 }}
                >
                  <CartesianGrid vertical={false} stroke="var(--color-line)" />
                  <XAxis
                    dataKey="label"
                    tickLine={false}
                    axisLine={{ stroke: 'var(--color-line-strong)' }}
                    tick={{ fill: 'var(--color-ink-faint)', fontSize: 11 }}
                    interval="preserveStartEnd"
                    minTickGap={12}
                  />
                  <YAxis
                    tickFormatter={(value: number) => formatCompactCurrency(value)}
                    tickLine={false}
                    axisLine={false}
                    tick={{ fill: 'var(--color-ink-faint)', fontSize: 11 }}
                    width={72}
                  />
                  <Tooltip content={ChartTooltip} cursor={{ fill: 'var(--color-brand-soft)', opacity: 0.6 }} />
                  <Bar
                    dataKey="previous"
                    name="Período anterior"
                    fill="var(--color-context)"
                    radius={[4, 4, 0, 0]}
                    maxBarSize={28}
                  />
                  <Bar
                    dataKey="current"
                    name="Período atual"
                    fill="var(--color-brand)"
                    radius={[4, 4, 0, 0]}
                    maxBarSize={28}
                  />
                </BarChart>
              </ResponsiveContainer>
            </div>
          </div>
        )}
      </div>
    </Card>
  )
}
