/**
 * Adaptador MOCK: implementa a Api inteira em memória (com cópia em localStorage
 * para sobreviver a um refresh). É o plano B se o Render falhar na apresentação.
 * Os números saem dos mesmos calculadores do back (src/dominio).
 */
import type { Api } from '../contrato'
import { ApiErro } from '../http'
import type * as T from '../tipos'
import { calcularPremio } from '../../dominio/calculadores'
import { aoa, data, diasEntre, hoje, mm, somarDias, valor } from '../../dominio/formato'
import { FORMULAS } from '../../dominio/formulas'
import { armazenamento } from '../../estado/store'
import { sessaoStore } from '../../estado/sessao'
import { CULTURAS, ESTACOES, PARAMETROS_MILHO_V1, PROVINCIAS, ROTEIRO_FASE1, ROTEIRO_FASE2_A, ROTEIRO_FASE2_B, ROTEIRO_FASE2_C, nomeCultura, nomeProvincia, produtoDeParametros } from './dados'
import { avaliarFase, consolidar, textoIndemnizacao } from './motor'
import { validarParametros } from '../../dominio/parametros'

type ApoliceDb = T.Apolice & { versao: number; agricultorId: string; cenario: T.CenarioDemo | null }
type LeituraDb = T.Leitura & { estacaoId: string; recebidoEm: string }
type IndemDb = T.IndemnizacaoDetalhe

type Db = {
  agricultores: (T.Agricultor & { cenario: T.CenarioDemo | null; carteira?: boolean })[]
  fazendas: T.Fazenda[]
  parcelas: T.Parcela[]
  apolices: ApoliceDb[]
  leituras: LeituraDb[]
  eventos: T.Evento[]
  notificacoes: T.Notificacao[]
  indemnizacoes: IndemDb[]
  casos: T.Caso[]
  auditoria: T.RegistoAuditoria[]
  missoes: T.Missao[]
  versoes: T.VersaoProduto[]
  seq: { apolice: number; caso: number; missao: number }
}

const CHAVE = 'cadelabs.mock.v1'
const agora = () => new Date().toISOString()
let contadorId = 0
const novoId = () => (globalThis.crypto?.randomUUID?.() ?? `m-${Date.now().toString(36)}-${(contadorId++).toString(36)}`)

function missoesDeExemplo(): T.Missao[] {
  return [
    { id: 'demo-missao-ms104', codigo: 'MS-104', casoId: null, apoliceId: '', numeroApolice: 'NS-2026-0104', agricultorNome: 'Manuel António', fazendaNome: 'Fazenda Boa Esperança', municipio: 'Caála', provinciaNome: 'Huambo', motivo: 'Verificar a fase da cultura e a extensão observável dos danos.', prazo: somarDias(hoje(), 2), estado: 'Atribuida', relatorio: null },
    { id: 'demo-missao-ms099', codigo: 'MS-099', casoId: null, apoliceId: '', numeroApolice: 'NS-2026-0099', agricultorNome: 'Rosa Katchiungo', fazendaNome: 'Lavra do Alto', municipio: 'Caconda', provinciaNome: 'Huíla', motivo: 'Confirmar as condições de cultivo após alerta de precipitação.', prazo: somarDias(hoje(), 3), estado: 'EmCurso', relatorio: null },
  ]
}

function dbVazia(): Db {
  return {
    agricultores: [], fazendas: [], parcelas: [], apolices: [], leituras: [], eventos: [], notificacoes: [], indemnizacoes: [], casos: [], auditoria: [], missoes: missoesDeExemplo(),
    versoes: [{ versao: 1, publicadaEm: '2026-11-01T09:00:00Z', publicadaPor: 'Configuração inicial', motivo: 'Produto lançado para a campanha 2026/27.', parametros: PARAMETROS_MILHO_V1, apolicesNestaVersao: 0, activa: true }],
    seq: { apolice: 40, caso: 0, missao: 0 },
  }
}

let db: Db = armazenamento.ler<Db | null>(CHAVE, null) ?? dbVazia()
if (!db.missoes?.length) {
  db.missoes = missoesDeExemplo()
  armazenamento.gravar(CHAVE, db)
}
const gravar = () => armazenamento.gravar(CHAVE, db)

/** Simula latência de rede curta, para os estados de carregamento aparecerem. */
async function responder<R>(f: () => R): Promise<R> {
  await new Promise((r) => window.setTimeout(r, 120 + Math.random() * 180))
  const r = f()
  gravar()
  return structuredClone(r)
}

const falha = (status: number, m: string): never => { throw new ApiErro(status, m) }

// ---------- Parâmetros e produto ----------

const versaoActiva = () => db.versoes.find((v) => v.activa) ?? db.versoes[0]
const parametrosDaVersao = (n: number) => (db.versoes.find((v) => v.versao === n) ?? versaoActiva()).parametros
const produtoActual = () => produtoDeParametros(versaoActiva().parametros)
const resumoProduto = (p: T.ParametrosProduto): T.ProdutoResumo => ({ id: 'p-milho', nome: 'Milho de sequeiro · seca', taxaPremio: p.taxaPremio, capitalPorHectare: p.capitalPorHectare })

function auditar(accao: string, entidade: string, detalhe: string) {
  const s = sessaoStore.get()
  db.auditoria.unshift({ id: novoId(), quando: agora(), quem: s.nome || 'Sistema', perfil: s.perfil ?? 'sistema', accao, entidade, detalhe })
}

function notificar(agricultorId: string, apoliceId: string | null, tipo: T.TipoNotificacao, titulo: string, mensagem: string) {
  const nomes: Record<T.TipoNotificacao, string> = { ApoliceActiva: 'Apólice activa', ApoliceRecusada: 'Apólice recusada', AlertaChuva: 'Alerta de chuva', Indemnizacao: 'Indemnização', SemIndemnizacao: 'Sem indemnização', Caso: 'Pedido de apoio' }
  db.notificacoes.unshift({ id: novoId(), agricultorId, apoliceId, tipo, tipoNome: nomes[tipo], titulo, mensagem, lida: false, criadaEm: agora() })
}

// ---------- Leituras e avaliação ----------

const fazendaDaParcela = (parcelaId: string) => db.fazendas.find((f) => f.id === db.parcelas.find((p) => p.id === parcelaId)?.fazendaId)
const estacaoPorId = (id: string | null) => ESTACOES.find((e) => e.id === id) ?? null
const leiturasDe = (estacaoId: string | null) => db.leituras.filter((l) => l.estacaoId === estacaoId)

function avaliar(a: ApoliceDb) {
  const p = parametrosDaVersao(a.versao)
  const estacao = estacaoPorId(a.estacaoId)
  return p.fases.map((f, i) => avaliarFase({ ...f, id: `f-milho-${i + 1}` }, a.capital, a.dataSementeira, leiturasDe(a.estacaoId), hoje(), estacao?.nome ?? 'sem estação'))
}

