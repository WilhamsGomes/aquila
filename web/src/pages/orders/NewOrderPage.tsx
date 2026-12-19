import { AlertTriangle, ArrowLeft, Loader2, Minus, PackageSearch, Plus, Trash2, User, X } from 'lucide-react'
import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { Button } from '@/components/ui/button'
import { Card, CardHeader } from '@/components/ui/card'
import { SearchSelect } from '@/components/ui/search-select'
import { formatCurrency, formatDocument, formatInteger } from '@/lib/format'
import { cn } from '@/lib/utils'
import type { Customer, Product } from '@/types/api'
import { describeOrderError, type ActionError } from './errors'
import { FIVE_PERCENT_THRESHOLD, previewTotals, TEN_PERCENT_THRESHOLD } from './pricing'
import { searchCustomers, searchProducts, useConfirmOrder, useCreateOrder } from './queries'

const MAX_QUANTITY = 10000
const MAX_ITEMS = 100

interface Line {
  product: Product
  quantity: number
}

function QuantityInput({
  value,
  onChange,
  label,
}: {
  value: number
  onChange: (value: number) => void
  label: string
}) {
  const clamp = (n: number) => Math.min(Math.max(Math.trunc(n) || 1, 1), MAX_QUANTITY)
  return (
    <div className="inline-flex items-center rounded-lg border border-line bg-surface">
      <button
        type="button"
        aria-label={`Diminuir ${label}`}
        onClick={() => onChange(clamp(value - 1))}
        disabled={value <= 1}
        className="grid size-8 place-items-center text-ink-soft hover:text-ink disabled:opacity-40"
      >
        <Minus className="size-3.5" />
      </button>
      <input
        type="number"
        inputMode="numeric"
        min={1}
        max={MAX_QUANTITY}
        aria-label={`Quantidade de ${label}`}
        value={value}
        onChange={(e) => onChange(clamp(Number(e.target.value)))}
        className="num h-8 w-14 border-x border-line bg-transparent text-center text-sm outline-none [appearance:textfield] focus:bg-brand-soft [&::-webkit-inner-spin-button]:appearance-none"
      />
      <button
        type="button"
        aria-label={`Aumentar ${label}`}
        onClick={() => onChange(clamp(value + 1))}
        disabled={value >= MAX_QUANTITY}
        className="grid size-8 place-items-center text-ink-soft hover:text-ink disabled:opacity-40"
      >
        <Plus className="size-3.5" />
      </button>
    </div>
  )
}

function DiscountHint({ subtotal }: { subtotal: number }) {
  if (subtotal <= 0) return null
  if (subtotal >= TEN_PERCENT_THRESHOLD)
    return <p className="text-xs text-positive">Desconto máximo de 10% aplicado.</p>
  const next = subtotal >= FIVE_PERCENT_THRESHOLD ? TEN_PERCENT_THRESHOLD : FIVE_PERCENT_THRESHOLD
  const rate = next === TEN_PERCENT_THRESHOLD ? 10 : 5
  return (
    <p className="text-xs text-ink-faint">
      Faltam <span className="num font-medium text-ink-soft">{formatCurrency(next - subtotal)}</span> para {rate}% de
      desconto.
    </p>
  )
}

