import { FlowLayout } from '../../components/layout/FlowLayout'
import { Field } from '../../components/ui/Field'
import type { FormState } from '../../types/app'
import { Icon } from '../../components/ui/Icon'

type Props = { form: FormState; offline: boolean; setOffline: (value: boolean) => void; updateForm: (field: keyof FormState, value: string) => void; onBack: () => void; onNext: () => void }

/** Primeiro passo: identidade e destino do pagamento. */
export function Registration({ form, offline, setOffline, updateForm, onBack, onNext }: Props) {
  return <FlowLayout title="Cadastro & Recebimento" subtitle="Identificação e destino da indemnização" step={1} onBack={onBack} onNext={onNext} nextLabel="Continuar para a Parcela"><section className="offline-banner"><div className="banner-icon"><Icon name="cloudOff" size={15} /></div><div><strong>Modo Adesão Assistida & Rascunho Offline</strong><p>Rascunho sincronizado às 20:18:39 • Agente: Kalunga (AG-118)</p></div><button className={`toggle ${offline ? 'on' : ''}`} onClick={() => setOffline(!offline)} aria-label="Simular sem rede"><i /></button><small>Simular sem rede</small></section><section className="form-card"><Field label="Nome completo" value={form.name} onChange={(value) => updateForm('name', value)} valid hint="Como aparece no Bilhete de Identidade" /><Field label="BI ou NIF" value={form.bi} onChange={(value) => updateForm('bi', value)} valid hint="BI: 9 números + 2 letras + 3 números • NIF: 10 números" /><Field label="Telefone" value={form.phone} onChange={(value) => updateForm('phone', value)} valid prefix="+244" /><div className="field-label">Província / Município <span>✓ Válido</span></div><div className="split-field"><input value={form.province} onChange={(event) => updateForm('province', event.target.value)} /><input value={form.municipality} onChange={(event) => updateForm('municipality', event.target.value)} /></div><p className="field-hint">Define a região de cobertura e as estações elegíveis</p></section></FlowLayout>
}
