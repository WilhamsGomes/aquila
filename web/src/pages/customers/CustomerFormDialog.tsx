import { AlertTriangle, Loader2 } from 'lucide-react'
import { useState, type FormEvent } from 'react'
import { Button } from '@/components/ui/button'
import { fieldClass } from '@/components/ui/field'
import { Modal } from '@/components/ui/modal'
import { ApiError } from '@/lib/api'
import { formatDocument } from '@/lib/format'
import { maskDocument, maskPhone, onlyDigits } from '@/lib/masks'
import { cn } from '@/lib/utils'
import type { Customer } from '@/types/api'
import { useSaveCustomer } from './queries'

type Field = 'name' | 'document' | 'email' | 'phone'
type Errors = Partial<Record<Field, string>>

const emailPattern = /^[^\s@]+@[^\s@]+\.[^\s@]+$/

function validate(values: Record<Field, string>): Errors {
  const errors: Errors = {}
  const name = values.name.trim()
  const document = onlyDigits(values.document)
  const email = values.email.trim()
  const phone = values.phone.trim()

  if (!name) errors.name = 'Informe o nome.'
  else if (name.length > 150) errors.name = 'Use no máximo 150 caracteres.'

  if (!document) errors.document = 'Informe o CPF ou CNPJ.'
  else if (document.length !== 11 && document.length !== 14) errors.document = 'O CPF tem 11 dígitos e o CNPJ tem 14.'

  if (email && !emailPattern.test(email)) errors.email = 'Informe um e-mail válido.'
  else if (email.length > 254) errors.email = 'Use no máximo 254 caracteres.'

  if (phone && onlyDigits(phone).length < 10) errors.phone = 'Informe DDD e número.'

  return errors
}

function serverErrors(error: unknown): { fields: Errors; general: string | null } {
  if (!(error instanceof ApiError)) return { fields: {}, general: 'Não foi possível salvar agora. Tente novamente.' }
  if (error.status === 409) {
    const message = error.message
    if (/documento/i.test(message)) return { fields: { document: message }, general: null }
    if (/e-mail/i.test(message)) return { fields: { email: message }, general: null }
  }
  const fields: Errors = {}
  for (const [key, messages] of Object.entries(error.problem.errors ?? {})) {
    const field = key.charAt(0).toLowerCase() + key.slice(1)
    if (['name', 'document', 'email', 'phone'].includes(field)) fields[field as Field] = messages[0]
  }
  return Object.keys(fields).length > 0 ? { fields, general: null } : { fields, general: error.message }
}

function FormField({
  id,
  label,
  hint,
  error,
  optional,
  children,
}: {
  id: string
  label: string
  hint?: string
  error?: string
  optional?: boolean
  children: React.ReactNode
}) {
  return (
    <div className="space-y-1.5">
      <label htmlFor={id} className="flex items-baseline justify-between text-sm font-medium">
        {label}
        {optional && <span className="text-xs font-normal text-ink-faint">opcional</span>}
      </label>
      {children}
      {error ? (
        <p id={`${id}-erro`} className="text-xs text-negative">
          {error}
        </p>
      ) : (
        hint && (
          <p id={`${id}-dica`} className="text-xs text-ink-faint">
            {hint}
          </p>
        )
      )}
    </div>
  )
}

