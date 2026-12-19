import { useEffect, useState } from 'react'
import { FlowLayout } from '../../components/layout/FlowLayout'
import { Field } from '../../components/ui/Field'
import type { FormState } from '../../types/app'
import { Icon } from '../../components/ui/Icon'
import { catalogosApi } from '../../services/api'
import type { ProvinciaCatalogoApi } from '../../services/api'
import { PROVINCIAS_MVP_OPCOES } from '../../dominio/mvp'

type Props = { form: FormState; offline: boolean; setOffline: (value: boolean) => void; updateForm: (field: keyof FormState, value: string) => void; onBack: () => void; onNext: () => void }

/** Primeiro passo: identidade, província/município (catálogo da API) e destino do pagamento. */
export function Registration({ form, offline, setOffline, updateForm, onBack, onNext }: Props) {
  const [provincias, setProvincias] = useState<ProvinciaCatalogoApi[]>([])

  useEffect(() => {
    const controller = new AbortController()
    catalogosApi.provincias({ signal: controller.signal })
      .then((res) => { if (res.provincias?.length) setProvincias(res.provincias) })
      .catch(() => {})
    return () => controller.abort()
  }, [])

  const listaProvincias = provincias.length > 0
    ? provincias
    : PROVINCIAS_MVP_OPCOES.map((p) => ({
        codigo: p.codigo,
        nome: p.nome,
        capital: p.nome,
        latitude: 0,
        longitude: 0,
        suportada: true,
        regiaoCodigo: '',
        regiaoNome: '',
        municipios: p.municipios ?? [],
      }))

  const provinciaAtual = listaProvincias.find(
    (p) => p.nome.toLowerCase() === form.province.toLowerCase() || p.codigo.toLowerCase() === form.province.toLowerCase(),
  ) ?? listaProvincias[0]

  const municipios = provinciaAtual?.municipios ?? []

  function onSelectProvince(nome: string) {
    updateForm('province', nome)
    const alvo = listaProvincias.find((p) => p.nome === nome)
    if (alvo && alvo.municipios.length > 0 && !alvo.municipios.includes(form.municipality)) {
      updateForm('municipality', alvo.municipios[0])
    }
  }

  return (
    <FlowLayout title="Cadastro & Recebimento" subtitle="Identificação e destino da indemnização" step={1} onBack={onBack} onNext={onNext} nextLabel="Continuar para a Parcela">
      <section className="offline-banner">
        <div className="banner-icon"><Icon name="cloudOff" size={15} /></div>
        <div>
          <strong>Modo Adesão Assistida & Rascunho Offline</strong>
          <p>Rascunho local activo • Agente: Kalunga (AG-118)</p>
        </div>
        <button className={`toggle ${offline ? 'on' : ''}`} onClick={() => setOffline(!offline)} aria-label="Simular sem rede"><i /></button>
        <small>Simular sem rede</small>
      </section>
      <section className="form-card">
        <Field label="Nome completo" value={form.name} onChange={(value) => updateForm('name', value)} valid hint="Como aparece no Bilhete de Identidade" />
        <Field label="BI ou NIF" value={form.bi} onChange={(value) => updateForm('bi', value)} valid hint="BI: 9 números + 2 letras + 3 números • NIF: 10 números" />
        <Field label="Telefone" value={form.phone} onChange={(value) => updateForm('phone', value)} valid prefix="+244" />
        <div className="field-label">Província / Município <span>✓ Válido</span></div>
        <div className="split-field">
          <select value={provinciaAtual?.nome ?? form.province} onChange={(event) => onSelectProvince(event.target.value)}>
            {listaProvincias.map((p) => <option key={p.codigo} value={p.nome}>{p.nome}</option>)}
          </select>
          <select value={municipios.includes(form.municipality) ? form.municipality : (municipios[0] ?? form.municipality)} onChange={(event) => updateForm('municipality', event.target.value)}>
            {municipios.map((m) => <option key={m} value={m}>{m}</option>)}
          </select>
        </div>
        <p className="field-hint">Todas as culturas suportadas estão disponíveis em qualquer província do âmbito actual</p>
      </section>
    </FlowLayout>
  )
}
