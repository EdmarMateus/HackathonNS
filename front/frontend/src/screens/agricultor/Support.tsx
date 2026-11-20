import { useState } from 'react'
import { ScreenHeader } from '../../components/layout/ScreenHeader'
import type { FormState } from '../../types/app'

type Props = { form: FormState; updateForm: (field: keyof FormState, value: string) => void; onBack: () => void; notify: (message: string) => void }

/** Atendimento: reclamação, ligação ao dossier e notificações. */
export function Support({ form, updateForm, onBack, notify }: Props) {
  const [tab, setTab] = useState('Reclamação')
  return <div className="screen-content"><ScreenHeader title="Apoio" subtitle="Pedidos, notificações e preferências" onBack={onBack} /><button className="call-button" onClick={() => notify('A ligar para o apoio ao cliente…')}>⌕ Ligar</button><section className="support-card white-card"><div className="support-tabs">{['Reclamação', 'Endosso', 'Cancelamento'].map((item) => <button key={item} className={tab === item ? 'active' : ''} onClick={() => setTab(item)}>{item}</button>)}</div><label className="field"><span>Motivo</span><select><option>Discordo do valor calculado</option><option>Dados da estação incorretos</option><option>Alterar conta de recebimento</option></select></label><label className="field"><span>Descrição</span><textarea placeholder="Explique com suas palavras…" value={form.complaint} onChange={(event) => updateForm('complaint', event.target.value)} /></label><button className="attachment">⌕ Anexar foto/documento</button><label className="field"><span>Ligação ao dossier</span><select><option>SIN–2027–0007 • Estabelecimento (pago)</option></select></label><button className="primary-button muted-button" onClick={() => notify('Reclamação submetida com o protocolo #AP-2041')}>Submeter reclamação</button></section><section className="notifications-card white-card"><div className="section-title">♧ Notificações</div><p>▣ <strong>Faltam 6 dias para fechar a janela da Floração</strong><small>Hoje 07:00</small></p><p>♧ <strong>Dado de 18/02 em atraso na estação Lubango-01</strong><small>Ontem 18:02</small></p></section></div>
}