/** Depois de novas leituras: decide as apólices cujas fases fecharam (como o motor do back). */
function reavaliar(estacaoId: string) {
  for (const a of db.apolices.filter((x) => x.estacaoId === estacaoId && x.estado === 'Activa')) {
    const fases = avaliar(a)
    const c = consolidar(fases, a.capital)
    if (c.suspensa && !db.casos.some((k) => k.apoliceId === a.id && k.tipo === 'QualidadeDados')) {
      const f = fases.find((x) => x.estado === 'SuspensaDadosInsuficientes')!
      criarCasoInterno({ agricultorId: a.agricultorId, apoliceId: a.id, tipo: 'QualidadeDados', titulo: `Dados insuficientes na ${f.nome}`, descricao: f.explicacao }, 'Alta')
      notificar(a.agricultorId, a.id, 'AlertaChuva', 'Decisão suspensa por falta de dados', `${f.mensagemSimples} A NOSSA está a tratar do caso.`)
      criarMissao(a, 'Confirmar o estado da cultura: a estação falhou leituras na floração.')
    }
    if (!c.decidida || db.indemnizacoes.some((i) => i.apoliceId === a.id)) continue
    const lim = versaoActiva().parametros.limiteAutorizacaoAutomatica
    const agricultor = db.agricultores.find((x) => x.id === a.agricultorId)
    const base: IndemDb = { id: novoId(), apoliceId: a.id, numeroApolice: a.numero, agricultorId: a.agricultorId, agricultorNome: agricultor?.nome ?? '', casoId: null, valorCalculado: c.total, estado: 'SemDireito', estadoNome: 'Sem direito', explicacao: textoIndemnizacao(c.total, fases), calculadaEm: agora(), autorizadaEm: null, autorizadaPor: null, pagaEm: null, motivoSuspensao: null }
    if (c.total <= 0) {
      a.estado = 'Encerrada'; a.estadoNome = 'Encerrada'
      db.indemnizacoes.push(base)
      notificar(a.agricultorId, a.id, 'SemIndemnizacao', 'Sem indemnização nesta campanha', `${fases.map((f) => f.mensagemSimples).join(' ')}`)
      auditar('Decisão automática', a.numero, 'Sem indemnização: choveu acima do gatilho em todas as fases.')
      continue
    }
    if (c.total <= lim) {
      db.indemnizacoes.push({ ...base, estado: 'Autorizada', estadoNome: 'Autorizada', autorizadaEm: agora(), autorizadaPor: `Regra automática (até ${aoa(lim)})` })
      auditar('Autorização automática', a.numero, `${aoa(c.total)} ≤ limite de ${aoa(lim)}.`)
    } else {
      const caso = criarCasoInterno({ agricultorId: a.agricultorId, apoliceId: a.id, tipo: 'AutorizarIndemnizacao', titulo: `Autorizar indemnização de ${aoa(c.total)}`, descricao: `${c.passos.join(' | ')}. Acima do limite de autorização automática (${aoa(lim)}).` }, 'Alta')
      db.indemnizacoes.push({ ...base, estado: 'Calculada', estadoNome: 'Calculada', casoId: caso.id })
      auditar('Enviada para autorização', a.numero, `${aoa(c.total)} > limite de ${aoa(lim)}: caso ${caso.protocolo}.`)
    }
    notificar(a.agricultorId, a.id, 'Indemnizacao', `Indemnização calculada: ${aoa(c.total)}`, `${fases.filter((f) => (f.valorCalculado ?? 0) > 0).map((f) => f.mensagemSimples).join(' ')} O valor foi calculado e ainda não foi pago. A NOSSA avisa quando enviar o pagamento.`)
  }
}

function ingerir(estacaoId: string, dataLeitura: string, milimetros: number, fonte: T.FonteDados = 'Inamet') {
  const existente = db.leituras.find((l) => l.estacaoId === estacaoId && l.data === dataLeitura)
  const mudou = !existente || existente.milimetros !== milimetros
  if (existente) { existente.milimetros = milimetros; existente.recebidoEm = agora() } else db.leituras.push({ estacaoId, data: dataLeitura, milimetros, fonte, recebidoEm: agora() })
  const estacao = estacaoPorId(estacaoId)!
  const evento: T.Evento = { id: novoId(), fonte, tipo: 'ChuvaDiaria', provincia: estacao.provincia, descricao: `${estacao.nome}: ${mm(milimetros)} em ${data(dataLeitura)}`, payloadJson: JSON.stringify({ estacaoId, data: dataLeitura, milimetros }), recebidoEm: agora() }
  if (mudou) db.eventos.unshift(evento)
  return { evento, mudou, estacao }
}

// ---------- Casos e missões ----------

const DECISOES: Record<T.TipoCaso, T.DecisaoPossivel[]> = {
  AutorizarIndemnizacao: [{ codigo: 'Autorizar', nome: 'Autorizar indemnização', exigeMotivo: false }, { codigo: 'Suspender', nome: 'Suspender com motivo', exigeMotivo: true }, { codigo: 'PedirVistoria', nome: 'Pedir vistoria ao inspector', exigeMotivo: true }],
  ReclamacaoAgricultor: [{ codigo: 'Responder', nome: 'Responder e fechar', exigeMotivo: true }, { codigo: 'PedirVistoria', nome: 'Pedir vistoria ao inspector', exigeMotivo: true }, { codigo: 'Rejeitar', nome: 'Não dar razão', exigeMotivo: true }],
  QualidadeDados: [{ codigo: 'AguardarDados', nome: 'Aguardar dados da estação', exigeMotivo: true }, { codigo: 'FonteAlternativa', nome: 'Usar fonte alternativa homologada', exigeMotivo: true }, { codigo: 'PedirVistoria', nome: 'Pedir vistoria ao inspector', exigeMotivo: true }],
  Vistoria: [{ codigo: 'Fechar', nome: 'Fechar com relatório', exigeMotivo: true }],
}
const NOME_TIPO: Record<T.TipoCaso, string> = { AutorizarIndemnizacao: 'Autorizar indemnização', ReclamacaoAgricultor: 'Reclamação do agricultor', QualidadeDados: 'Qualidade dos dados', Vistoria: 'Vistoria' }

function criarCasoInterno(c: T.CriarCaso, prioridade: T.Prioridade = 'Media') {
  db.seq.caso += 1
  const a = db.apolices.find((x) => x.id === c.apoliceId)
  const agricultor = db.agricultores.find((x) => x.id === c.agricultorId)
  const caso: T.Caso = {
    id: novoId(), protocolo: `PR-${String(db.seq.caso).padStart(4, '0')}`, tipo: c.tipo, tipoNome: NOME_TIPO[c.tipo], estado: 'Aberto', prioridade,
    titulo: c.titulo, descricao: c.descricao, agricultorId: c.agricultorId, agricultorNome: agricultor?.nome ?? '', apoliceId: c.apoliceId ?? null, numeroApolice: a?.numero ?? null,
    criadoEm: agora(), actualizadoEm: agora(), decisao: null, decisoesPossiveis: DECISOES[c.tipo],
    mensagens: [{ id: novoId(), autor: c.tipo === 'ReclamacaoAgricultor' ? 'Agricultor' : 'Sistema', nome: c.tipo === 'ReclamacaoAgricultor' ? agricultor?.nome ?? 'Agricultor' : 'Plataforma', texto: c.descricao, quando: agora(), visivelAgricultor: c.tipo === 'ReclamacaoAgricultor' }],
  }
  db.casos.unshift(caso)
  auditar('Caso aberto', caso.protocolo, `${caso.tipoNome}: ${caso.titulo}`)
  return caso
}

function criarMissao(a: ApoliceDb, motivo: string, casoId: string | null = null) {
  db.seq.missao += 1
  const parcela = db.parcelas.find((p) => p.id === a.parcelaId)
  const fazenda = parcela && db.fazendas.find((f) => f.id === parcela.fazendaId)
  const m: T.Missao = { id: novoId(), codigo: `MI-${String(db.seq.missao).padStart(3, '0')}`, casoId, apoliceId: a.id, numeroApolice: a.numero, agricultorNome: db.agricultores.find((x) => x.id === a.agricultorId)?.nome ?? '', fazendaNome: fazenda?.nome ?? '', municipio: fazenda?.localizacao.municipio ?? '', provinciaNome: fazenda?.localizacao.provinciaNome ?? '', motivo, prazo: somarDias(hoje(), 5), estado: 'Atribuida', relatorio: null }
  db.missoes.unshift(m)
  auditar('Missão atribuída', m.codigo, `${a.numero}: ${motivo}`)
  return m
}

function obterCaso(id: string) { return db.casos.find((c) => c.id === id) ?? falha(404, 'Caso não encontrado.') }

// ---------- Cotação, apólice, explicação ----------

