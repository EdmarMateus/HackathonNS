import { describe, expect, it } from 'vitest'
import type { NotificacaoResponse } from '../../api/openapi-tipos'
import { filtrarAvisos } from './filtrarAvisos'

const lista: NotificacaoResponse[] = [
  { id: '1', tipo: 'ApoliceActiva', tipoNome: 'Apólice activa', titulo: 'Apólice activa', mensagem: 'O seguro de Milho está activo.', lida: true },
  { id: '2', tipo: 'Visita', tipoNome: 'Visita ao campo', titulo: 'Visita proposta', mensagem: 'Confirme a data para a Fazenda Humpata.', lida: false },
  { id: '3', tipo: 'AlertaChuva', tipoNome: 'Alerta de chuva', titulo: 'Pouca chuva', mensagem: null, lida: false },
]
const ids = (f: Partial<Parameters<typeof filtrarAvisos>[1]>) => filtrarAvisos(lista, { texto: '', estado: 'todas', tipo: '', ...f }).map((n) => n.id)

describe('filtrarAvisos', () => {
  it('filtra por estado e por tipo', () => {
    expect(ids({})).toEqual(['1', '2', '3'])
    expect(ids({ estado: 'por-ler' })).toEqual(['2', '3'])
    expect(ids({ estado: 'lidas' })).toEqual(['1'])
    expect(ids({ estado: 'por-ler', tipo: 'Visita' })).toEqual(['2'])
  })
  it('procura sem acentos nem maiúsculas e exige todas as palavras', () => {
    expect(ids({ texto: '  APOLICE ' })).toEqual(['1'])
    expect(ids({ texto: 'humpata visita' })).toEqual(['2'])
    expect(ids({ texto: 'humpata milho' })).toEqual([])
  })
})
