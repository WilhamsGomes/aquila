import { useQuery } from '@tanstack/react-query'
import { Loader2, Search } from 'lucide-react'
import { useId, useRef, useState, type ReactNode } from 'react'
import { useDebouncedValue } from '@/hooks/useDebouncedValue'
import { cn } from '@/lib/utils'
import { fieldClass } from './field'

export function SearchSelect<T>({
  id,
  queryKey,
  fetchOptions,
  getKey,
  renderOption,
  disabledReason,
  onSelect,
  placeholder,
  emptyText = 'Nada encontrado.',
  clearOnSelect = false,
  autoFocus,
  className,
}: {
  id?: string
  queryKey: string
  fetchOptions: (search: string) => Promise<T[]>
  getKey: (option: T) => string | number
  renderOption: (option: T) => ReactNode
  disabledReason?: (option: T) => string | null
  onSelect: (option: T) => void
  placeholder: string
  emptyText?: string
  clearOnSelect?: boolean
  autoFocus?: boolean
  className?: string
}) {
  const generatedId = useId()
  const inputId = id ?? generatedId
  const listId = `${inputId}-lista`
  const [text, setText] = useState('')
  const [open, setOpen] = useState(false)
  const [highlight, setHighlight] = useState(0)
  const inputRef = useRef<HTMLInputElement>(null)
  const search = useDebouncedValue(text.trim(), 250)

  const query = useQuery({
    queryKey: ['search-select', queryKey, search],
    queryFn: () => fetchOptions(search),
    enabled: open,
    staleTime: 15_000,
  })
  const options = query.data ?? []

  function choose(option: T) {
    if (disabledReason?.(option)) return
    onSelect(option)
    setOpen(false)
    setHighlight(0)
    if (clearOnSelect) {
      setText('')
      inputRef.current?.focus()
    }
  }

  function handleKeyDown(event: React.KeyboardEvent<HTMLInputElement>) {
    if (event.key === 'ArrowDown') {
      event.preventDefault()
      setOpen(true)
      setHighlight((h) => Math.min(h + 1, Math.max(options.length - 1, 0)))
    } else if (event.key === 'ArrowUp') {
      event.preventDefault()
      setHighlight((h) => Math.max(h - 1, 0))
    } else if (event.key === 'Enter') {
      if (open && options[highlight]) {
        event.preventDefault()
        choose(options[highlight])
      }
    } else if (event.key === 'Escape') {
      setOpen(false)
    }
  }

  const activeOption = open && options[highlight] ? `${listId}-${getKey(options[highlight])}` : undefined

  return (
    <div className={cn('relative', className)}>
      <Search
        className="pointer-events-none absolute left-2.5 top-1/2 size-4 -translate-y-1/2 text-ink-faint"
        aria-hidden
      />
      <input
        ref={inputRef}
        id={inputId}
        type="text"
        role="combobox"
        aria-expanded={open}
        aria-controls={listId}
        aria-autocomplete="list"
        aria-activedescendant={activeOption}
        autoComplete="off"
        autoFocus={autoFocus}
        placeholder={placeholder}
        value={text}
        onChange={(e) => {
          setText(e.target.value)
          setOpen(true)
          setHighlight(0)
        }}
        onFocus={() => setOpen(true)}
        onBlur={() => window.setTimeout(() => setOpen(false), 120)}
        onKeyDown={handleKeyDown}
        className={cn(fieldClass, 'h-10 w-full pl-8')}
      />
      {open && (
        <ul
          id={listId}
          role="listbox"
          className="absolute inset-x-0 top-full z-20 mt-1 max-h-72 overflow-auto rounded-lg border border-line bg-surface py-1 shadow-lg shadow-ink/5"
        >
          {query.isLoading ? (
            <li className="flex items-center gap-2 px-3 py-2 text-sm text-ink-faint">
              <Loader2 className="size-4 animate-spin" aria-hidden /> Buscando...
            </li>
          ) : query.error ? (
            <li className="px-3 py-2 text-sm text-negative">Não foi possível buscar agora.</li>
          ) : options.length === 0 ? (
            <li className="px-3 py-2 text-sm text-ink-faint">{emptyText}</li>
          ) : (
            options.map((option, index) => {
              const reason = disabledReason?.(option) ?? null
              return (
                <li
                  key={getKey(option)}
                  id={`${listId}-${getKey(option)}`}
                  role="option"
                  aria-selected={index === highlight}
                  aria-disabled={reason !== null}
                  title={reason ?? undefined}
                  onMouseDown={(e) => e.preventDefault()}
                  onMouseEnter={() => setHighlight(index)}
                  onClick={() => choose(option)}
                  className={cn(
                    'cursor-pointer px-3 py-2 text-sm',
                    index === highlight && 'bg-brand-soft',
                    reason !== null && 'cursor-not-allowed opacity-50',
                  )}
                >
                  {renderOption(option)}
                </li>
              )
            })
          )}
        </ul>
      )}
    </div>
  )
}