function cotar(p: T.PedidoCotacao, dataAdesao = hoje()): T.Cotacao {
  const parcela = db.parcelas.find((x) => x.id === p.parcelaId) ?? falha(404, 'Parcela não encontrada.')
  const fazenda = fazendaDaParcela(parcela.id)!
  const params = versaoActiva().parametros
  const produto = parcela.cultura === 'Milho' ? produtoActual() : null
  const estacao = ESTACOES.find((e) => e.provincia === fazenda.localizacao.provincia) ?? null
  const motivos: string[] = []
  if (!produto) motivos.push(`Ainda não temos seguro para a cultura ${nomeCultura(parcela.cultura)}.`)
  if (!estacao) motivos.push(`Não há estação meteorológica na província ${nomeProvincia(fazenda.localizacao.provincia)} para medir a chuva da sua lavra.`)
  const prazoAte = produto ? somarDias(p.dataSementeira, params.prazoAdesaoDiasAposSementeira) : null
  if (prazoAte && dataAdesao > prazoAte) motivos.push(`O prazo para aderir terminou. Semeou a ${data(p.dataSementeira)} e só podia aderir até ${data(prazoAte)} (${params.prazoAdesaoDiasAposSementeira} dias depois da sementeira).`)
  const capital = p.capital ?? (produto ? parcela.areaHectares * params.capitalPorHectare : 0)
  if (produto && capital <= 0) motivos.push('O valor seguro (capital) tem de ser maior que zero.')
  const distancia = estacao && fazenda.localizacao.latitude != null && fazenda.localizacao.longitude != null ? Math.round(distanciaKm(fazenda.localizacao.latitude, fazenda.localizacao.longitude, estacao.latitude, estacao.longitude) * 10) / 10 : null
  const r = produto ? calcularPremio(capital, { taxa: params.taxaPremio, margemPercentual: params.margemPercentual, impostoPercentual: params.impostoPercentual }) : null
  const onde = !estacao ? 'numa estação meteorológica' : distancia == null ? `na estação ${estacao.nome}` : `na estação ${estacao.nome}, a cerca de ${Math.round(distancia)} km da sua lavra`
  return {
    elegivel: motivos.length === 0, motivosRecusa: motivos, parcelaId: parcela.id, dataSementeira: p.dataSementeira, dataAdesao, prazoAdesaoAte: prazoAte,
    produto: produto && resumoProduto(params), estacao, distanciaEstacaoKm: distancia, capital,
    capitalExplicacao: produto ? (p.capital ? `Capital escolhido por si: ${valor(capital)} AOA.` : `${String(parcela.areaHectares).replace('.', ',')} ha × ${valor(params.capitalPorHectare)} AOA por hectare = ${valor(capital)} AOA.`) : null,
    premio: r && { ...r, passos: [
      `Prémio puro: capital ${valor(capital)} × ${String(params.taxaPremio * 100).replace('.', ',')}% = ${valor(r.puro)} AOA`,
      `Margem: ${valor(r.puro)} × ${String(params.margemPercentual * 100).replace('.', ',')}% = ${valor(r.margem)} AOA`,
      `Imposto: (${valor(r.puro)} + ${valor(r.margem)}) × ${String(params.impostoPercentual * 100).replace('.', ',')}% = ${valor(r.imposto)} AOA`,
      `Total a pagar: ${valor(r.puro)} + ${valor(r.margem)} + ${valor(r.imposto)} = ${valor(r.total)} AOA`] },
    fases: produto ? params.fases.map((f) => {
      const inicio = somarDias(p.dataSementeira, f.diaInicio)
      const fim = somarDias(p.dataSementeira, f.diaFim)
      const maximo = Math.round(capital * f.pesoCapital * 100) / 100
      return { nome: f.nome, dataInicio: inicio, dataFim: fim, pesoCapital: f.pesoCapital, valorMaximo: maximo, gatilhoMm: f.gatilhoMm, saidaMm: f.saidaMm,
        mensagemSimples: `${f.nome} (${data(inicio)} a ${data(fim)}): se chover menos de ${mm(f.gatilhoMm)} nesta fase, começa a receber; com ${mm(f.saidaMm)} ou menos recebe o máximo de ${valor(maximo)} AOA.`,
        equivalenciaChuva: `${mm(f.gatilhoMm)} de chuva = ${f.gatilhoMm} litros de água em cada metro quadrado de terra (cerca de ${String(f.gatilhoMm / 10).replace('.', ',')} baldes de 10 litros).` }
    }) : [],
    avisoRiscoBase: `Este seguro paga conforme a chuva medida ${onde}, e não a chuva que cai exactamente na sua lavra. Por isso pode ter perdas e não receber, ou receber sem ter perdas.`,
  }
}

function distanciaKm(lat1: number, lon1: number, lat2: number, lon2: number) {
  const r = (x: number) => (x * Math.PI) / 180
  const a = Math.sin(r(lat2 - lat1) / 2) ** 2 + Math.cos(r(lat1)) * Math.cos(r(lat2)) * Math.sin(r(lon2 - lon1) / 2) ** 2
  return 6371 * 2 * Math.atan2(Math.sqrt(a), Math.sqrt(1 - a))
}

function criarApolice(p: T.PedidoCotacao, cenario: T.CenarioDemo | null = null, dataAdesao = hoje()): ApoliceDb {
  const c = cotar(p, dataAdesao)
  const parcela = db.parcelas.find((x) => x.id === p.parcelaId)!
  const agricultorId = fazendaDaParcela(parcela.id)!.agricultorId
  db.seq.apolice += 1
  const v = versaoActiva()
  const a: ApoliceDb = {
    id: novoId(), numero: `NS-2026-${String(db.seq.apolice).padStart(4, '0')}`, parcelaId: parcela.id, produtoId: c.produto?.id ?? null, estacaoId: c.estacao?.id ?? null,
    capital: c.capital, dataSementeira: p.dataSementeira, estado: c.elegivel ? 'AguardaPagamento' : 'Recusada', estadoNome: c.elegivel ? 'A aguardar pagamento' : 'Recusada',
    motivoRecusa: c.elegivel ? null : c.motivosRecusa.join(' '), premioPuro: c.premio?.puro ?? 0, margem: c.premio?.margem ?? 0, imposto: c.premio?.imposto ?? 0, premioTotal: c.premio?.total ?? 0,
    dataAdesao, dataActivacao: null, versao: v.versao, agricultorId, cenario,
  }
  db.apolices.push(a)
  v.apolicesNestaVersao += c.elegivel ? 1 : 0
  if (!c.elegivel) notificar(agricultorId, a.id, 'ApoliceRecusada', 'Pedido de seguro recusado', `Não foi possível aceitar o pedido ${a.numero}. ${a.motivoRecusa}`)
  auditar(c.elegivel ? 'Pedido de adesão' : 'Pedido recusado', a.numero, c.elegivel ? `Prémio ${aoa(a.premioTotal)}, a aguardar pagamento.` : a.motivoRecusa ?? '')
  return a
}

function activar(a: ApoliceDb, dataActivacao = hoje()) {
  if (a.estado !== 'AguardaPagamento') falha(400, `Só é possível pagar uma apólice a aguardar pagamento. Estado actual: ${a.estadoNome}.`)
  a.estado = 'Activa'; a.estadoNome = 'Activa'; a.dataActivacao = dataActivacao
  const p = parametrosDaVersao(a.versao)
  const estacao = estacaoPorId(a.estacaoId)
  notificar(a.agricultorId, a.id, 'ApoliceActiva', 'Apólice activa', `A apólice ${a.numero} está activa. Pagou ${valor(a.premioTotal)} AOA. Medimos a chuva na estação ${estacao?.nome}. Recebe dinheiro se chover menos de ${p.fases.map((f) => `${mm(f.gatilhoMm)} na ${f.nome}`).join(' ou ')} (1 mm = 1 litro por metro quadrado).`)
  auditar('Prémio pago (simulado)', a.numero, `${aoa(a.premioTotal)}. Apólice activa.`)
}

