/** Área com unidade, igual na fazenda e na parcela. */
import type { ReactNode } from 'react'
import type { UnidadeArea } from '../../api/tipos'
import { erroArea, UNIDADES } from '../../dominio/area'

const unidadeApi = (u: UnidadeArea) => u === 'm2' ? 'm' : u === 'km2' ? 'km' : 'ha'
const decimal = (t: string) => Number(t.trim().replace(',', '.'))
export const erroDaArea = (valor: string, unidade: UnidadeArea) => valor.trim() ? erroArea(decimal(valor), unidade) : ''
export const areaPedida = (valor: string, unidade: UnidadeArea) => ({ valor: decimal(valor), unidade: unidadeApi(unidade) })

export function CampoArea({ rotulo, valor, unidade, onMudar, children }: { rotulo: string; valor: string; unidade: UnidadeArea; onMudar: (valor: string, unidade: UnidadeArea) => void; children?: ReactNode }) {
  const erro = erroDaArea(valor, unidade)
  return <label className="campo"><span>{rotulo}</span>
    <div className="fazenda-area-campo"><input required aria-label={rotulo} inputMode="decimal" placeholder="Ex.: 2,5" value={valor} onChange={(e) => onMudar(e.target.value, unidade)} aria-invalid={Boolean(erro)} /><select aria-label={`Unidade de ${rotulo.toLowerCase()}`} value={unidade} onChange={(e) => onMudar(valor, e.target.value as UnidadeArea)}>{UNIDADES.map((u) => <option key={u.valor} value={u.valor}>{unidadeApi(u.valor).toUpperCase()}</option>)}</select></div>
    {erro && <small className="campo-erro">{erro}</small>}{children}</label>
}
