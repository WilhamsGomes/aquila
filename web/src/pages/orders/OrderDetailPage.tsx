import { AlertTriangle, ArrowLeft, CheckCircle2, Clock, Info, XCircle } from 'lucide-react'
import { useState } from 'react'
import { Link, useLocation, useParams } from 'react-router-dom'
import { useAuth } from '@/auth/context'
import { can } from '@/auth/permissions'
import { Button } from '@/components/ui/button'
import { Card, CardHeader } from '@/components/ui/card'
import { ConfirmDialog } from '@/components/ui/confirm-dialog'
import { ErrorState, Skeleton } from '@/components/ui/feedback'
import { StatusBadge } from '@/components/ui/status-badge'
import { ApiError } from '@/lib/api'
import { formatCurrency, formatDateTime, formatDocument, formatInteger } from '@/lib/format'
import { cn } from '@/lib/utils'
import type { OrderDetails } from '@/types/api'
import { describeOrderError, type ActionError } from './errors'
import { discountRate } from './pricing'
import { useCancelOrder, useConfirmOrder, useOrder } from './queries'

function Timeline({ order }: { order: OrderDetails }) {
  const steps = [
    { icon: Clock, label: 'Criado', at: order.orderDate, by: order.userName, tone: 'text-ink-soft' },
    order.confirmedAt && { icon: CheckCircle2, label: 'Confirmado', at: order.confirmedAt, tone: 'text-positive' },
    order.cancelledAt && { icon: XCircle, label: 'Cancelado', at: order.cancelledAt, tone: 'text-negative' },
  ].filter(Boolean) as { icon: typeof Clock; label: string; at: string; by?: string; tone: string }[]

  return (
    <ol className="space-y-3 px-5 py-4">
      {steps.map(({ icon: Icon, label, at, by, tone }) => (
        <li key={label} className="flex items-start gap-3">
          <Icon className={cn('mt-0.5 size-4 shrink-0', tone)} aria-hidden />
          <div className="text-sm">
            <p className="font-medium">{label}</p>
            <p className="num text-xs text-ink-faint">
              {formatDateTime(at)}
              {by && ` · por ${by}`}
            </p>
          </div>
        </li>
      ))}
    </ol>
  )
}

function Totals({ order }: { order: OrderDetails }) {
  const pending = order.status === 'Pending'
  const rate = order.subtotal > 0 ? Math.round((order.discount / order.subtotal) * 100) : 0
  const shownRate = pending ? discountRate(order.subtotal) : rate
  return (
    <dl className="space-y-2 px-5 py-4 text-sm">
      <div className="flex justify-between gap-3">
        <dt className="text-ink-soft">Subtotal</dt>
        <dd className="num">{formatCurrency(order.subtotal)}</dd>
      </div>
      <div className="flex justify-between gap-3">
        <dt className="text-ink-soft">Desconto{shownRate > 0 && ` (${shownRate}%)`}</dt>
        <dd className={cn('num', order.discount > 0 && 'text-positive')}>
          {order.discount > 0 ? `− ${formatCurrency(order.discount)}` : formatCurrency(0)}
        </dd>
      </div>
      <div className="flex justify-between gap-3 border-t border-line pt-2 text-base font-semibold">
        <dt>Total</dt>
        <dd className="num">{formatCurrency(order.total)}</dd>
      </div>
      {pending && (
        <p className="flex items-start gap-1.5 pt-1 text-xs text-ink-faint">
          <Info className="mt-px size-3.5 shrink-0" aria-hidden />
          Prévia com os preços de quando os itens entraram. Na confirmação valem os preços vigentes e o cálculo oficial
          do banco.
        </p>
      )}
    </dl>
  )
}

function ActionAlert({ error, onClose }: { error: ActionError; onClose: () => void }) {
  return (
    <div role="alert" className="flex items-start gap-3 rounded-card border border-negative/25 bg-negative-soft p-4">
      <AlertTriangle className="mt-0.5 size-5 shrink-0 text-negative" aria-hidden />
      <div className="min-w-0 flex-1 text-sm">
        <p className="font-semibold text-negative">
          {error.title}
          {error.code && <span className="num ml-2 text-xs font-normal opacity-70">{error.code}</span>}
        </p>
        <p className="mt-0.5 text-ink">{error.detail}</p>
        {error.hint && <p className="mt-1 text-ink-soft">{error.hint}</p>}
      </div>
      <button type="button" onClick={onClose} className="text-xs font-medium text-ink-soft hover:text-ink">
        Fechar
      </button>
    </div>
  )
}

