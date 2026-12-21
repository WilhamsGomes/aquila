import { ChevronDown, Download, Loader2 } from 'lucide-react'
import { useEffect, useId, useRef, useState, type KeyboardEvent } from 'react'
import { Button } from '@/components/ui/button'
import { buildQuery, download } from '@/lib/api'
import type { DashboardFilters } from './filters'

const exports = [
  { key: 'product', path: 'sales-by-product', file: 'vendas-por-produto', label: 'Vendas por produto', hint: 'SKU, categoria, unidades e valores' },
  { key: 'customer', path: 'sales-by-customer', file: 'vendas-por-cliente', label: 'Vendas por cliente', hint: 'Documento, pedidos, unidades e valores' },
  { key: 'order', path: 'sales-by-order', file: 'vendas-por-pedido', label: 'Vendas por pedido', hint: 'Data, cliente, itens e valores' },
] as const

type ExportKey = (typeof exports)[number]['key']

export function ExportMenu({ filters }: { filters: DashboardFilters }) {
  const [open, setOpen] = useState(false)
  const [busy, setBusy] = useState<ExportKey | null>(null)
  const [error, setError] = useState<string | null>(null)
  const rootRef = useRef<HTMLDivElement>(null)
  const triggerRef = useRef<HTMLButtonElement>(null)
  const menuRef = useRef<HTMLDivElement>(null)
  const menuId = useId()

  useEffect(() => {
    if (!open) return
    menuRef.current?.querySelector<HTMLButtonElement>('[role="menuitem"]')?.focus()
    function handlePointer(event: PointerEvent) {
      if (!rootRef.current?.contains(event.target as Node)) setOpen(false)
    }
    document.addEventListener('pointerdown', handlePointer)
    return () => document.removeEventListener('pointerdown', handlePointer)
  }, [open])

  function close() {
    setOpen(false)
    triggerRef.current?.focus()
  }

  function handleMenuKeyDown(event: KeyboardEvent) {
    if (event.key === 'Escape' || event.key === 'Tab') {
      event.preventDefault()
      close()
      return
    }
    if (event.key !== 'ArrowDown' && event.key !== 'ArrowUp') return
    event.preventDefault()
    const items = [...(menuRef.current?.querySelectorAll<HTMLButtonElement>('[role="menuitem"]') ?? [])]
    const index = items.indexOf(document.activeElement as HTMLButtonElement)
    const step = event.key === 'ArrowDown' ? 1 : -1
    items[(index + step + items.length) % items.length]?.focus()
  }

  async function handleExport(item: (typeof exports)[number]) {
    close()
    setBusy(item.key)
    setError(null)
    try {
      const query = buildQuery({ from: filters.from, to: filters.to, categoryId: filters.categoryId })
      await download(`/api/dashboard/${item.path}/export${query}`, `${item.file}_${filters.from}_${filters.to}.csv`)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Não foi possível exportar.')
    } finally {
      setBusy(null)
    }
  }

  return (
    <div ref={rootRef} className="relative flex flex-col items-end gap-1">
      <Button
        ref={triggerRef}
        variant="secondary"
        size="sm"
        aria-haspopup="menu"
        aria-expanded={open}
        aria-controls={open ? menuId : undefined}
        disabled={busy !== null}
        onClick={() => setOpen((value) => !value)}
      >
        {busy ? <Loader2 className="animate-spin" aria-hidden /> : <Download aria-hidden />}
        {busy ? 'Exportando…' : 'Exportar CSV'}
        <ChevronDown className="text-ink-faint" aria-hidden />
      </Button>

      {open && (
        <div
          ref={menuRef}
          id={menuId}
          role="menu"
          aria-label="Exportar CSV"
          onKeyDown={handleMenuKeyDown}
          className="absolute right-0 top-full z-20 mt-1.5 w-72 rounded-xl border border-line bg-surface p-1.5 shadow-lg"
        >
          {exports.map((item) => (
            <button
              key={item.key}
              type="button"
              role="menuitem"
              tabIndex={-1}
              onClick={() => handleExport(item)}
              className="flex w-full flex-col items-start rounded-lg px-3 py-2 text-left outline-none hover:bg-surface-muted focus-visible:bg-surface-muted"
            >
              <span className="text-sm font-medium text-ink">{item.label}</span>
              <span className="text-xs text-ink-faint">{item.hint}</span>
            </button>
          ))}
          <p className="mt-1 border-t border-line px-3 pb-1 pt-2 text-[11px] text-ink-faint">
            Usa o período e a categoria filtrados no painel.
          </p>
        </div>
      )}

      {error && (
        <p role="alert" className="max-w-72 text-right text-xs text-negative">
          {error}
        </p>
      )}
    </div>
  )
}