export function NewOrderPage() {
  const navigate = useNavigate()
  const create = useCreateOrder()
  const confirm = useConfirmOrder()
  const [customer, setCustomer] = useState<Customer | null>(null)
  const [lines, setLines] = useState<Line[]>([])
  const [error, setError] = useState<ActionError | null>(null)
  const [submitted, setSubmitted] = useState(false)

  const totals = previewTotals(lines.map((line) => ({ price: line.product.price, quantity: line.quantity })))
  const units = lines.reduce((sum, line) => sum + line.quantity, 0)
  const shortages = lines.filter((line) => line.quantity > line.product.stockQuantity)
  const busy = create.isPending || confirm.isPending
  const missingCustomer = submitted && !customer
  const missingItems = submitted && lines.length === 0

  function addProduct(product: Product) {
    setError(null)
    setLines((current) => {
      const existing = current.find((line) => line.product.id === product.id)
      if (existing) {
        return current.map((line) =>
          line.product.id === product.id ? { ...line, quantity: Math.min(line.quantity + 1, MAX_QUANTITY) } : line,
        )
      }
      return [...current, { product, quantity: 1 }]
    })
  }

  function submit(andConfirm: boolean) {
    setSubmitted(true)
    setError(null)
    if (!customer || lines.length === 0) return

    create.mutate(
      {
        customerId: customer.id,
        items: lines.map((line) => ({ productId: line.product.id, quantity: line.quantity })),
      },
      {
        onError: (err) => setError(describeOrderError(err)),
        onSuccess: (order) => {
          if (!andConfirm) {
            navigate(`/pedidos/${order.id}`, {
              replace: true,
              state: { notice: 'Pedido criado como pendente. O estoque ainda não foi baixado.' },
            })
            return
          }
          confirm.mutate(order.id, {
            onSuccess: () =>
              navigate(`/pedidos/${order.id}`, {
                replace: true,
                state: { notice: 'Pedido criado e confirmado. O estoque dos itens foi baixado.' },
              }),
            onError: (err) =>
              navigate(`/pedidos/${order.id}`, {
                replace: true,
                state: {
                  error: {
                    ...describeOrderError(err),
                    title: `Pedido criado, mas não confirmado: ${describeOrderError(err).title.toLowerCase()}`,
                  },
                },
              }),
          })
        },
      },
    )
  }

  return (
    <div className="space-y-5">
      <Link to="/pedidos" className="inline-flex items-center gap-1 text-sm text-ink-soft hover:text-ink">
        <ArrowLeft className="size-4" aria-hidden /> Pedidos
      </Link>

      <div>
        <h1 className="text-2xl font-semibold tracking-tight">Novo pedido</h1>
        <p className="mt-1 text-sm text-ink-soft">
          O pedido nasce pendente. O estoque só é baixado quando ele for confirmado.
        </p>
      </div>

      {error && (
        <div
          role="alert"
          className="flex items-start gap-3 rounded-card border border-negative/25 bg-negative-soft p-4"
        >
          <AlertTriangle className="mt-0.5 size-5 shrink-0 text-negative" aria-hidden />
          <div className="text-sm">
            <p className="font-semibold text-negative">{error.title}</p>
            <p className="mt-0.5">{error.detail}</p>
          </div>
        </div>
      )}

      <div className="grid gap-4 lg:grid-cols-[minmax(0,1fr)_340px]">
        <div className="min-w-0 space-y-4">
          <Card>
            <CardHeader title="Cliente" description="Somente clientes ativos podem receber pedidos" />
            <div className="px-5 pb-5 pt-3">
              {customer ? (
                <div className="flex items-center justify-between gap-3 rounded-lg border border-line bg-surface-muted px-3 py-2.5">
                  <div className="flex min-w-0 items-center gap-3">
                    <span className="grid size-9 shrink-0 place-items-center rounded-full bg-brand-soft text-brand-ink">
                      <User className="size-4" aria-hidden />
                    </span>
                    <div className="min-w-0">
                      <p className="truncate text-sm font-medium">{customer.name}</p>
                      <p className="num truncate text-xs text-ink-faint">
                        {formatDocument(customer.document)}
                        {customer.email && ` · ${customer.email}`}
                      </p>
                    </div>
                  </div>
                  <Button variant="ghost" size="sm" onClick={() => setCustomer(null)}>
                    <X /> Trocar
                  </Button>
                </div>
              ) : (
                <>
                  <label htmlFor="novo-pedido-cliente" className="sr-only">
                    Cliente
                  </label>
                  <SearchSelect<Customer>
                    id="novo-pedido-cliente"
                    queryKey="new-order-customers"
                    fetchOptions={(search) => searchCustomers(search, true)}
                    getKey={(c) => c.id}
                    onSelect={setCustomer}
                    placeholder="Buscar por nome, e-mail ou CPF/CNPJ"
                    emptyText="Nenhum cliente ativo encontrado."
                    autoFocus
                    renderOption={(c) => (
                      <div className="min-w-0">
                        <p className="truncate font-medium">{c.name}</p>
                        <p className="num truncate text-xs text-ink-faint">{formatDocument(c.document)}</p>
                      </div>
                    )}
                  />
                  {missingCustomer && <p className="mt-2 text-xs text-negative">Escolha o cliente do pedido.</p>}
                </>
              )}
            </div>
          </Card>

          <Card>
            <CardHeader
              title="Itens"
              description={
                lines.length > 0
                  ? `${lines.length} ${lines.length === 1 ? 'produto' : 'produtos'} · ${formatInteger(units)} ${units === 1 ? 'unidade' : 'unidades'}`
                  : 'Busque produtos ativos pelo nome ou SKU'
              }
            />
            <div className="px-5 pt-3">
              <label htmlFor="novo-pedido-produto" className="sr-only">
                Adicionar produto
              </label>
              <SearchSelect<Product>
                id="novo-pedido-produto"
                queryKey="new-order-products"
                fetchOptions={searchProducts}
                getKey={(p) => p.id}
                onSelect={addProduct}
                clearOnSelect
                placeholder="Adicionar produto por nome ou SKU"
                emptyText="Nenhum produto ativo encontrado."
                disabledReason={() => (lines.length >= MAX_ITEMS ? `Limite de ${MAX_ITEMS} itens por pedido` : null)}
                renderOption={(p) => (
                  <div className="flex items-center justify-between gap-3">
                    <div className="min-w-0">
                      <p className="truncate font-medium">{p.name}</p>
                      <p className="text-xs text-ink-faint">
                        {p.sku} · {p.categoryName}
                      </p>
                    </div>
                    <div className="shrink-0 text-right">
                      <p className="num font-medium">{formatCurrency(p.price)}</p>
                      <p
                        className={cn(
                          'num text-xs',
                          p.stockQuantity === 0
                            ? 'text-negative'
                            : p.isStockCritical
                              ? 'text-warning'
                              : 'text-ink-faint',
                        )}
                      >
                        {formatInteger(p.stockQuantity)} em estoque
                      </p>
                    </div>
                  </div>
                )}
              />
            </div>

            {lines.length === 0 ? (
              <div
                className={cn(
                  'mx-5 my-4 flex flex-col items-center gap-2 rounded-lg border border-dashed py-8 text-center text-sm',
                  missingItems ? 'border-negative/40 text-negative' : 'border-line-strong text-ink-faint',
                )}
              >
                <PackageSearch className="size-6" aria-hidden />
                {missingItems ? 'Adicione ao menos um produto.' : 'Nenhum produto adicionado.'}
              </div>
            ) : (
              <ul className="mt-3 divide-y divide-line border-t border-line">
                {lines.map((line) => {
                  const short = line.quantity > line.product.stockQuantity
                  return (
                    <li key={line.product.id} className="flex flex-wrap items-center gap-x-4 gap-y-2 px-5 py-3">
                      <div className="min-w-0 flex-1 basis-48">
                        <p className="truncate text-sm font-medium">{line.product.name}</p>
                        <p className="num text-xs text-ink-faint">
                          {line.product.sku} · {formatCurrency(line.product.price)} un.
                        </p>
                        {short && (
                          <p className="mt-0.5 flex items-center gap-1 text-xs text-warning">
                            <AlertTriangle className="size-3.5" aria-hidden />
                            {line.product.stockQuantity === 0
                              ? 'Sem estoque.'
                              : `Só ${formatInteger(line.product.stockQuantity)} em estoque.`}{' '}
                            A confirmação vai falhar.
                          </p>
                        )}
                      </div>
                      <div className="flex w-full items-center gap-3 sm:w-auto">
                        <QuantityInput
                          label={line.product.name}
                          value={line.quantity}
                          onChange={(quantity) =>
                            setLines((current) =>
                              current.map((l) => (l.product.id === line.product.id ? { ...l, quantity } : l)),
                            )
                          }
                        />
                        <p className="num flex-1 text-right text-sm font-medium sm:w-28 sm:flex-none">
                          {formatCurrency(line.product.price * line.quantity)}
                        </p>
                        <Button
                          variant="ghost"
                          size="icon"
                          aria-label={`Remover ${line.product.name}`}
                          onClick={() => setLines((current) => current.filter((l) => l.product.id !== line.product.id))}
                        >
                          <Trash2 />
                        </Button>
                      </div>
                    </li>
                  )
                })}
              </ul>
            )}
          </Card>
        </div>

        <Card className="self-start lg:sticky lg:top-20">
          <CardHeader title="Resumo" description="Prévia; o valor oficial é calculado na confirmação" />
          <dl className="space-y-2 px-5 py-4 text-sm">
            <div className="flex justify-between gap-3">
              <dt className="text-ink-soft">Subtotal</dt>
              <dd className="num">{formatCurrency(totals.subtotal)}</dd>
            </div>
            <div className="flex justify-between gap-3">
              <dt className="text-ink-soft">Desconto{totals.rate > 0 && ` (${totals.rate}%)`}</dt>
              <dd className={cn('num', totals.discount > 0 && 'text-positive')}>
                {totals.discount > 0 ? `− ${formatCurrency(totals.discount)}` : formatCurrency(0)}
              </dd>
            </div>
            <div className="flex justify-between gap-3 border-t border-line pt-2 text-base font-semibold">
              <dt>Total</dt>
              <dd className="num">{formatCurrency(totals.total)}</dd>
            </div>
            <DiscountHint subtotal={totals.subtotal} />
          </dl>
          <div className="space-y-2 border-t border-line px-5 py-4">
            {shortages.length > 0 && (
              <p id="aviso-estoque" className="flex items-start gap-1.5 pb-1 text-xs text-warning">
                <AlertTriangle className="mt-px size-3.5 shrink-0" aria-hidden />
                {shortages.length === 1 ? 'Um item excede' : `${shortages.length} itens excedem`} o estoque atual. Dá
                para criar pendente, mas não confirmar.
              </p>
            )}
            <Button
              className="w-full"
              onClick={() => submit(true)}
              disabled={busy || shortages.length > 0}
              aria-describedby={shortages.length > 0 ? 'aviso-estoque' : undefined}
            >
              {busy && <Loader2 className="animate-spin" />}
              Criar e confirmar
            </Button>
            <Button variant="secondary" className="w-full" onClick={() => submit(false)} disabled={busy}>
              Criar como pendente
            </Button>
          </div>
        </Card>
      </div>
    </div>
  )
}
