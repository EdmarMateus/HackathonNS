import { useEffect, useState } from 'react'
import { BottomNav } from './components/navigation/BottomNav'
import { Dashboard, Dossier, Monitoring, Parcel, Payment, Quote, Registration, Simulator, Support } from './screens/agricultor'
import type { FormState, PaymentStatus, Screen } from './types/app'
import { apolicesApi, parcelasApi } from './services/api'
import type { ApoliceResponse } from './services/api'
import { todayDateOnly } from './lib/format'
import './styles/index.css'

/**
 * Ponto de entrada da experiência mobile do Agricultor.
 * Carrega a parcela e a apólice mais recentes da API para manter o fluxo contínuo entre telas.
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
  const [form, setForm] = useState<FormState>({ name: 'Mateus Kandimba', bi: '004512345HA041', phone: '923 456 789', province: 'Huíla', municipality: 'Caconda', complaint: '' })

  useEffect(() => {
    const controller = new AbortController()
    parcelasApi.listar(undefined, { signal: controller.signal })
      .then((list) => { if (list[0]?.id) setParcelaId((curr) => curr || list[0].id) })
      .catch(() => {})
    apolicesApi.listar(undefined, { signal: controller.signal })
      .then((list) => {
        const preferida = list.find((a) => a.estado === 'Activa') ?? list[0] ?? null
        if (preferida) setApolice((curr) => curr ?? preferida)
      })
      .catch(() => {})
    return () => controller.abort()
  }, [])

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
    {screen === 1 && <Dashboard farmerName={form.name} province={form.province} apolice={apolice} onNavigate={goTo} />}
    {screen === 2 && <Registration form={form} offline={offline} setOffline={setOffline} updateForm={updateForm} onBack={() => goTo(1)} onNext={() => goTo(3)} />}
    {screen === 3 && <Parcel parcelaId={parcelaId} onSelectParcela={setParcelaId} onBack={() => goTo(2)} onNext={() => goTo(4)} />}
    {screen === 4 && <Simulator parcelaId={parcelaId} dataSementeira={dataSementeira} rain={rain} setRain={setRain} onBack={() => goTo(3)} onNext={() => goTo(5)} />}
    {screen === 5 && <Quote parcelaId={parcelaId} dataSementeira={dataSementeira} onChangeParcela={setParcelaId} onChangeData={setDataSementeira} onBack={() => goTo(4)} onHome={() => goTo(1)} onAccepted={(created) => { setApolice(created); setPaymentStatus('pending'); goTo(6) }} />}
    {screen === 6 && <Payment apolice={apolice} onApoliceChange={setApolice} status={paymentStatus} setStatus={setPaymentStatus} onBack={() => goTo(5)} onNext={() => goTo(7)} notify={notify} />}
    {screen === 7 && <Monitoring apolice={apolice} onBack={() => goTo(6)} onNext={() => goTo(8)} notify={notify} />}
    {screen === 8 && <Dossier apolice={apolice} onBack={() => goTo(7)} onNext={() => goTo(9)} notify={notify} />}
    {screen === 9 && <Support form={form} updateForm={updateForm} onBack={() => goTo(8)} notify={notify} />}
    <BottomNav screen={screen} onNavigate={goTo} />
    {toast && <div className="toast" role="status">{toast}</div>}
  </div></main>
}

export default App