function explicar(a: ApoliceDb): T.Explicacao {
  const estacao = estacaoPorId(a.estacaoId)
  const fases = a.estado === 'Activa' || a.estado === 'Encerrada' ? avaliar(a) : []
  const c = consolidar(fases, a.capital)
  const ind = db.indemnizacoes.find((i) => i.apoliceId === a.id) ?? null
  const params = parametrosDaVersao(a.versao)
  const decisao: T.Decisao =
    a.estado === 'Recusada' ? { estado: 'Recusada', titulo: 'Pedido recusado', valor: null, mensagem: a.motivoRecusa ?? 'Pedido recusado.', passos: [], indemnizacao: null }
      : a.estado === 'Cotada' || a.estado === 'AguardaPagamento' ? { estado: 'PorActivar', titulo: 'Apólice ainda não activa', valor: null, mensagem: 'A cobertura começa depois do pagamento do prémio.', passos: [], indemnizacao: null }
        : ind && ind.valorCalculado > 0 ? { estado: 'ComIndemnizacao', titulo: `Indemnização calculada: ${valor(ind.valorCalculado)} AOA`, valor: ind.valorCalculado, mensagem: ind.explicacao, passos: c.passos, indemnizacao: ind }
          : ind ? { estado: 'SemIndemnizacao', titulo: 'Sem indemnização', valor: 0, mensagem: ind.explicacao, passos: c.passos, indemnizacao: ind }
            : c.suspensa ? { estado: 'Suspensa', titulo: 'Decisão suspensa por falta de dados', valor: null, mensagem: 'Faltam leituras de chuva da estação. Sem pelo menos 80% dos dias não decidimos (o valor não é zero, fica por decidir).', passos: c.passos, indemnizacao: null }
              : { estado: 'EmCurso', titulo: 'Ainda sem decisão', valor: null, mensagem: `Estamos a medir a chuva: ${fases.filter((f) => f.estado === 'Fechada').length} de ${fases.length} fases fechadas.`, passos: c.passos, indemnizacao: null }
  const leituras = estacao ? leiturasDe(estacao.id).filter((l) => l.data >= a.dataSementeira) : []
  const fazenda = fazendaDaParcela(a.parcelaId)
  const alertas = db.eventos.filter((e) => e.tipo === 'AlertaSeca' && e.provincia === fazenda?.localizacao.provincia)
  const fontes: T.FonteDadosResumo[] = [
    estacao && leituras.length ? { fonte: 'INAMET', papel: 'Decide o pagamento', quantidade: leituras.length, descricao: `${leituras.length} leituras diárias de chuva da estação ${estacao.nome}${leituras.some((l) => l.fonte === 'Simulada') ? ' (simuladas para a demonstração, no lugar do INAMET).' : '.'}` }
      : { fonte: 'INAMET', papel: 'Decide o pagamento', quantidade: 0, descricao: estacao ? `Ainda não chegaram leituras da estação ${estacao.nome}.` : 'Sem estação atribuída.' },
    { fonte: 'GGPEN', papel: 'Só aviso', quantidade: alertas.length, descricao: `${alertas.length} ${alertas.length === 1 ? 'alerta' : 'alertas'} de seca para ${fazenda?.localizacao.provinciaNome ?? 'a província'}. Não mudam o pagamento.` },
  ]
  const linha: T.ItemLinhaTempo[] = [{ quando: `${a.dataAdesao}T09:00:00Z`, tipo: 'Adesao', fonte: 'Plataforma', descricao: `Pedido de adesão ${a.numero}.` }]
  if (a.estado === 'Recusada') linha.push({ quando: `${a.dataAdesao}T09:01:00Z`, tipo: 'Recusa', fonte: 'Plataforma', descricao: a.motivoRecusa ?? 'Pedido recusado.' })
  if (a.dataActivacao) linha.push({ quando: `${a.dataActivacao}T09:30:00Z`, tipo: 'Activacao', fonte: 'Plataforma', descricao: `Prémio pago (${valor(a.premioTotal)} AOA). Apólice activa.` })
  linha.push(...leituras.map((l) => ({ quando: l.recebidoEm, tipo: 'Chuva', fonte: 'INAMET', descricao: `${data(l.data)}: ${mm(l.milimetros)} (${l.milimetros} litros por metro quadrado).` })))
  linha.push(...alertas.map((e) => ({ quando: e.recebidoEm, tipo: 'AlertaSeca', fonte: 'GGPEN', descricao: `${e.descricao} (só aviso, não paga).` })))
  fases.filter((f) => f.estado !== 'EmObservacao').forEach((f) => linha.push({ quando: `${f.dataFim}T23:00:00Z`, tipo: f.estado === 'Fechada' ? 'FaseFechada' : 'FaseSuspensa', fonte: 'Motor paramétrico', descricao: `${f.nome}: ${f.explicacao}` }))
  if (ind) {
    linha.push({ quando: ind.calculadaEm, tipo: 'Decisao', fonte: 'Motor paramétrico', descricao: ind.explicacao })
    if (ind.autorizadaEm) linha.push({ quando: ind.autorizadaEm, tipo: 'Autorizacao', fonte: 'NOSSA', descricao: `Indemnização autorizada por ${ind.autorizadaPor}.` })
    if (ind.pagaEm) linha.push({ quando: ind.pagaEm, tipo: 'Pagamento', fonte: 'NOSSA', descricao: `Pagamento simulado enviado: ${aoa(ind.valorCalculado)}.` })
  }
  linha.sort((x, y) => x.quando.localeCompare(y.quando))
  const r = calcularPremio(a.capital, { taxa: params.taxaPremio, margemPercentual: params.margemPercentual, impostoPercentual: params.impostoPercentual })
  return {
    apolice: publico(a), produto: a.produtoId ? resumoProduto(params) : null, estacao,
    premio: a.produtoId ? { ...r, passos: [`Prémio puro: capital ${valor(a.capital)} × ${String(params.taxaPremio * 100).replace('.', ',')}% = ${valor(r.puro)} AOA`, `Margem: ${valor(r.puro)} × ${String(params.margemPercentual * 100).replace('.', ',')}% = ${valor(r.margem)} AOA`, `Imposto: (${valor(r.puro)} + ${valor(r.margem)}) × ${String(params.impostoPercentual * 100).replace('.', ',')}% = ${valor(r.imposto)} AOA`, `Total a pagar: ${valor(r.total)} AOA`] } : null,
    fases, decisao, fontes, linhaTempo: linha,
  }
}

function publico(a: ApoliceDb): T.Apolice {
  const { versao: _v, agricultorId: _a, cenario: _c, ...resto } = a
  return resto
}

// ---------- Cenários ----------

type Perfil = { nome: string; email: string; nif: string; telefone: string; fazenda: string; parcela: string; cultura: T.Cultura; area: number }
const PERFIS: Record<string, Perfil> = {
  A: { nome: '[DEMO] Mateus Kandimba · Cenário A', email: 'demo.cenario-a@cadelabs.ao', nif: 'DEMO000A', telefone: '923000001', fazenda: 'Lavra Demo A', parcela: 'Parcela de milho', cultura: 'Milho', area: 2 },
  B: { nome: '[DEMO] Teresa Ndala · Cenário B', email: 'demo.cenario-b@cadelabs.ao', nif: 'DEMO000B', telefone: '923000002', fazenda: 'Lavra Demo B', parcela: 'Parcela de milho', cultura: 'Milho', area: 2 },
  C: { nome: '[DEMO] Domingos Kalei · Cenário C', email: 'demo.cenario-c@cadelabs.ao', nif: 'DEMO000C', telefone: '923000005', fazenda: 'Lavra Demo C', parcela: 'Parcela de milho', cultura: 'Milho', area: 2 },
  CulturaSemProduto: { nome: '[DEMO] Paulo Chissola · Cenário B2 (cultura sem seguro)', email: 'demo.cenario-b2-cultura@cadelabs.ao', nif: 'DEMO0B2C', telefone: '923000003', fazenda: 'Lavra Demo B2 cultura', parcela: 'Parcela de mandioca', cultura: 'Mandioca', area: 1 },
  ForaDoPrazo: { nome: '[DEMO] Rosa Tchipa · Cenário B2 (fora do prazo)', email: 'demo.cenario-b2-prazo@cadelabs.ao', nif: 'DEMO0B2P', telefone: '923000004', fazenda: 'Lavra Demo B2 prazo', parcela: 'Parcela de milho', cultura: 'Milho', area: 2 },
}