export function CustomerFormDialog({
  customer,
  onClose,
  onSaved,
}: {
  customer: Customer | null
  onClose: () => void
  onSaved: (customer: Customer, created: boolean) => void
}) {
  const save = useSaveCustomer()
  const [values, setValues] = useState<Record<Field, string>>({
    name: customer?.name ?? '',
    document: customer ? formatDocument(customer.document) : '',
    email: customer?.email ?? '',
    phone: customer?.phone ? maskPhone(customer.phone) : '',
  })
  const [errors, setErrors] = useState<Errors>({})
  const [general, setGeneral] = useState<string | null>(null)
  const [touched, setTouched] = useState(false)

  const documentDigits = onlyDigits(values.document)
  const documentKind = documentDigits.length > 11 ? 'CNPJ' : 'CPF'

  function change(field: Field, value: string) {
    const next = { ...values, [field]: value }
    setValues(next)
    if (touched) setErrors(validate(next))
    else if (errors[field]) setErrors({ ...errors, [field]: undefined })
  }

  function submit(event: FormEvent) {
    event.preventDefault()
    setTouched(true)
    setGeneral(null)
    const found = validate(values)
    setErrors(found)
    if (Object.keys(found).length > 0) {
      document.getElementById(`cliente-${Object.keys(found)[0]}`)?.focus()
      return
    }

    save.mutate(
      {
        id: customer?.id,
        input: {
          name: values.name.trim(),
          document: documentDigits,
          email: values.email.trim() || null,
          phone: values.phone.trim() || null,
        },
      },
      {
        onSuccess: (saved) => onSaved(saved, !customer),
        onError: (error) => {
          const result = serverErrors(error)
          setErrors(result.fields)
          setGeneral(result.general)
          const first = Object.keys(result.fields)[0]
          if (first) document.getElementById(`cliente-${first}`)?.focus()
        },
      },
    )
  }

  const input = (field: Field) => ({
    id: `cliente-${field}`,
    'aria-invalid': Boolean(errors[field]),
    'aria-describedby': errors[field] ? `cliente-${field}-erro` : undefined,
    className: cn(
      fieldClass,
      'h-10 w-full',
      errors[field] && 'border-negative focus:border-negative focus:ring-negative/15',
    ),
  })

  return (
    <Modal
      open
      title={customer ? 'Editar cliente' : 'Novo cliente'}
      description={customer ? `Cadastrado em ${new Date(customer.createdAt).toLocaleDateString('pt-BR')}` : undefined}
      locked={save.isPending}
      onClose={onClose}
      className="w-[min(480px,calc(100vw-2rem))]"
      footer={
        <>
          <Button variant="secondary" onClick={onClose} disabled={save.isPending}>
            Cancelar
          </Button>
          <Button type="submit" form="cliente-form" disabled={save.isPending}>
            {save.isPending && <Loader2 className="animate-spin" />}
            {customer ? 'Salvar alterações' : 'Cadastrar cliente'}
          </Button>
        </>
      }
    >
      <form id="cliente-form" onSubmit={submit} noValidate className="space-y-4">
        {general && (
          <p
            role="alert"
            className="flex items-start gap-2 rounded-lg bg-negative-soft px-3 py-2 text-sm text-negative"
          >
            <AlertTriangle className="mt-0.5 size-4 shrink-0" aria-hidden />
            {general}
          </p>
        )}

        <FormField id="cliente-name" label="Nome" error={errors.name}>
          <input
            {...input('name')}
            type="text"
            autoComplete="name"
            maxLength={150}
            autoFocus
            value={values.name}
            onChange={(e) => change('name', e.target.value)}
          />
        </FormField>

        <FormField
          id="cliente-document"
          label={documentDigits.length > 0 ? documentKind : 'CPF ou CNPJ'}
          hint="Só os números são gravados. Não pode repetir entre clientes."
          error={errors.document}
        >
          <input
            {...input('document')}
            type="text"
            inputMode="numeric"
            autoComplete="off"
            value={values.document}
            onChange={(e) => change('document', maskDocument(e.target.value))}
            className={cn(input('document').className, 'num')}
          />
        </FormField>

        <div className="grid gap-4 sm:grid-cols-2">
          <FormField id="cliente-email" label="E-mail" optional error={errors.email}>
            <input
              {...input('email')}
              type="email"
              autoComplete="email"
              maxLength={254}
              value={values.email}
              onChange={(e) => change('email', e.target.value)}
            />
          </FormField>
          <FormField id="cliente-phone" label="Telefone" optional error={errors.phone}>
            <input
              {...input('phone')}
              type="tel"
              inputMode="tel"
              autoComplete="tel"
              value={values.phone}
              onChange={(e) => change('phone', maskPhone(e.target.value))}
              className={cn(input('phone').className, 'num')}
            />
          </FormField>
        </div>
      </form>
    </Modal>
  )
}
