import { useEffect, useId, useRef, type ReactNode } from 'react'
import { cn } from '@/lib/utils'

export function Modal({
  open,
  title,
  description,
  children,
  footer,
  locked = false,
  onClose,
  className,
}: {
  open: boolean
  title: string
  description?: ReactNode
  children: ReactNode
  footer?: ReactNode
  locked?: boolean
  onClose: () => void
  className?: string
}) {
  const ref = useRef<HTMLDialogElement>(null)
  const titleId = useId()

  useEffect(() => {
    const dialog = ref.current
    if (!dialog) return
    if (open && !dialog.open) dialog.showModal()
    if (!open && dialog.open) dialog.close()
  }, [open])

  return (
    <dialog
      ref={ref}
      aria-labelledby={titleId}
      onCancel={(event) => {
        event.preventDefault()
        if (!locked) onClose()
      }}
      onMouseDown={(event) => {
        if (event.target === ref.current && !locked) onClose()
      }}
      className={cn(
        'm-auto max-h-[calc(100dvh-2rem)] w-[min(440px,calc(100vw-2rem))] overflow-hidden rounded-card border border-line bg-surface p-0 text-ink shadow-xl backdrop:bg-ink/40 open:flex open:flex-col',
        className,
      )}
    >
      <div className="overflow-y-auto p-5">
        <h2 id={titleId} className="text-base font-semibold">
          {title}
        </h2>
        {description && <div className="mt-1 text-sm text-ink-soft">{description}</div>}
        <div className="mt-3">{children}</div>
      </div>
      {footer && (
        <div className="flex shrink-0 justify-end gap-2 border-t border-line bg-surface-muted px-5 py-3">{footer}</div>
      )}
    </dialog>
  )
}