function removerAgricultor(id: string) {
  const fazendas = db.fazendas.filter((f) => f.agricultorId === id).map((f) => f.id)
  const parcelas = db.parcelas.filter((p) => fazendas.includes(p.fazendaId)).map((p) => p.id)
  const apolices = db.apolices.filter((a) => parcelas.includes(a.parcelaId)).map((a) => a.id)
  db.agricultores = db.agricultores.filter((a) => a.id !== id)
  db.fazendas = db.fazendas.filter((f) => f.agricultorId !== id)
  db.parcelas = db.parcelas.filter((p) => !fazendas.includes(p.fazendaId))
  db.apolices = db.apolices.filter((a) => !apolices.includes(a.id))
  db.indemnizacoes = db.indemnizacoes.filter((i) => !apolices.includes(i.apoliceId))
  db.casos = db.casos.filter((c) => c.agricultorId !== id)
  db.missoes = db.missoes.filter((m) => !apolices.includes(m.apoliceId))
  db.notificacoes = db.notificacoes.filter((n) => n.agricultorId !== id)
}

function criarPerfil(p: Perfil, cenario: T.CenarioDemo, provincia: T.Provincia = 'Huila', municipio = 'Lubango', lat = -14.95, lon = 13.55) {
  const ag = { id: novoId(), nome: p.nome, email: p.email, nif: p.nif, telefone: p.telefone, cenario }
  db.agricultores.push(ag)
  const fz: T.Fazenda = { id: novoId(), agricultorId: ag.id, nome: p.fazenda, areaHectares: p.area, localizacao: { provincia, provinciaNome: nomeProvincia(provincia), municipio, comuna: null, referencia: 'Lavra de demonstração', latitude: lat, longitude: lon, precisaoMetros: 15, origem: 'Gps' } }
  db.fazendas.push(fz)
  const pc: T.Parcela = { id: novoId(), fazendaId: fz.id, nome: p.parcela, cultura: p.cultura, culturaNome: nomeCultura(p.cultura), areaHectares: p.area }
  db.parcelas.push(pc)
  return { ag, fz, pc }
}

function criarCenario(c: T.CenarioDemo, variante?: T.VarianteRecusa): T.DemoCenario {
  if (c === 'B2') {
    const v = variante ?? 'CulturaSemProduto'
    db.agricultores.filter((a) => a.email === PERFIS[v].email).forEach((a) => removerAgricultor(a.id))
    const { ag, fz, pc } = criarPerfil(PERFIS[v], 'B2')
    const sementeira = somarDias(hoje(), v === 'ForaDoPrazo' ? -30 : -5)
    const a = criarApolice({ parcelaId: pc.id, dataSementeira: sementeira }, 'B2')
    auditar('Cenário carregado', `B2-${v}`, 'Pedido recusado pela elegibilidade.')
    return { cenario: `B2-${v}`, descricao: v === 'ForaDoPrazo' ? 'Milho semeado há 30 dias: o prazo de adesão (15 dias após a sementeira) já passou.' : 'Mandioca: ainda não existe produto de seguro para esta cultura.', proximoPasso: 'Mostrar o motivo da recusa e a notificação "Pedido de seguro recusado".', agricultorId: ag.id, fazendaId: fz.id, parcelaId: pc.id, apolice: publico(a), explicacao: explicar(a) }
  }
  // A, B e C partilham a estação de Lubango e as datas: criar um apaga os outros (como no back).
  db.agricultores.filter((a) => a.cenario === 'A' || a.cenario === 'B' || a.cenario === 'C').forEach((a) => removerAgricultor(a.id))
  const sementeira = somarDias(hoje(), -60)
  db.leituras = db.leituras.filter((l) => !(l.estacaoId === 'e-lubango' && l.data >= sementeira))
  const { ag, fz, pc } = criarPerfil(PERFIS[c], c)
  const a = criarApolice({ parcelaId: pc.id, dataSementeira: sementeira }, c, somarDias(sementeira, 3))
  activar(a, somarDias(sementeira, 3))
  ROTEIRO_FASE1.forEach((mmDia, i) => db.leituras.push({ estacaoId: 'e-lubango', data: somarDias(sementeira, i), milimetros: mmDia, fonte: 'Inamet', recebidoEm: `${somarDias(sementeira, i + 1)}T06:10:00Z` }))
  auditar('Cenário carregado', `Cenário ${c}`, `Apólice ${a.numero} activa; fase 1 fechada com 74 mm.`)
  const total = c === 'A' ? 44 : c === 'B' ? 112 : 33
  return {
    cenario: c, agricultorId: ag.id, fazendaId: fz.id, parcelaId: pc.id, apolice: publico(a), explicacao: explicar(a),
    descricao: `Apólice activa de milho (2 ha, capital 500 000 AOA) na Huíla. Fase 1 fechada com 74 mm (sem perda). ` + (c === 'A' ? 'Na floração vão chegar 44 mm no total, abaixo do gatilho de 90 mm → indemnização de 230 000 AOA.' : c === 'B' ? 'Na floração vão chegar 112 mm no total, acima do gatilho de 90 mm → sem indemnização.' : `Na floração a estação falha 11 de 30 dias (${total} mm nos dias com leitura) → decisão suspensa, nunca zero.`),
    proximoPasso: 'Avançar 10 dias de chuva (INAMET) três vezes para fechar a floração.',
  }
}

function avancar(c: T.CenarioDemo): T.DemoAvancar {
  if (c !== 'A' && c !== 'B' && c !== 'C') falha(400, 'Só os cenários A, B e C avançam.')
  const a = db.apolices.find((x) => x.cenario === c) ?? falha(404, `O cenário ${c} ainda não existe. Carregue-o primeiro na consola.`)
  const roteiro: (number | null)[] = c === 'A' ? ROTEIRO_FASE2_A : c === 'B' ? ROTEIRO_FASE2_B : ROTEIRO_FASE2_C
  const inicio = somarDias(a.dataSementeira, 30)
  const progresso = (a as ApoliceDb & { diaDemo?: number }).diaDemo ?? 0
  const ate = Math.min(30, progresso + 10)
  const enviadas: T.LeituraEnviada[] = []
  for (let dia = progresso + 1; dia <= ate; dia++) {
    const v = roteiro[dia - 1]
    if (v === null) continue
    const r = ingerir('e-lubango', somarDias(inicio, dia - 1), v)
    enviadas.push({ dia, data: somarDias(inicio, dia - 1), milimetros: v, eventoNovo: r.mudou, acumuladoMudou: r.mudou })
  }
  ;(a as ApoliceDb & { diaDemo?: number }).diaDemo = ate
  const acumulado = avaliar(a)[1]?.acumuladoMm ?? 0
  if (enviadas.length) notificar(a.agricultorId, a.id, 'AlertaChuva', `Chegou a chuva de ${enviadas.length} dias`, `Na estação INAMET Lubango choveu ${mm(enviadas.reduce((s, l) => s + l.milimetros, 0))} nestes dias. Fase 2 · Floração: ${mm(acumulado)} de ${mm(90)} até agora.`)
  reavaliar('e-lubango')
  const bloco = Math.ceil(ate / 10)
  auditar('Leituras INAMET recebidas', a.numero, `Dias ${progresso + 1}–${ate} da floração (${enviadas.length} leituras).`)
  return { cenario: c, bloco, totalBlocos: 3, diaAtual: ate, diasNaFase: 30, leiturasEnviadas: enviadas, explicacao: explicar(a),
    mensagem: progresso >= 30 ? 'A floração já tinha os 30 dias de chuva: nada a enviar. A decisão está tomada.' : bloco >= 3 ? `Bloco 3 de 3 enviado (dias ${progresso + 1}–${ate}). A floração fechou e a decisão foi emitida.` : `Bloco ${bloco} de 3 enviado (dias ${progresso + 1}–${ate}). Faltam ${3 - bloco} bloco${3 - bloco > 1 ? 's' : ''}.` }
}

