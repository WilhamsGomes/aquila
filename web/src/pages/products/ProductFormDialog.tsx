import { AlertTriangle, Loader2 } from 'lucide-react'
import { useState, type FormEvent } from 'react'
import { Button } from '@/components/ui/button'
import { fieldClass } from '@/components/ui/field'
import { FormField } from '@/components/ui/form-field'
import { Modal } from '@/components/ui/modal'
import { ApiError } from '@/lib/api'
import { formatInteger } from '@/lib/format'
import { formatMoneyInput, maskMoney, onlyDigits, parseMoney } from '@/lib/masks'
import { cn } from '@/lib/utils'
import type { Category, Product } from '@/types/api'
import { useSaveProduct } from './queries'

type Field = 'categoryId' | 'sku' | 'name' | 'price' | 'stockQuantity' | 'minStock'
type Errors = Partial<Record<Field, string>>
type Values = Record<Field, string>

const fieldOrder: Field[] = ['categoryId', 'sku', 'name', 'price', 'stockQuantity', 'minStock']
const maxStock = 2_147_483_647

function validate(values: Values, creating: boolean): Errors {
  const errors: Errors = {}
  const sku = values.sku.trim()
  const name = values.name.trim()

  if (!values.categoryId) errors.categoryId = 'Escolha a categoria.'

  if (!sku) errors.sku = 'Informe o SKU.'
  else if (sku.length > 50) errors.sku = 'Use no máximo 50 caracteres.'

  if (!name) errors.name = 'Informe o nome.'
  else if (name.length > 150) errors.name = 'Use no máximo 150 caracteres.'

  if (parseMoney(values.price) <= 0) errors.price = 'Informe um preço maior que zero.'

  if (creating) {
    if (values.stockQuantity === '') errors.stockQuantity = 'Informe o estoque inicial, mesmo que seja 0.'
    else if (Number(values.stockQuantity) > maxStock) errors.stockQuantity = 'Quantidade alta demais.'
  }

  if (values.minStock === '') errors.minStock = 'Informe o estoque mínimo, mesmo que seja 0.'
  else if (Number(values.minStock) > maxStock) errors.minStock = 'Quantidade alta demais.'

  return errors
}

function serverErrors(error: unknown): { fields: Errors; general: string | null } {
  if (!(error instanceof ApiError)) return { fields: {}, general: 'Não foi possível salvar agora. Tente novamente.' }
  const message = error.message
  if (error.status === 409 && /sku/i.test(message)) return { fields: { sku: message }, general: null }
  if (error.status === 422 && /categoria/i.test(message)) return { fields: { categoryId: message }, general: null }
  const fields: Errors = {}
  for (const [key, messages] of Object.entries(error.problem.errors ?? {})) {
    const field = key.charAt(0).toLowerCase() + key.slice(1)
    if ((fieldOrder as string[]).includes(field)) fields[field as Field] = messages[0]
  }
  return Object.keys(fields).length > 0 ? { fields, general: null } : { fields, general: message }
}

