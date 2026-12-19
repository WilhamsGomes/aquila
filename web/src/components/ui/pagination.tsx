import { ChevronLeft, ChevronRight } from 'lucide-react'
import { formatInteger } from '@/lib/format'
import { Button } from './button'

export function Pagination({
  page,
  pageSize,
  totalCount,
  totalPages,
  onChange,
}: {
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
  onChange: (page: number) => void
}) {
  if (totalCount === 0) return null
  const first = (page - 1) * pageSize + 1
  const last = Math.min(page * pageSize, totalCount)

  return (
    <nav aria-label="Paginação" className="flex items-center justify-between gap-3 px-4 py-3 text-sm">
      <p className="num text-ink-soft">
        {formatInteger(first)}–{formatInteger(last)} de {formatInteger(totalCount)}
      </p>
      <div className="flex items-center gap-1">
        <Button
          variant="secondary"
          size="icon"
          aria-label="Página anterior"
          disabled={page <= 1}
          onClick={() => onChange(page - 1)}
        >
          <ChevronLeft />
        </Button>
        <span className="num px-2 text-ink-soft">
          {page} / {Math.max(totalPages, 1)}
        </span>
        <Button
          variant="secondary"
          size="icon"
          aria-label="Próxima página"
          disabled={page >= totalPages}
          onClick={() => onChange(page + 1)}
        >
          <ChevronRight />
        </Button>
      </div>
    </nav>
  )
}