/** Carteira fictícia: 18 agricultores em 4 províncias com estação + 2 sem estação. */
function carteira() {
  db.agricultores.filter((a) => a.carteira).forEach((a) => removerAgricultor(a.id))
  const nomes = ['Albertina Cassoma', 'Bento Chiyaka', 'Celeste Ngueve', 'Dário Kapingala', 'Esperança Muhongo', 'Fernando Tchiwale', 'Graça Lussati', 'Horácio Sakaita', 'Isabel Nangolo', 'José Kalandula', 'Laurinda Chilombo', 'Manuel Wapota', 'Natália Kassoma', 'Óscar Lumbo', 'Paula Kalukembe', 'Quintino Ndumba', 'Rita Sapalo', 'Sebastião Kahala', 'Teresa Nguli', 'Vicente Tchoya']
  const locais: [T.Provincia, string, number, number, string][] = [['Huambo', 'Caála', -12.85, 15.56, 'e-huambo'], ['Benguela', 'Ganda', -13.02, 14.63, 'e-benguela'], ['CuanzaSul', 'Seles', -11.4, 14.3, 'e-sumbe'], ['Malanje', 'Cacuso', -9.42, 15.75, 'e-malanje'], ['Bie', 'Kuito', -12.38, 16.93, '']]
  let semente = 7
  const aleatorio = () => ((semente = (semente * 16807) % 2147483647) / 2147483647)
  // Chuva diária por estação nos últimos 90 dias (dias antigos completos; últimos 3 dias ainda por chegar).
  for (const [, , , , est] of locais) {
    if (!est) continue
    db.leituras = db.leituras.filter((l) => !(l.estacaoId === est && l.fonte === 'Simulada'))
    const seca = est === 'e-benguela'
    for (let d = 90; d >= 3; d--) db.leituras.push({ estacaoId: est, data: somarDias(hoje(), -d), milimetros: Math.round((aleatorio() < (seca ? 0.18 : 0.42) ? aleatorio() * (seca ? 7 : 11) : 0) * 10) / 10, fonte: 'Simulada', recebidoEm: `${somarDias(hoje(), -d + 1)}T06:10:00Z` })
  }
  let criadas = 0
  nomes.forEach((nome, i) => {
    const [prov, mun, lat, lon] = locais[i % locais.length]
    const cultura: T.Cultura = i % 7 === 6 ? 'Feijao' : 'Milho'
    const area = [1, 1.5, 2, 3, 0.5][i % 5]
    const { pc } = criarPerfil({ nome, email: `carteira${i}@exemplo.ao`, nif: `CART${String(i).padStart(4, '0')}`, telefone: `92300${String(1000 + i)}`, fazenda: `Lavra ${mun} ${i + 1}`, parcela: `Parcela ${cultura === 'Milho' ? 'de milho' : 'de feijão'}`, cultura, area }, 'A', prov, mun, lat + aleatorio() * 0.1, lon + aleatorio() * 0.1)
    db.agricultores[db.agricultores.length - 1].cenario = null
    db.agricultores[db.agricultores.length - 1].carteira = true
    const antiga = i % 3 === 0
    const sementeira = somarDias(hoje(), antiga ? -75 : -40)
    const a = criarApolice({ parcelaId: pc.id, dataSementeira: sementeira }, null, somarDias(sementeira, 4))
    if (a.estado === 'AguardaPagamento' && i % 9 !== 4) activar(a, somarDias(sementeira, 5))
    criadas++
  })
  locais.forEach(([, , , , est]) => est && reavaliar(est))
  db.indemnizacoes.filter((x) => x.estado === 'Autorizada' && x.valorCalculado > 0).slice(0, 2).forEach((x) => { x.estado = 'PagaSimulada'; x.estadoNome = 'Paga (simulação)'; x.pagaEm = agora() })
  auditar('Carteira fictícia carregada', 'Demo', `${criadas} apólices em 5 províncias.`)
  return { apolicesCriadas: criadas }
}

// ---------- Impacto de parâmetros ----------

function simularImpacto(p: T.ParametrosProduto): T.ImpactoParametros {
  const v = versaoActiva()
  const activas = db.apolices.filter((a) => a.estado === 'Activa' || a.estado === 'Encerrada')
  const pr = (capital: number, x: T.ParametrosProduto) => calcularPremio(capital, { taxa: x.taxaPremio, margemPercentual: x.margemPercentual, impostoPercentual: x.impostoPercentual }).total
  const ind = (a: ApoliceDb, x: T.ParametrosProduto) => consolidar(x.fases.map((f, i) => avaliarFase({ ...f, id: `f${i}` }, a.capital, a.dataSementeira, leiturasDe(a.estacaoId), hoje(), '')), a.capital).total
  const porApolice = activas.map((a) => ({ apoliceId: a.id, numero: a.numero, premioActual: a.premioTotal, premioProposto: pr(a.capital, p), indemnizacaoActual: ind(a, parametrosDaVersao(a.versao)), indemnizacaoProposta: ind(a, p) }))
  const soma = (k: keyof (typeof porApolice)[number]) => porApolice.reduce((s, x) => s + (x[k] as number), 0)
  const nVersao = db.apolices.filter((a) => a.versao === v.versao && a.estado !== 'Recusada').length
  return {
    capitalExemplo: 500_000, premioExemploActual: pr(500_000, v.parametros), premioExemploProposto: pr(500_000, p), porApolice,
    totalPremioActual: soma('premioActual'), totalPremioProposto: soma('premioProposto'), totalIndemnizacaoActual: soma('indemnizacaoActual'), totalIndemnizacaoProposta: soma('indemnizacaoProposta'),
    versaoActual: v.versao, apolicesNaVersaoActual: nVersao,
    aviso: `As apólices em vigor mantêm as condições da versão contratada (${nVersao} ${nVersao === 1 ? 'apólice' : 'apólices'} na versão ${v.versao}). A nova versão aplica-se a novos pedidos e às regras de operação (limite de autorização).`,
  }
}

// ---------- Api ----------