export function OrderDetailPage() {
  const { id } = useParams()
  const orderId = Number(id)
  const { user } = useAuth()
  const location = useLocation()
  const arrival = location.state as { notice?: string; error?: ActionError } | null
  const order = useOrder(orderId)
  const confirm = useConfirmOrder()
  const cancel = useCancelOrder()
  const [dialog, setDialog] = useState<'confirm' | 'cancel' | null>(null)
  const [actionError, setActionError] = useState<ActionError | null>(arrival?.error ?? null)
  const [notice, setNotice] = useState<string | null>(arrival?.notice ?? null)

  const canOperate = can(user?.role, 'operateOrders')

  function run(action: 'confirm' | 'cancel') {
    const mutation = action === 'confirm' ? confirm : cancel
    setActionError(null)
    setNotice(null)
    mutation.mutate(orderId, {
      onSuccess: () => {
        setDialog(null)
        setNotice(
          action === 'confirm'
            ? 'Pedido confirmado. O estoque dos itens foi baixado.'
            : order.data?.status === 'Confirmed'
              ? 'Pedido cancelado. O estoque dos itens foi devolvido.'
              : 'Pedido cancelado.',
        )
      },
      onError: (error) => {
        setDialog(null)
        setActionError(describeOrderError(error))
        if (error instanceof ApiError && (error.problem.code === 'AQ002' || error.status === 404)) order.refetch()
      },
    })
  }

  if (order.error) {
    const notFound = order.error instanceof ApiError && order.error.status === 404
    return (
      <div className="space-y-5">
        <BackLink />
        <Card>
          {notFound ? (
            <p className="p-6 text-sm text-ink-soft">Pedido #{id} não encontrado.</p>
          ) : (
            <ErrorState error={order.error} onRetry={() => order.refetch()} />
          )}
        </Card>
      </div>
    )
  }

  if (order.isLoading || !order.data) {
    return (
      <div className="space-y-5">
        <BackLink />
        <Skeleton className="h-10 w-64" />
        <div className="grid gap-4 lg:grid-cols-[minmax(0,1fr)_340px]">
          <Skeleton className="h-80 rounded-card" />
          <Skeleton className="h-80 rounded-card" />
        </div>
      </div>
    )
  }

  const data = order.data
  const units = data.items.reduce((sum, item) => sum + item.quantity, 0)
  const canConfirm = canOperate && data.status === 'Pending'
  const canCancel = canOperate && data.status !== 'Cancelled'
  const busy = confirm.isPending || cancel.isPending

  return (
    <div className="space-y-5">
      <BackLink />

      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <div className="flex flex-wrap items-center gap-3">
            <h1 className="num text-2xl font-semibold tracking-tight">Pedido #{data.id}</h1>
            <StatusBadge status={data.status} className="text-sm" />
          </div>
          <p className="num mt-1 text-sm text-ink-soft">
            {formatDateTime(data.orderDate)} · {data.items.length} {data.items.length === 1 ? 'item' : 'itens'} ·{' '}
            {formatInteger(units)} {units === 1 ? 'unidade' : 'unidades'}
          </p>
        </div>
        {(canConfirm || canCancel) && (
          <div className="flex flex-wrap gap-2">
            {canCancel && (
              <Button variant="secondary" onClick={() => setDialog('cancel')} disabled={busy}>
                <XCircle /> Cancelar pedido
              </Button>
            )}
            {canConfirm && (
              <Button onClick={() => setDialog('confirm')} disabled={busy}>
                <CheckCircle2 /> Confirmar pedido
              </Button>
            )}
          </div>
        )}
      </div>

      {notice && (
        <p
          role="status"
          className="flex items-center gap-2 rounded-card border border-positive/25 bg-positive-soft p-4 text-sm text-positive"
        >
          <CheckCircle2 className="size-5 shrink-0" aria-hidden />
          {notice}
        </p>
      )}
      {actionError && <ActionAlert error={actionError} onClose={() => setActionError(null)} />}

      <div className="grid gap-4 lg:grid-cols-[minmax(0,1fr)_340px]">
        <Card className="min-w-0 self-start">
          <CardHeader
            title="Itens"
            description={
              data.confirmedAt ? 'Preços registrados na confirmação' : 'Preços de prévia, de quando os itens entraram'
            }
          />
          <div className="overflow-x-auto pt-2">
            <table className="w-full text-sm">
              <thead className="text-xs text-ink-faint">
                <tr>
                  <th scope="col" className="px-5 py-2 text-left font-medium">
                    Produto
                  </th>
                  <th scope="col" className="px-3 py-2 text-right font-medium">
                    Qtd.
                  </th>
                  <th scope="col" className="hidden px-3 py-2 text-right font-medium sm:table-cell">
                    Preço unit.
                  </th>
                  <th scope="col" className="px-5 py-2 text-right font-medium">
                    Total
                  </th>
                </tr>
              </thead>
              <tbody>
                {data.items.map((item) => (
                  <tr key={item.productId} className="border-t border-line/70">
                    <td className="px-5 py-2.5">
                      <p className="font-medium">{item.productName}</p>
                      <p className="num text-xs text-ink-faint">
                        {item.sku}
                        <span className="whitespace-nowrap sm:hidden"> · {formatCurrency(item.unitPrice)} un.</span>
                      </p>
                    </td>
                    <td className="num px-3 py-2.5 text-right">{formatInteger(item.quantity)}</td>
                    <td className="num hidden px-3 py-2.5 text-right text-ink-soft sm:table-cell">
                      {formatCurrency(item.unitPrice)}
                    </td>
                    <td className="num px-5 py-2.5 text-right font-medium">{formatCurrency(item.lineTotal)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </Card>

        <div className="space-y-4">
          <Card>
            <CardHeader title="Resumo" />
            <Totals order={data} />
          </Card>
          <Card>
            <CardHeader title="Cliente" />
            <div className="px-5 py-4 text-sm">
              <p className="font-medium">{data.customerName}</p>
              <p className="num text-ink-faint">{formatDocument(data.customerDocument)}</p>
              <Link
                to={`/pedidos?cliente=${data.customerId}`}
                className="mt-2 inline-block text-xs font-medium text-brand-ink hover:underline"
              >
                Ver pedidos deste cliente
              </Link>
            </div>
          </Card>
          <Card>
            <CardHeader title="Histórico" />
            <Timeline order={data} />
          </Card>
        </div>
      </div>

      {canOperate && (
        <>
          <ConfirmDialog
            open={dialog === 'confirm'}
            title={`Confirmar o pedido #${data.id}?`}
            confirmLabel="Confirmar pedido"
            pending={confirm.isPending}
            onConfirm={() => run('confirm')}
            onClose={() => setDialog(null)}
          >
            <p>
              O estoque de {data.items.length} {data.items.length === 1 ? 'produto' : 'produtos'} (
              {formatInteger(units)} {units === 1 ? 'unidade' : 'unidades'}) será baixado agora.
            </p>
            <p>Os preços vigentes serão registrados e o desconto será recalculado pelo banco.</p>
          </ConfirmDialog>

          <ConfirmDialog
            open={dialog === 'cancel'}
            title={`Cancelar o pedido #${data.id}?`}
            confirmLabel="Cancelar pedido"
            cancelLabel="Manter pedido"
            tone="danger"
            pending={cancel.isPending}
            onConfirm={() => run('cancel')}
            onClose={() => setDialog(null)}
          >
            {data.status === 'Confirmed' ? (
              <p>
                O estoque dos itens será devolvido ({formatInteger(units)} {units === 1 ? 'unidade' : 'unidades'}) e o
                pedido sai dos indicadores de vendas.
              </p>
            ) : (
              <p>O pedido ainda não baixou estoque, então só a situação muda.</p>
            )}
            <p className="font-medium text-ink">Um pedido cancelado não pode ser reaberto.</p>
          </ConfirmDialog>
        </>
      )}
    </div>
  )
}

function BackLink() {
  const location = useLocation()
  const back = (location.state as { back?: string } | null)?.back ?? '/pedidos'
  return (
    <Link to={back} className="inline-flex items-center gap-1 text-sm text-ink-soft hover:text-ink">
      <ArrowLeft className="size-4" aria-hidden /> Pedidos
    </Link>
  )
}
