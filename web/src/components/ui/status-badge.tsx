import { CheckCircle2, Clock, XCircle } from 'lucide-react'
import { cn } from '@/lib/utils'
import type { OrderStatus } from '@/types/api'

const statusLabel: Record<OrderStatus, string> = {
  Pending: 'Pendente',
  Confirmed: 'Confirmado',
  Cancelled: 'Cancelado',
}

const styles: Record<OrderStatus, { className: string; icon: typeof Clock }> = {
  Pending: { className: 'bg-warning-soft text-warning', icon: Clock },
  Confirmed: { className: 'bg-positive-soft text-positive', icon: CheckCircle2 },
  Cancelled: { className: 'bg-surface-muted text-ink-soft', icon: XCircle },
}

export function StatusBadge({ status, className }: { status: OrderStatus; className?: string }) {
  const { className: tone, icon: Icon } = styles[status]
  return (
    <span
      className={cn(
        'inline-flex items-center gap-1 rounded-full px-2 py-0.5 text-xs font-medium whitespace-nowrap',
        tone,
        className,
      )}
    >
      <Icon className="size-3.5" aria-hidden />
      {statusLabel[status]}
    </span>
  )
}
