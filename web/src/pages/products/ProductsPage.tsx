import { AlertTriangle, CheckCircle2, Loader2, PackageX, Pencil, Plus, Power, RotateCcw, Search, X } from 'lucide-react'
import { useCallback, useEffect, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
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
import { formatCurrency, formatInteger } from '@/lib/format'
import { cn } from '@/lib/utils'
import type { Product } from '@/types/api'
import { ProductFormDialog } from './ProductFormDialog'
import { useAllCategories, useProducts, useSetProductActive, type ProductListFilters } from './queries'

const situations = [
  { key: 'todos', label: 'Todos', active: undefined },
  { key: 'ativos', label: 'Ativos', active: true },
  { key: 'inativos', label: 'Inativos', active: false },
] as const

type FilterUpdate = { busca?: string; categoria?: string; situacao?: string; estoque?: string; pagina?: number }

function useProductFilters() {
  const [params, setParams] = useSearchParams()
  const situation = situations.find((s) => s.key === params.get('situacao')) ?? situations[0]
  const page = Number(params.get('pagina'))
  const category = Number(params.get('categoria'))
  const filters: ProductListFilters = {
    search: params.get('busca')?.trim() || undefined,
    categoryId: Number.isInteger(category) && category > 0 ? category : undefined,
    active: situation.active,
    criticalStock: params.get('estoque') === 'critico' ? true : undefined,
    page: Number.isInteger(page) && page > 0 ? page : 1,
  }

  const update = useCallback(
    (next: FilterUpdate) =>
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

function StockLevel({ product, align = 'right' }: { product: Product; align?: 'left' | 'right' }) {
  const empty = product.stockQuantity === 0
  return (
    <div className={cn('flex flex-col', align === 'right' ? 'items-end' : 'items-start')}>
      <span className="num whitespace-nowrap">
        <span className="font-medium">{formatInteger(product.stockQuantity)}</span>
        <span className="text-xs text-ink-faint"> / mín. {formatInteger(product.minStock)}</span>
      </span>
      {product.isStockCritical && (
        <span
          className={cn(
            'mt-0.5 inline-flex items-center gap-1 rounded-full px-1.5 py-px text-[11px] font-medium',
            empty ? 'bg-negative-soft text-negative' : 'bg-warning-soft text-warning',
          )}
        >
          {empty ? <PackageX className="size-3" aria-hidden /> : <AlertTriangle className="size-3" aria-hidden />}
          {empty ? 'Sem estoque' : 'Crítico'}
        </span>
      )}
    </div>
  )
}

function RowActions({ product, onEdit, onToggle }: { product: Product; onEdit: () => void; onToggle: () => void }) {
  return (
    <div className="flex items-center justify-end gap-1">
      <Button variant="ghost" size="sm" onClick={onEdit} className="text-xs">
        <Pencil className="size-3.5!" aria-hidden /> Editar<span className="sr-only"> {product.name}</span>
      </Button>
      <Button variant="ghost" size="sm" onClick={onToggle} className="text-xs">
        {product.active ? (
          <>
            <Power className="size-3.5!" aria-hidden /> Inativar
          </>
        ) : (
          <>
            <RotateCcw className="size-3.5!" aria-hidden /> Reativar
          </>
        )}
        <span className="sr-only"> {product.name}</span>
      </Button>
    </div>
  )
}

export function ProductsPage() {
  const { user } = useAuth()
  const canManage = can(user?.role, 'manageRegistrations')
  const { filters, situation, update, initialSearch } = useProductFilters()
  const [searchText, setSearchText] = useState(initialSearch)
  const debouncedSearch = useDebouncedValue(searchText.trim(), 350)
  const products = useProducts(filters)
  const categories = useAllCategories()
  const setActive = useSetProductActive()

  const [editing, setEditing] = useState<Product | 'new' | null>(null)
  const [toggling, setToggling] = useState<Product | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [toggleError, setToggleError] = useState<string | null>(null)

  useEffect(() => {
    if (debouncedSearch !== (filters.search ?? '')) update({ busca: debouncedSearch })
  }, [debouncedSearch, filters.search, update])

  function startEdit(target: Product | 'new') {
    setNotice(null)
    setEditing(target)
  }

  function startToggle(product: Product) {
    setNotice(null)
    setToggleError(null)
    setToggling(product)
  }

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

  const hasFilters =
    Boolean(filters.search) || situation !== 'todos' || Boolean(filters.categoryId) || Boolean(filters.criticalStock)

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-2xl font-semibold tracking-tight">Produtos</h1>
          <p className="mt-1 text-sm text-ink-soft">O estoque só muda quando um pedido é confirmado ou cancelado.</p>
        </div>
        {canManage && (
          <Button onClick={() => startEdit('new')} disabled={!categories.data}>
            <Plus /> Novo produto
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
          <div className="relative w-full sm:w-72">
            <Search
              className="pointer-events-none absolute left-2.5 top-1/2 size-4 -translate-y-1/2 text-ink-faint"
              aria-hidden
            />
            <label htmlFor="produtos-busca" className="sr-only">
              Buscar produtos
            </label>
            <input
              id="produtos-busca"
              type="search"
              placeholder="Nome ou SKU"
              value={searchText}
              onChange={(e) => setSearchText(e.target.value)}
              className={cn(fieldClass, 'w-full pl-8')}
            />
          </div>
          <label htmlFor="produtos-categoria" className="sr-only">
            Categoria
          </label>
          <select
            id="produtos-categoria"
            value={filters.categoryId ?? ''}
            onChange={(e) => update({ categoria: e.target.value })}
            className={cn(fieldClass, 'w-full sm:w-48')}
          >
            <option value="">Todas as categorias</option>
            {categories.data?.map((c) => (
              <option key={c.id} value={c.id}>
                {c.active ? c.name : `${c.name} (inativa)`}
              </option>
            ))}
          </select>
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
          <button
            type="button"
            aria-pressed={Boolean(filters.criticalStock)}
            onClick={() => update({ estoque: filters.criticalStock ? undefined : 'critico' })}
            className={cn(
              'inline-flex h-9 items-center gap-1.5 rounded-xl border px-3 text-xs font-medium transition-colors',
              filters.criticalStock
                ? 'border-warning/40 bg-warning-soft text-warning'
                : 'border-line text-ink-soft hover:bg-surface-muted hover:text-ink',
            )}
          >
            <AlertTriangle className="size-3.5" aria-hidden /> Estoque crítico
          </button>
          {products.isFetching && !products.isLoading && (
            <Loader2 className="size-4 animate-spin text-brand" aria-label="Atualizando" />
          )}
          {products.data && (
            <p className="num ml-auto text-sm text-ink-faint" aria-live="polite">
              {products.data.totalCount} {products.data.totalCount === 1 ? 'produto' : 'produtos'}
            </p>
          )}
        </div>

        {products.error && !products.data ? (
          <ErrorState error={products.error} onRetry={() => products.refetch()} />
        ) : products.isLoading || !products.data ? (
          <div className="space-y-2 p-4">
            {Array.from({ length: 8 }, (_, i) => (
              <Skeleton key={i} className="h-12" />
            ))}
          </div>
        ) : products.data.items.length === 0 ? (
          <EmptyState className="py-12 text-center">
            {filters.criticalStock && !filters.search && !filters.categoryId
              ? 'Nenhum produto no estoque mínimo ou abaixo.'
              : hasFilters
                ? 'Nenhum produto com esses filtros.'
                : 'Nenhum produto cadastrado ainda.'}
          </EmptyState>
        ) : (
          <>
            <ul className="divide-y divide-line lg:hidden">
              {products.data.items.map((product) => (
                <li key={product.id} className={cn('px-4 py-3', !product.active && 'text-ink-soft')}>
                  <div className="flex items-start justify-between gap-3">
                    <div className="min-w-0">
                      <p className="text-sm font-medium">{product.name}</p>
                      <p className="text-xs text-ink-faint">
                        <span className="font-mono">{product.sku}</span> · {product.categoryName}
                      </p>
                      <p className="num mt-1 text-sm font-medium">{formatCurrency(product.price)}</p>
                      <div className="mt-1.5">
                        <ActiveBadge active={product.active} />
                      </div>
                    </div>
                    <StockLevel product={product} />
                  </div>
                  {canManage && (
                    <div className="-mx-2 mt-2">
                      <RowActions
                        product={product}
                        onEdit={() => startEdit(product)}
                        onToggle={() => startToggle(product)}
                      />
                    </div>
                  )}
                </li>
              ))}
            </ul>

            <div className="hidden overflow-x-auto lg:block">
              <table className="w-full table-fixed text-sm">
                <caption className="sr-only">Produtos</caption>
                <thead className="bg-surface-muted text-xs text-ink-faint">
                  <tr>
                    <th scope="col" className="px-4 py-2.5 text-left font-medium">
                      Produto
                    </th>
                    <th scope="col" className="hidden w-40 px-4 py-2.5 text-left font-medium lg:table-cell">
                      Categoria
                    </th>
                    <th scope="col" className="w-32 px-4 py-2.5 text-right font-medium">
                      Preço
                    </th>
                    <th scope="col" className="w-36 px-4 py-2.5 text-right font-medium">
                      Estoque
                    </th>
                    <th scope="col" className="w-24 px-4 py-2.5 text-left font-medium">
                      Situação
                    </th>
                    {canManage && (
                      <th scope="col" className="w-52 px-4 py-2.5 text-right font-medium">
                        <span className="sr-only">Ações</span>
                      </th>
                    )}
                  </tr>
                </thead>
                <tbody>
                  {products.data.items.map((product) => (
                    <tr key={product.id} className={cn('border-t border-line/70', !product.active && 'text-ink-soft')}>
                      <td className="px-4 py-2.5">
                        <p className="truncate font-medium">{product.name}</p>
                        <p className="truncate text-xs text-ink-faint">
                          <span className="font-mono">{product.sku}</span>
                          <span className="lg:hidden"> · {product.categoryName}</span>
                        </p>
                      </td>
                      <td className="hidden truncate px-4 py-2.5 lg:table-cell">{product.categoryName}</td>
                      <td className="num px-4 py-2.5 text-right">{formatCurrency(product.price)}</td>
                      <td className="px-4 py-2.5">
                        <StockLevel product={product} />
                      </td>
                      <td className="px-4 py-2.5">
                        <ActiveBadge active={product.active} />
                      </td>
                      {canManage && (
                        <td className="px-2 py-1.5">
                          <RowActions
                            product={product}
                            onEdit={() => startEdit(product)}
                            onToggle={() => startToggle(product)}
                          />
                        </td>
                      )}
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            <div className="border-t border-line">
              <Pagination
                page={products.data.page}
                pageSize={products.data.pageSize}
                totalCount={products.data.totalCount}
                totalPages={products.data.totalPages}
                onChange={(pagina) => update({ pagina })}
              />
            </div>
          </>
        )}
      </Card>

      {editing && categories.data && (
        <ProductFormDialog
          key={editing === 'new' ? 'new' : editing.id}
          product={editing === 'new' ? null : editing}
          categories={categories.data}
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
          confirmLabel={toggling?.active ? 'Inativar produto' : 'Reativar produto'}
          tone={toggling?.active ? 'danger' : 'primary'}
          pending={setActive.isPending}
          onConfirm={confirmToggle}
          onClose={() => setToggling(null)}
        >
          {toggling?.active ? (
            <>
              <p>O produto sai da busca de pedidos novos, e pedidos pendentes com ele não poderão ser confirmados.</p>
              <p>O estoque e o histórico de vendas continuam registrados.</p>
            </>
          ) : (
            <p>O produto volta a aparecer na busca de pedidos novos.</p>
          )}
          {toggleError && <p className="text-negative">{toggleError}</p>}
        </ConfirmDialog>
      )}
    </div>
  )
}