export const clientMock: Api = {
  origem: 'mock',
  disponivel: () => true,

  provincias: () => responder(() => PROVINCIAS),
  culturas: () => responder(() => CULTURAS),
  estacoes: () => responder(() => ESTACOES),
  produtos: () => responder(() => [produtoActual()]),

  agricultores: () => responder(() => db.agricultores.map(({ id, nome, email, nif, telefone }) => ({ id, nome, email, nif, telefone }))),
  agricultor: (id) => responder(() => db.agricultores.find((a) => a.id === id) ?? falha(404, 'Agricultor não encontrado.')),
  criarAgricultor: (c) => responder(() => {
    if (!c.nome.trim()) falha(400, 'O nome é obrigatório.')
    if (db.agricultores.some((a) => a.nif === c.nif)) falha(400, 'Já existe um agricultor com este NIF ou BI.')
    const a = { id: novoId(), nome: c.nome.trim(), email: c.email, nif: c.nif, telefone: c.telefone ?? null, cenario: null }
    db.agricultores.push(a)
    auditar('Agricultor registado', a.nome, a.nif)
    return a
  }),
  fazendas: (agricultorId) => responder(() => db.fazendas.filter((f) => !agricultorId || f.agricultorId === agricultorId)),
  criarFazenda: (c) => responder(() => {
    if (c.areaHectares <= 0) falha(400, 'A área da fazenda tem de ser maior que zero.')
    const f: T.Fazenda = { id: novoId(), agricultorId: c.agricultorId, nome: c.nome, areaHectares: c.areaHectares, localizacao: { ...c.localizacao, provinciaNome: nomeProvincia(c.localizacao.provincia) } }
    db.fazendas.push(f)
    auditar('Fazenda registada', f.nome, `${f.localizacao.provinciaNome}, ${f.localizacao.municipio}`)
    return f
  }),
  parcelas: (fazendaId) => responder(() => db.parcelas.filter((p) => !fazendaId || p.fazendaId === fazendaId)),
  criarParcela: (c) => responder(() => {
    const f = db.fazendas.find((x) => x.id === c.fazendaId) ?? falha(404, 'Fazenda não encontrada.')
    const usada = db.parcelas.filter((p) => p.fazendaId === f.id).reduce((s, p) => s + p.areaHectares, 0)
    if (c.areaHectares <= 0) falha(400, 'A área da parcela tem de ser maior que zero.')
    if (usada + c.areaHectares > f.areaHectares + 1e-9) falha(400, `A soma das parcelas (${usada + c.areaHectares} ha) passa a área da fazenda (${f.areaHectares} ha).`)
    const p: T.Parcela = { id: novoId(), fazendaId: f.id, nome: c.nome, cultura: c.cultura, culturaNome: nomeCultura(c.cultura), areaHectares: c.areaHectares }
    db.parcelas.push(p)
    return p
  }),

  cotar: (p) => responder(() => cotar(p)),
  apolices: (agricultorId) => responder(() => db.apolices.filter((a) => !agricultorId || a.agricultorId === agricultorId).map(publico)),
  apolice: (id) => responder(() => publico(db.apolices.find((a) => a.id === id) ?? falha(404, 'Apólice não encontrada.'))),
  criarApolice: (p) => responder(() => publico(criarApolice(p))),
  pagarPremio: (id) => responder(() => {
    const a = db.apolices.find((x) => x.id === id) ?? falha(404, 'Apólice não encontrada.')
    activar(a)
    return publico(a)
  }),
  explicacao: (id) => responder(() => explicar(db.apolices.find((a) => a.id === id) ?? falha(404, 'Apólice não encontrada.'))),
  pagarIndemnizacao: (apoliceId) => responder(() => {
    const i = db.indemnizacoes.find((x) => x.apoliceId === apoliceId) ?? falha(400, 'Esta apólice ainda não tem decisão de indemnização.')
    return pagarInd(i)
  }),

  eventos: (limite = 50) => responder(() => db.eventos.slice(0, limite)),
  chuvaInamet: (c) => responder(() => {
    const r = ingerir(c.estacaoId, c.data, c.milimetros)
    const afectadas = db.apolices.filter((a) => a.estacaoId === c.estacaoId && a.estado === 'Activa')
    afectadas.forEach((a) => notificar(a.agricultorId, a.id, 'AlertaChuva', `Choveu ${mm(c.milimetros)} na estação`, `Choveu ${mm(c.milimetros)} na estação ${r.estacao.nome} (${c.milimetros} litros por metro quadrado) em ${data(c.data)}.`))
    reavaliar(c.estacaoId)
    auditar('Leitura INAMET manual', r.estacao.nome, `${data(c.data)}: ${mm(c.milimetros)}`)
    return { eventoId: r.evento.id, eventoNovo: r.mudou, estacaoId: c.estacaoId, estacaoNome: r.estacao.nome, data: c.data, milimetros: c.milimetros, fonte: 'Inamet' as const, acumuladoMudou: r.mudou,
      explicacaoSimples: `Choveu ${mm(c.milimetros)} em ${data(c.data)} na estação ${r.estacao.nome}: ${c.milimetros} litros de água em cada metro quadrado.`,
      apolicesAvaliadas: afectadas.map((a) => ({ apoliceId: a.id, numero: a.numero, estado: a.estado, fases: avaliar(a) })), notificacoesChuvaCriadas: afectadas.length }
  }),
  alertaGgpen: (al) => responder(() => {
    const e: T.Evento = { id: novoId(), fonte: 'Ggpen', tipo: 'AlertaSeca', provincia: al.provincia, descricao: al.descricao, payloadJson: JSON.stringify(al), recebidoEm: agora() }
    db.eventos.unshift(e)
    const afectadas = db.apolices.filter((a) => a.estado === 'Activa' && fazendaDaParcela(a.parcelaId)?.localizacao.provincia === al.provincia)
    afectadas.forEach((a) => notificar(a.agricultorId, a.id, 'AlertaChuva', 'Alerta de seca do GGPEN', `Alerta de seca do GGPEN na sua província (${nomeProvincia(al.provincia)}): ${al.descricao} O pagamento só depende da chuva medida pelo INAMET, em mm (1 mm = 1 litro por metro quadrado).`))
    auditar('Alerta GGPEN recebido', nomeProvincia(al.provincia), al.descricao)
    return { eventoId: e.id, eventoNovo: true, provincia: al.provincia, provinciaNome: nomeProvincia(al.provincia), data: al.data, descricao: al.descricao, apolicesNotificadas: afectadas.length, nota: 'O GGPEN só avisa e corrobora. O pagamento depende da chuva medida pelo INAMET.' }
  }),
  notificacoes: (agricultorId, desde) => responder(() => db.notificacoes.filter((n) => n.agricultorId === agricultorId && (!desde || n.criadaEm > desde))),
  marcarLida: (id) => responder(() => {
    const n = db.notificacoes.find((x) => x.id === id) ?? falha(404, 'Notificação não encontrada.')
    n.lida = true
    return n
  }),
  painel: () => responder(() => {
    const porEstado: Record<string, number> = {}
    db.apolices.forEach((a) => { porEstado[a.estado] = (porEstado[a.estado] ?? 0) + 1 })
    return {
      apolicesPorEstado: porEstado, totalApolices: db.apolices.length, ultimosEventos: db.eventos.slice(0, 10),
      ultimasDecisoes: db.indemnizacoes.slice(-10).reverse().map((i) => ({ apoliceId: i.apoliceId, numeroApolice: i.numeroApolice, estado: i.estadoNome, valor: i.valorCalculado, explicacao: i.explicacao, calculadaEm: i.calculadaEm })),
      totalCalculado: db.indemnizacoes.reduce((s, i) => s + i.valorCalculado, 0), totalPagoSimulado: db.indemnizacoes.filter((i) => i.estado === 'PagaSimulada').reduce((s, i) => s + i.valorCalculado, 0),
    }
  }),

  criarCenario: (c, v) => responder(() => criarCenario(c, v)),
  avancarCenario: (c) => responder(() => avancar(c)),
  limparDemo: () => responder(() => {
    const n = db.agricultores.length
    const versoes = db.versoes
    db = { ...dbVazia(), versoes }
    auditar('Demo limpa', 'Demo', `${n} agricultores removidos.`)
    return { agricultoresRemovidos: n }
  }),
  carteiraFicticia: () => responder(carteira),

  casos: (f) => responder(() => db.casos.filter((c) => (!f?.agricultorId || c.agricultorId === f.agricultorId) && (!f?.tipo || c.tipo === f.tipo) && (!f?.estado || c.estado === f.estado) && (!f?.prioridade || c.prioridade === f.prioridade))),
  caso: (id) => responder(() => db.casos.find((c) => c.id === id) ?? null),
  criarCaso: (c) => responder(() => {
    if (!c.descricao.trim()) falha(400, 'Descreva o problema em poucas palavras.')
    const caso = criarCasoInterno(c, 'Media')
    notificar(c.agricultorId, c.apoliceId ?? null, 'Caso', `Pedido ${caso.protocolo} recebido`, `Recebemos o seu pedido "${caso.titulo}". Respondemos em até 2 dias úteis.`)
    return caso
  }),
  mensagemCaso: (id, texto, autor, visivel) => responder(() => {
    const c = obterCaso(id)
    const s = sessaoStore.get()
    c.mensagens.push({ id: novoId(), autor, nome: s.nome || autor, texto, quando: agora(), visivelAgricultor: visivel })
    c.actualizadoEm = agora()
    if (autor === 'NOSSA' && visivel) { c.estado = c.estado === 'Aberto' ? 'EmAnalise' : c.estado; notificar(c.agricultorId, c.apoliceId, 'Caso', `Resposta ao pedido ${c.protocolo}`, texto) }
    auditar('Mensagem no caso', c.protocolo, texto.slice(0, 80))
    return c
  }),
  decidirCaso: (id, codigo, motivo) => responder(() => {
    const c = obterCaso(id)
    const d = c.decisoesPossiveis.find((x) => x.codigo === codigo) ?? falha(400, 'Decisão não permitida para este caso.')
    if (d.exigeMotivo && !motivo?.trim()) falha(400, 'Esta decisão precisa de um motivo.')
    const s = sessaoStore.get()
    c.decisao = { codigo, nome: d.nome, motivo, quando: agora(), por: s.nome || 'NOSSA' }
    c.estado = codigo === 'PedirVistoria' || codigo === 'AguardarDados' ? 'EmAnalise' : 'Decidido'
    c.actualizadoEm = agora()
    const ind = db.indemnizacoes.find((i) => i.casoId === c.id || (c.apoliceId && i.apoliceId === c.apoliceId))
    if (codigo === 'Autorizar' && ind) autorizar(ind)
    if (codigo === 'Suspender' && ind) suspender(ind, motivo ?? '')
    if (codigo === 'PedirVistoria' && c.apoliceId) { const a = db.apolices.find((x) => x.id === c.apoliceId); if (a) criarMissao(a, motivo ?? c.titulo, c.id) }
    const texto = `Decisão sobre o pedido ${c.protocolo}: ${d.nome}.${motivo ? ` ${motivo}` : ''}`
    c.mensagens.push({ id: novoId(), autor: 'NOSSA', nome: s.nome || 'NOSSA', texto, quando: agora(), visivelAgricultor: true })
    notificar(c.agricultorId, c.apoliceId, 'Caso', `Decisão no pedido ${c.protocolo}`, texto)
    auditar(`Decisão: ${d.nome}`, c.protocolo, motivo ?? '')
    return c
  }),
  indemnizacoes: () => responder(() => db.indemnizacoes.filter((i) => i.valorCalculado > 0 || i.estado === 'Suspensa')),
  autorizarIndemnizacao: (id) => responder(() => autorizar(db.indemnizacoes.find((i) => i.id === id) ?? falha(404, 'Indemnização não encontrada.'))),
  suspenderIndemnizacao: (id, motivo) => responder(() => {
    if (!motivo.trim()) falha(400, 'Indique o motivo da suspensão.')
    return suspender(db.indemnizacoes.find((i) => i.id === id) ?? falha(404, 'Indemnização não encontrada.'), motivo)
  }),
  pagarIndemnizacaoPorId: (id) => responder(() => pagarInd(db.indemnizacoes.find((i) => i.id === id) ?? falha(404, 'Indemnização não encontrada.'))),
  versoesProduto: () => responder(() => [...db.versoes].reverse()),
  simularImpacto: (_id, p) => responder(() => simularImpacto(p)),
  publicarVersao: (_id, p, motivo) => responder(() => {
    if (!motivo.trim()) falha(400, 'Indique o motivo da nova versão.')
    const erros = validarParametros(p)
    if (erros.length) falha(400, erros.join(' '))
    db.versoes.forEach((v) => { v.activa = false })
    const s = sessaoStore.get()
    const v: T.VersaoProduto = { versao: db.versoes.length + 1, publicadaEm: agora(), publicadaPor: s.nome || 'NOSSA', motivo, parametros: p, apolicesNestaVersao: 0, activa: true }
    db.versoes.push(v)
    auditar('Nova versão de parâmetros', `Produto milho v${v.versao}`, motivo)
    return v
  }),
  auditoria: () => responder(() => db.auditoria.slice(0, 300)),
  missoes: () => responder(() => db.missoes),
  missao: (id) => responder(() => db.missoes.find((m) => m.id === id) ?? null),
  enviarRelatorio: (id, r) => responder(() => {
    const m = db.missoes.find((x) => x.id === id) ?? falha(404, 'Missão não encontrada.')
    if (!r.observacaoDirecta.trim() || !r.conclusaoTecnica.trim()) falha(400, 'A observação directa e a conclusão técnica são obrigatórias.')
    m.relatorio = { ...r, enviadoEm: agora(), sincronizado: true }
    m.estado = 'RelatorioEnviado'
    const caso = m.casoId ? db.casos.find((c) => c.id === m.casoId) : db.casos.find((c) => c.apoliceId === m.apoliceId && c.estado !== 'Fechado')
    if (caso) { caso.mensagens.push({ id: novoId(), autor: 'Inspector', nome: sessaoStore.get().nome || 'Inspector', texto: `Relatório técnico ${m.codigo}: ${r.conclusaoTecnica}`, quando: agora(), visivelAgricultor: false }); caso.actualizadoEm = agora() }
    auditar('Relatório técnico enviado', m.codigo, r.conclusaoTecnica.slice(0, 80))
    return m
  }),
  formulas: () => responder(() => FORMULAS),
}

