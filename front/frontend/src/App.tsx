import { useMemo, useState } from 'react'
import { BottomNav } from './components/navigation/BottomNav'
import { Dashboard, Dossier, Monitoring, Parcel, Payment, Quote, Registration, Simulator, Support } from './screens/agricultor'
import type { FormState, PaymentStatus, Screen } from './types/app'
import type { ApoliceResponse } from './services/api'
import { todayDateOnly } from './lib/format'
import './styles/index.css'

/**
 * Ponto de entrada da experiência mobile.
 *
 * Por agora o protótipo abre directamente no perfil Agricultor, que é o único
 * perfil com telas desenhadas. Operador e Gestor já têm pastas próprias para
 * receber as próximas experiências sem misturar regras de negócio.
 */
function App() {
  const [screen, setScreen] = useState<Screen>(1)
  const [offline, setOffline] = useState(false)
  const [paymentStatus, setPaymentStatus] = useState<PaymentStatus>('pending')
  const [rain, setRain] = useState(64)
  const [toast, setToast] = useState('')
  const [parcelaId, setParcelaId] = useState('')
  const [dataSementeira, setDataSementeira] = useState(todayDateOnly)
  const [apolice, setApolice] = useState<ApoliceResponse | null>(null)
  const [form, setForm] = useState<FormState>({ name: 'Mateus Kandimba', bi: '004512345HA041', phone: '923 456 789', province: 'Huíla', municipality: 'Lubango', complaint: '' })

  const coverage = useMemo(() => rain <= 80 ? { title: 'Seca Ligeira', payout: '62.500 AOA', tone: 'orange' as const } : rain <= 179 ? { title: 'Chuva Normal', payout: '0 AOA', tone: 'green' as const } : { title: 'Chuva Excessiva', payout: '100.000 AOA', tone: 'blue' as const }, [rain])

  function goTo(next: number) {
    const target = Math.min(9, Math.max(1, next)) as Screen
    setScreen(target)
    window.scrollTo({ top: 0, behavior: 'smooth' })
  }

  function notify(message: string) {
    setToast(message)
    window.setTimeout(() => setToast(''), 2600)
  }

  function updateForm(field: keyof FormState, value: string) {
    setForm((current) => ({ ...current, [field]: value }))
  }

  return <main className="app-shell"><div className="phone-app">
    {screen === 1 && <Dashboard onNavigate={goTo} />}
    {screen === 2 && <Registration form={form} offline={offline} setOffline={setOffline} updateForm={updateForm} onBack={() => goTo(1)} onNext={() => goTo(3)} />}
    {screen === 3 && <Parcel onBack={() => goTo(2)} onNext={() => goTo(4)} />}
    {screen === 4 && <Simulator rain={rain} setRain={setRain} coverage={coverage} onBack={() => goTo(3)} onNext={() => goTo(5)} />}
    {screen === 5 && <Quote parcelaId={parcelaId} dataSementeira={dataSementeira} onChangeParcela={setParcelaId} onChangeData={setDataSementeira} onBack={() => goTo(4)} onHome={() => goTo(1)} onAccepted={(created) => { setApolice(created); setPaymentStatus('pending'); goTo(6) }} />}
    {screen === 6 && <Payment apolice={apolice} onApoliceChange={setApolice} status={paymentStatus} setStatus={setPaymentStatus} onBack={() => goTo(5)} onNext={() => goTo(7)} notify={notify} />}
    {screen === 7 && <Monitoring onBack={() => goTo(6)} onNext={() => goTo(8)} />}
    {screen === 8 && <Dossier onBack={() => goTo(7)} onNext={() => goTo(9)} notify={notify} />}
    {screen === 9 && <Support form={form} updateForm={updateForm} onBack={() => goTo(8)} notify={notify} />}
    <BottomNav screen={screen} onNavigate={goTo} />
    {toast && <div className="toast" role="status">{toast}</div>}
  </div></main>
}

export default App