export function ProductFormDialog({
  product,
  categories,
  onClose,
  onSaved,
}: {
  product: Product | null
  categories: Category[]
  onClose: () => void
  onSaved: (product: Product, created: boolean) => void
}) {
  const creating = !product
  const save = useSaveProduct()
  const [values, setValues] = useState<Values>({
    categoryId: product ? String(product.categoryId) : '',
    sku: product?.sku ?? '',
    name: product?.name ?? '',
    price: product ? formatMoneyInput(product.price) : '',
    stockQuantity: '0',
    minStock: product ? String(product.minStock) : '0',
  })
  const [errors, setErrors] = useState<Errors>({})
  const [general, setGeneral] = useState<string | null>(null)
  const [touched, setTouched] = useState(false)

  const options = categories.filter((c) => c.active || c.id === product?.categoryId)

  function change(field: Field, value: string) {
    const next = { ...values, [field]: value }
    setValues(next)
    if (touched) setErrors(validate(next, creating))
    else if (errors[field]) setErrors({ ...errors, [field]: undefined })
  }

  function focusFirst(found: Errors) {
    const first = fieldOrder.find((f) => found[f])
    if (first) document.getElementById(`produto-${first}`)?.focus()
  }

  function submit(event: FormEvent) {
    event.preventDefault()
    setTouched(true)
    setGeneral(null)
    const found = validate(values, creating)
    setErrors(found)
    if (Object.keys(found).length > 0) return focusFirst(found)

    save.mutate(
      {
        id: product?.id,
        input: {
          categoryId: Number(values.categoryId),
          sku: values.sku.trim().toUpperCase(),
          name: values.name.trim(),
          price: parseMoney(values.price),
          minStock: Number(values.minStock),
          ...(creating && { stockQuantity: Number(values.stockQuantity) }),
        },
      },
      {
        onSuccess: (saved) => onSaved(saved, creating),
        onError: (error) => {
          const result = serverErrors(error)
          setErrors(result.fields)
          setGeneral(result.general)
          focusFirst(result.fields)
        },
      },
    )
  }

  const input = (field: Field) => ({
    id: `produto-${field}`,
    'aria-invalid': Boolean(errors[field]),
    'aria-describedby': errors[field] ? `produto-${field}-erro` : undefined,
    className: cn(
      fieldClass,
      'h-10 w-full',
      errors[field] && 'border-negative focus:border-negative focus:ring-negative/15',
    ),
  })

  const integerProps = (field: 'stockQuantity' | 'minStock') => ({
    ...input(field),
    type: 'text',
    inputMode: 'numeric' as const,
    autoComplete: 'off',
    value: values[field],
    onChange: (e: React.ChangeEvent<HTMLInputElement>) => change(field, onlyDigits(e.target.value).slice(0, 10)),
    className: cn(input(field).className, 'num'),
  })

  return (
    <Modal
      open
      title={creating ? 'Novo produto' : 'Editar produto'}
      description={product ? `${product.sku} · ${product.name}` : undefined}
      locked={save.isPending}
      onClose={onClose}
      className="w-[min(520px,calc(100vw-2rem))]"
      footer={
        <>
          <Button variant="secondary" onClick={onClose} disabled={save.isPending}>
            Cancelar
          </Button>
          <Button type="submit" form="produto-form" disabled={save.isPending}>
            {save.isPending && <Loader2 className="animate-spin" />}
            {creating ? 'Cadastrar produto' : 'Salvar alterações'}
          </Button>
        </>
      }
    >
      <form id="produto-form" onSubmit={submit} noValidate className="space-y-4">
        {general && (
          <p
            role="alert"
            className="flex items-start gap-2 rounded-lg bg-negative-soft px-3 py-2 text-sm text-negative"
          >
            <AlertTriangle className="mt-0.5 size-4 shrink-0" aria-hidden />
            {general}
          </p>
        )}

        <FormField id="produto-name" label="Nome" error={errors.name}>
          <input
            {...input('name')}
            type="text"
            maxLength={150}
            autoFocus
            autoComplete="off"
            value={values.name}
            onChange={(e) => change('name', e.target.value)}
          />
        </FormField>

        <div className="grid gap-4 sm:grid-cols-2">
          <FormField id="produto-sku" label="SKU" hint="Código único, gravado em maiúsculas." error={errors.sku}>
            <input
              {...input('sku')}
              type="text"
              maxLength={50}
              autoComplete="off"
              spellCheck={false}
              value={values.sku}
              onChange={(e) => change('sku', e.target.value.toUpperCase())}
              className={cn(input('sku').className, 'font-mono uppercase')}
            />
          </FormField>
          <FormField id="produto-categoryId" label="Categoria" error={errors.categoryId}>
            <select
              {...input('categoryId')}
              value={values.categoryId}
              onChange={(e) => change('categoryId', e.target.value)}
            >
              <option value="" disabled>
                Escolha…
              </option>
              {options.map((c) => (
                <option key={c.id} value={c.id}>
                  {c.active ? c.name : `${c.name} (inativa)`}
                </option>
              ))}
            </select>
          </FormField>
        </div>

        <FormField
          id="produto-price"
          label="Preço de venda"
          hint={creating ? undefined : 'Pedidos já confirmados mantêm o preço da confirmação.'}
          error={errors.price}
        >
          <div className="relative">
            <span className="pointer-events-none absolute left-2.5 top-1/2 -translate-y-1/2 text-sm text-ink-faint">
              R$
            </span>
            <input
              {...input('price')}
              type="text"
              inputMode="numeric"
              autoComplete="off"
              placeholder="0,00"
              value={values.price}
              onChange={(e) => change('price', maskMoney(e.target.value))}
              className={cn(input('price').className, 'num pl-9')}
            />
          </div>
        </FormField>

        <div className="grid gap-4 sm:grid-cols-2">
          {creating ? (
            <FormField
              id="produto-stockQuantity"
              label="Estoque inicial"
              hint="Depois, só muda pelos pedidos."
              error={errors.stockQuantity}
            >
              <input {...integerProps('stockQuantity')} />
            </FormField>
          ) : (
            <div className="space-y-1.5">
              <p className="text-sm font-medium">Estoque atual</p>
              <p className="num flex h-10 items-center rounded-lg bg-surface-muted px-2.5 text-sm">
                {formatInteger(product.stockQuantity)} {product.stockQuantity === 1 ? 'unidade' : 'unidades'}
              </p>
              <p className="text-xs text-ink-faint">Entra e sai só pela confirmação e pelo cancelamento de pedidos.</p>
            </div>
          )}
          <FormField
            id="produto-minStock"
            label="Estoque mínimo"
            hint="No mínimo ou abaixo, o produto fica crítico."
            error={errors.minStock}
          >
            <input {...integerProps('minStock')} />
          </FormField>
        </div>
      </form>
    </Modal>
  )
}