function autorizar(i: IndemDb) {
  if (i.estado !== 'Calculada' && i.estado !== 'Suspensa') falha(400, `Só se autoriza uma indemnização calculada. Estado actual: ${i.estadoNome}.`)
  i.estado = 'Autorizada'; i.estadoNome = 'Autorizada'; i.autorizadaEm = agora(); i.autorizadaPor = sessaoStore.get().nome || 'NOSSA'; i.motivoSuspensao = null
  notificar(i.agricultorId, i.apoliceId, 'Indemnizacao', `Indemnização autorizada: ${aoa(i.valorCalculado)}`, `A NOSSA autorizou ${aoa(i.valorCalculado)} da apólice ${i.numeroApolice}. O pagamento ainda não foi enviado.`)
  auditar('Indemnização autorizada', i.numeroApolice, aoa(i.valorCalculado))
  return i
}

function suspender(i: IndemDb, motivo: string) {
  i.estado = 'Suspensa'; i.estadoNome = 'Suspensa'; i.motivoSuspensao = motivo
  auditar('Indemnização suspensa', i.numeroApolice, motivo)
  return i
}

function pagarInd(i: IndemDb) {
  if (i.estado === 'PagaSimulada') falha(400, 'Esta indemnização já foi paga (simulação). Não é enviado um segundo pagamento.')
  if (i.estado !== 'Autorizada') falha(400, i.valorCalculado <= 0 ? 'Esta apólice não tem direito a indemnização: não há nada a pagar.' : 'Falta autorizar a indemnização antes de pagar.')
  i.estado = 'PagaSimulada'; i.estadoNome = 'Paga (simulação)'; i.pagaEm = agora()
  const a = db.apolices.find((x) => x.id === i.apoliceId)
  if (a) { a.estado = 'Encerrada'; a.estadoNome = 'Encerrada' }
  notificar(i.agricultorId, i.apoliceId, 'Indemnizacao', `Pagamento enviado: ${aoa(i.valorCalculado)}`, `Enviámos ${aoa(i.valorCalculado)} (pagamento simulado) da apólice ${i.numeroApolice}.`)
  auditar('Pagamento simulado', i.numeroApolice, aoa(i.valorCalculado))
  return i
}

/** Para a consola: dias da floração já enviados (o mock guarda; o back não expõe). */
export function diasEnviadosMock(c: T.CenarioDemo) {
  return (db.apolices.find((a) => a.cenario === c) as (ApoliceDb & { diaDemo?: number }) | undefined)?.diaDemo ?? 0
}

export const _paraTestes = { reset: () => { db = dbVazia() }, diasEntre }
