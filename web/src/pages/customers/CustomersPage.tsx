import { CheckCircle2, Loader2, Pencil, Plus, Power, RotateCcw, Search, ShoppingCart, X } from 'lucide-react'
import { useCallback, useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { useAuth } from '@/auth/context'
import { can } from '@/auth/permissions'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'
import { ConfirmDialog } from '@/components/ui/confirm-dialog'
import { EmptyState, ErrorState, Skeleton } from '@/components/ui/feedback'
import { fieldClass } from '@/components/ui/field'
import { Pagination } from '@/components/ui/pagination'
import { useDebouncedValue } from '@/hooks/useDebouncedValue'
import { ApiError } from '@/lib/api'
import { formatDocument } from '@/lib/format'
import { cn } from '@/lib/utils'
import type { Customer } from '@/types/api'
import { CustomerFormDialog } from './CustomerFormDialog'
import { useCustomers, useSetCustomerActive, type CustomerListFilters } from './queries'

const situations = [
  { key: 'todos', label: 'Todos', active: undefined },
  { key: 'ativos', label: 'Ativos', active: true },
  { key: 'inativos', label: 'Inativos', active: false },
] as const

function useCustomerFilters() {
  const [params, setParams] = useSearchParams()
  const situation = situations.find((s) => s.key === params.get('situacao')) ?? situations[0]
  const page = Number(params.get('pagina'))
  const filters: CustomerListFilters = {
    search: params.get('busca')?.trim() || undefined,
    active: situation.active,
    page: Number.isInteger(page) && page > 0 ? page : 1,
  }

  const update = useCallback(
    (next: { busca?: string; situacao?: string; pagina?: number }) =>
      setParams(
        (current) => {
          const merged = new URLSearchParams(current)
          for (const [key, value] of Object.entries(next)) {
            if (value === undefined || value === '' || value === 'todos') merged.delete(key)
            else merged.set(key, String(value))
          }
          if (!('pagina' in next)) merged.delete('pagina')
          return merged
        },
        { replace: true },
      ),
    [setParams],
  )

  return { filters, situation: situation.key, update, initialSearch: params.get('busca') ?? '' }
}

function documentKind(document: string) {
  return document.length === 14 ? 'CNPJ' : 'CPF'
}

function ActiveBadge({ active }: { active: boolean }) {
  return (
    <span
      className={cn(
        'inline-flex items-center rounded-full px-2 py-0.5 text-xs font-medium',
        active ? 'bg-positive-soft text-positive' : 'bg-surface-muted text-ink-soft',
      )}
    >
      {active ? 'Ativo' : 'Inativo'}
    </span>
  )
}

function RowActions({
  customer,
  canManage,
  onEdit,
  onToggle,
}: {
  customer: Customer
  canManage: boolean
  onEdit: () => void
  onToggle: () => void
}) {
  return (
    <div className="flex items-center justify-end gap-1">
      <Link
        to={`/pedidos?cliente=${customer.id}`}
        className="inline-flex h-8 items-center gap-1.5 rounded-lg px-2.5 text-xs font-medium text-ink-soft hover:bg-surface-muted hover:text-ink"
      >
        <ShoppingCart className="size-3.5" aria-hidden /> Pedidos
        <span className="sr-only"> de {customer.name}</span>
      </Link>
      {canManage && (
        <>
          <Button variant="ghost" size="sm" onClick={onEdit} className="text-xs">
            <Pencil className="size-3.5!" aria-hidden /> Editar<span className="sr-only"> {customer.name}</span>
          </Button>
          <Button variant="ghost" size="sm" onClick={onToggle} className="text-xs">
            {customer.active ? (
              <>
                <Power className="size-3.5!" aria-hidden /> Inativar
              </>
            ) : (
              <>
                <RotateCcw className="size-3.5!" aria-hidden /> Reativar
              </>
            )}
            <span className="sr-only"> {customer.name}</span>
          </Button>
        </>
      )}
    </div>
  )
}

export function CustomersPage() {
  const { user } = useAuth()
  const canManage = can(user?.role, 'manageRegistrations')
  const { filters, situation, update, initialSearch } = useCustomerFilters()
  const [searchText, setSearchText] = useState(initialSearch)
  const debouncedSearch = useDebouncedValue(searchText.trim(), 350)
  const customers = useCustomers(filters)
  const setActive = useSetCustomerActive()

  const [editing, setEditing] = useState<Customer | 'new' | null>(null)
  const [toggling, setToggling] = useState<Customer | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [toggleError, setToggleError] = useState<string | null>(null)

  useEffect(() => {
    if (debouncedSearch !== (filters.search ?? '')) update({ busca: debouncedSearch })
  }, [debouncedSearch, filters.search, update])

  function confirmToggle() {
    if (!toggling) return
    const next = !toggling.active
    setToggleError(null)
    setActive.mutate(
      { id: toggling.id, active: next },
      {
        onSuccess: () => {
          setNotice(`${toggling.name} foi ${next ? 'reativado' : 'inativado'}.`)
          setToggling(null)
        },
        onError: (error) =>
          setToggleError(error instanceof ApiError ? error.message : 'Não foi possível concluir. Tente novamente.'),
      },
    )
  }

  const hasFilters = Boolean(filters.search) || situation !== 'todos'

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-2xl font-semibold tracking-tight">Clientes</h1>
          <p className="mt-1 text-sm text-ink-soft">
            Clientes não são excluídos, só inativados, para manter o histórico de pedidos.
          </p>
        </div>
        {canManage && (
          <Button
            onClick={() => {
              setNotice(null)
              setEditing('new')
            }}
          >
            <Plus /> Novo cliente
          </Button>
        )}
      </div>

      {notice && (
        <p
          role="status"
          className="flex items-center gap-2 rounded-card border border-positive/25 bg-positive-soft px-4 py-3 text-sm text-positive"
        >
          <CheckCircle2 className="size-4 shrink-0" aria-hidden />
          <span className="flex-1">{notice}</span>
          <button
            type="button"
            aria-label="Fechar aviso"
            onClick={() => setNotice(null)}
            className="rounded p-0.5 hover:bg-positive/10"
          >
            <X className="size-4" />
          </button>
        </p>
      )}

      <Card>
        <div className="flex flex-wrap items-center gap-3 border-b border-line px-4 py-3">
          <div className="relative w-full sm:w-80">
            <Search
              className="pointer-events-none absolute left-2.5 top-1/2 size-4 -translate-y-1/2 text-ink-faint"
              aria-hidden
            />
            <label htmlFor="clientes-busca" className="sr-only">
              Buscar clientes
            </label>
            <input
              id="clientes-busca"
              type="search"
              placeholder="Nome, e-mail ou CPF/CNPJ"
              value={searchText}
              onChange={(e) => setSearchText(e.target.value)}
              className={cn(fieldClass, 'w-full pl-8')}
            />
          </div>
          <div role="group" aria-label="Situação" className="flex items-center gap-1 rounded-xl border border-line p-1">
            {situations.map((s) => (
              <button
                key={s.key}
                type="button"
                aria-pressed={situation === s.key}
                onClick={() => update({ situacao: s.key })}
                className={cn(
                  'h-7 rounded-lg px-3 text-xs font-medium transition-colors',
                  situation === s.key ? 'bg-brand text-white' : 'text-ink-soft hover:bg-surface-muted hover:text-ink',
                )}
              >
                {s.label}
              </button>
            ))}
          </div>
          {customers.isFetching && !customers.isLoading && (
            <Loader2 className="size-4 animate-spin text-brand" aria-label="Atualizando" />
          )}
          {customers.data && (
            <p className="num ml-auto text-sm text-ink-faint" aria-live="polite">
              {customers.data.totalCount} {customers.data.totalCount === 1 ? 'cliente' : 'clientes'}
            </p>
          )}
        </div>

        {customers.error && !customers.data ? (
          <ErrorState error={customers.error} onRetry={() => customers.refetch()} />
        ) : customers.isLoading || !customers.data ? (
          <div className="space-y-2 p-4">
            {Array.from({ length: 8 }, (_, i) => (
              <Skeleton key={i} className="h-11" />
            ))}
          </div>
        ) : customers.data.items.length === 0 ? (
          <EmptyState className="py-12 text-center">
            {hasFilters ? 'Nenhum cliente com esses filtros.' : 'Nenhum cliente cadastrado ainda.'}
          </EmptyState>
        ) : (
          <>
            <ul className="divide-y divide-line md:hidden">
              {customers.data.items.map((customer) => (
                <li key={customer.id} className="px-4 py-3">
                  <div className="flex items-start justify-between gap-3">
                    <div className="min-w-0">
                      <p className="truncate text-sm font-medium">{customer.name}</p>
                      <p className="num text-xs text-ink-faint">
                        {documentKind(customer.document)} {formatDocument(customer.document)}
                      </p>
                      {customer.email && <p className="truncate text-xs text-ink-soft">{customer.email}</p>}
                      {customer.phone && <p className="num text-xs text-ink-soft">{customer.phone}</p>}
                    </div>
                    <ActiveBadge active={customer.active} />
                  </div>
                  <div className="-mx-2 mt-2">
                    <RowActions
                      customer={customer}
                      canManage={canManage}
                      onEdit={() => setEditing(customer)}
                      onToggle={() => setToggling(customer)}
                    />
                  </div>
                </li>
              ))}
            </ul>

            <div className="hidden overflow-x-auto md:block">
              <table className="w-full table-fixed text-sm">
                <thead className="bg-surface-muted text-xs text-ink-faint">
                  <tr>
                    <th scope="col" className="px-4 py-2.5 text-left font-medium">
                      Nome
                    </th>
                    <th scope="col" className="w-48 px-4 py-2.5 text-left font-medium">
                      Documento
                    </th>
                    <th scope="col" className="hidden px-4 py-2.5 text-left font-medium lg:table-cell">
                      Contato
                    </th>
                    <th scope="col" className="w-24 px-4 py-2.5 text-left font-medium">
                      Situação
                    </th>
                    <th scope="col" className={cn('px-4 py-2.5 text-right font-medium', canManage ? 'w-72' : 'w-32')}>
                      <span className="sr-only">Ações</span>
                    </th>
                  </tr>
                </thead>
                <tbody>
                  {customers.data.items.map((customer) => (
                    <tr
                      key={customer.id}
                      className={cn('border-t border-line/70', !customer.active && 'text-ink-soft')}
                    >
                      <td className="px-4 py-2.5">
                        <p className="truncate font-medium">{customer.name}</p>
                        <p className="truncate text-xs text-ink-faint lg:hidden">{customer.email}</p>
                      </td>
                      <td className="num px-4 py-2.5">
                        <span className="mr-1.5 text-[11px] font-medium text-ink-faint">
                          {documentKind(customer.document)}
                        </span>
                        {formatDocument(customer.document)}
                      </td>
                      <td className="hidden px-4 py-2.5 lg:table-cell">
                        <p className="truncate">{customer.email ?? <span className="text-ink-faint">—</span>}</p>
                        {customer.phone && <p className="num text-xs text-ink-faint">{customer.phone}</p>}
                      </td>
                      <td className="px-4 py-2.5">
                        <ActiveBadge active={customer.active} />
                      </td>
                      <td className="px-2 py-1.5">
                        <RowActions
                          customer={customer}
                          canManage={canManage}
                          onEdit={() => {
                            setNotice(null)
                            setEditing(customer)
                          }}
                          onToggle={() => {
                            setNotice(null)
                            setToggleError(null)
                            setToggling(customer)
                          }}
                        />
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            <div className="border-t border-line">
              <Pagination
                page={customers.data.page}
                pageSize={customers.data.pageSize}
                totalCount={customers.data.totalCount}
                totalPages={customers.data.totalPages}
                onChange={(pagina) => update({ pagina })}
              />
            </div>
          </>
        )}
      </Card>

      {editing && (
        <CustomerFormDialog
          key={editing === 'new' ? 'new' : editing.id}
          customer={editing === 'new' ? null : editing}
          onClose={() => setEditing(null)}
          onSaved={(saved, created) => {
            setEditing(null)
            setNotice(created ? `${saved.name} foi cadastrado.` : `Dados de ${saved.name} atualizados.`)
          }}
        />
      )}

      {canManage && (
        <ConfirmDialog
          open={toggling !== null}
          title={toggling?.active ? `Inativar ${toggling?.name}?` : `Reativar ${toggling?.name}?`}
          confirmLabel={toggling?.active ? 'Inativar cliente' : 'Reativar cliente'}
          tone={toggling?.active ? 'danger' : 'primary'}
          pending={setActive.isPending}
          onConfirm={confirmToggle}
          onClose={() => setToggling(null)}
        >
          {toggling?.active ? (
            <>
              <p>O cliente não poderá receber pedidos novos, e pedidos pendentes dele não poderão ser confirmados.</p>
              <p>O histórico de pedidos e os indicadores de vendas continuam com ele.</p>
            </>
          ) : (
            <p>O cliente volta a poder receber pedidos.</p>
          )}
          {toggleError && <p className="text-negative">{toggleError}</p>}
        </ConfirmDialog>
      )}
    </div>
  )
}
