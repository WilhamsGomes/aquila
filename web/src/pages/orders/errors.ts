import { ApiError } from '@/lib/api'

const titles: Record<string, string> = {
  AQ001: 'Pedido não encontrado',
  AQ002: 'A situação do pedido mudou',
  AQ003: 'Pedido sem itens',
  AQ004: 'Cliente inativo',
  AQ005: 'Produto inativo no pedido',
  AQ006: 'Estoque insuficiente',
}

const hints: Record<string, string> = {
  AQ002: 'Outra pessoa pode ter confirmado ou cancelado este pedido. Os dados foram recarregados.',
  AQ004: 'Reative o cliente no cadastro ou cancele este pedido.',
  AQ005: 'Reative o produto no cadastro ou cancele este pedido e crie outro sem ele.',
  AQ006: 'Nada foi baixado do estoque. Aguarde reposição ou cancele este pedido e crie outro com menos unidades.',
}

export interface ActionError {
  title: string
  detail: string
  hint?: string
  code?: string
}

export function describeOrderError(error: unknown): ActionError {
  if (error instanceof ApiError) {
    const code = error.problem.code
    if (code && titles[code]) return { title: titles[code], detail: error.message, hint: hints[code], code }
    if (error.status === 403) return { title: 'Sem permissão', detail: 'Seu perfil não pode executar esta operação.' }
    return { title: error.problem.title ?? 'Não foi possível concluir', detail: error.message }
  }
  return { title: 'Não foi possível concluir', detail: 'Tente novamente em instantes.' }
}
