/** N02 agricultores, N04 produtos, N06 propostas e apólices, N07 cobranças, N09 eventos, N10 casos, N11 pagamentos, N13 missões, N14 relatórios e equipa. */
import { useEffect, useMemo, useRef, useState, type FormEvent } from 'react'
import { Link, useParams, useSearchParams } from 'react-router'
import { casos, catalogos, regras, staff } from '../../api/servicos'
import { ApiErro } from '../../api/erros'
import { novaChaveIdempotencia } from '../../api/idempotencia'
import type { CreateAgricultorRequest, PerfilUtilizador, PrioridadeCaso, ProdutoResponse, TipoMissao } from '../../api/openapi-tipos'
import { SinalGgpn } from '../../componentes/SinalGgpn'
import { ehCulturaMvp, nomeCulturaMvp } from '../../dominio/mvp'
import { usePedido } from '../../hooks/usePedido'
import { Conteudo, SemEndpoint, Vazio } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { temPermissao, useSessao } from '../../estado/sessao'
import { dadosMudaram } from '../../estado/dados'
import { VistoriaProposta } from './Vistoria'
import { aoa, Bloco, Cabecalho, Campos, data, dataHora, Etiqueta, estadoPagamentoTexto, EtiquetaIlustrativa, FaixaSimulado, ListaPaginada, mensagemDeErro, Metricas, mm, numero, plural, Separadores } from '../kit'

function useAccao() {
  const [erro, setErro] = useState('')
  const [ocupado, setOcupado] = useState(false)
  async function correr(f: () => Promise<unknown>, depois?: () => void) {
    setErro(''); setOcupado(true)
    try { await f(); depois?.(); dadosMudaram() } catch (x) { setErro(mensagemDeErro(x)) } finally { setOcupado(false) }
  }
  return { erro, ocupado, correr, setErro }
}
const Erro = ({ texto }: { texto: string }) => (texto ? <p className="estado estado-erro" role="alert">{texto}</p> : null)

// ---------- N02 ----------
export function Agricultores() {
  const [pesquisa, setPesquisa] = useState('')
  const [q, setQ] = useState('')
  const [filtrosAbertos, setFiltrosAbertos] = useState(false)
  const [provincia, setProvincia] = useState('')
  const [estado, setEstado] = useState('')
  const [novoAberto, setNovoAberto] = useState(false)
  const [novo, setNovo] = useState<CreateAgricultorRequest>({ nome: '', email: '', nif: '', telefone: '' })
  const [erro, setErro] = useState('')
  const [ocupado, setOcupado] = useState(false)
  const [detalheId, setDetalheId] = useState('')
  const provincias = usePedido(filtrosAbertos ? (s) => catalogos.provincias({ signal: s }) : null, [filtrosAbertos])
  useEffect(() => {
    const t = window.setTimeout(() => setQ(pesquisa.trim()), 280)
    return () => window.clearTimeout(t)
  }, [pesquisa])

  async function criar(e: FormEvent<HTMLFormElement>, recarregar: () => void) {
    e.preventDefault(); setErro('')
    const nome = novo.nome?.trim() ?? ''
    const email = novo.email?.trim() ?? ''
    const nif = novo.nif?.trim().toUpperCase() ?? ''
    const telefone = novo.telefone?.trim() ?? ''
    if (nome.length < 2) { setErro('Indique o nome completo do agricultor.'); return }
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) { setErro('Indique um endereço de email válido.'); return }
    if (!nif || nif.length > 20 || !/^[\p{L}\p{N}]+$/u.test(nif)) { setErro('O NIF deve ter até 20 letras ou números, sem espaços.'); return }
    setOcupado(true)
    try {
      await staff.criarAgricultor({ nome, email, nif, telefone: telefone || null })
      setNovo({ nome: '', email: '', nif: '', telefone: '' }); setNovoAberto(false)
      setPesquisa(''); setQ(''); setProvincia(''); setEstado(''); setFiltrosAbertos(false)
      recarregar(); dadosMudaram()
    } catch (x) { setErro(mensagemDeErro(x)) } finally { setOcupado(false) }
  }

  return (
    <div className="pilha-g agricultores-pagina">
      <div className="agricultores-ferramentas">
        <label className="agricultores-pesquisa"><Icone nome="lupa" tamanho={18} /><span className="sr-only">Pesquisar agricultores</span><input type="search" value={pesquisa} onChange={(e) => setPesquisa(e.target.value)} placeholder="Pesquisar em agricultores…" /></label>
        <button className={`botao botao-sec ${filtrosAbertos ? 'activo' : ''}`} onClick={() => setFiltrosAbertos((x) => !x)} aria-expanded={filtrosAbertos}><Icone nome="parametros" tamanho={16} /> Filtros</button>
        <button className="botao botao-sec agricultores-exportar" onClick={async () => {
          try {
            const pagina = await staff.agricultores(1, 100, { q: q || undefined, provincia: provincia || undefined, estado: estado || undefined })
            const linhas = [['ID', 'Nome', 'Contacto', 'Província', 'Fazendas', 'Área (ha)', 'Apólices activas', 'Estado'], ...pagina.itens.map((a) => [a.id, a.nome, a.contacto, a.provinciaNome ?? a.provincia, a.fazendas, a.areaHa, a.apolicesActivas, a.estado])]
            const csv = linhas.map((linha) => linha.map((v) => `"${String(v ?? '').replaceAll('"', '""')}"`).join(',')).join('\r\n')
            const url = URL.createObjectURL(new Blob(['\ufeff', csv], { type: 'text/csv;charset=utf-8' }))
            const link = document.createElement('a'); link.href = url; link.download = 'agricultores.csv'; link.click(); window.setTimeout(() => URL.revokeObjectURL(url), 1000)
          } catch (x) { setErro(mensagemDeErro(x)) }
        }} title="Exporta até 100 agricultores, conforme o limite da API"><Icone nome="documento" tamanho={16} /> Exportar</button>
      </div>
      {filtrosAbertos && <div className="nossa-filtro-expandido agricultores-filtros"><label><span>Província</span><select value={provincia} onChange={(e) => setProvincia(e.target.value)}><option value="">Todas as províncias</option>{(provincias.dados ?? []).map((p) => <option key={p.codigo} value={p.codigo ?? undefined}>{p.nome}</option>)}</select></label><label><span>Estado da carteira</span><select value={estado} onChange={(e) => setEstado(e.target.value)}><option value="">Todos</option><option value="Activo">Com apólices activas</option><option value="Inactivo">Sem apólices activas</option></select></label><button className="botao-texto" onClick={() => { setProvincia(''); setEstado('') }}>Limpar filtros</button></div>}
      {!novoAberto && <Erro texto={erro} />}
      <Bloco className="agricultores-lista-bloco">
        <Cabecalho kicker="N02 · LISTA OPERACIONAL" titulo="Agricultores" accoes={<span className="agricultores-atualizado"><i /> Contactos mascarados</span>} />
        <ListaPaginada key={`${q}|${provincia}|${estado}`} carregar={(p, t, s) => staff.agricultores(p, t, { q: q || undefined, provincia: provincia || undefined, estado: estado || undefined }, { signal: s })} deps={[q, provincia, estado]} singular="agricultor" pluralNome="agricultores" vazio={{ titulo: 'Nenhum agricultor encontrado' }}>
          {(itens, recarregar) => <>
            <div className="tabela-rolar agricultores-tabela-wrap"><table className="tabela agricultores-tabela"><thead><tr><th>Referência</th><th>Cliente / âmbito</th><th>Contacto</th><th>Fazendas / área</th><th>Apólices activas</th><th>Última actividade</th><th>Estado</th><th><span className="sr-only">Acções</span></th></tr></thead><tbody>
              {itens.map((a) => <tr key={a.id}><td><strong className="agricultor-referencia" title={a.id ?? undefined}>{a.id ? a.id.slice(0, 8).toUpperCase() : '—'}</strong></td><td><strong>{a.nome ?? '—'}</strong><small>{[a.municipio, a.provinciaNome ?? a.provincia].filter(Boolean).join(' · ') || 'Localização por confirmar'}</small></td><td>{a.contacto ?? '—'}</td><td><strong>{numero(a.fazendas ?? 0)} fazendas</strong><small>{numero(a.areaHa ?? 0)} ha registados</small></td><td>{numero(a.apolicesActivas ?? 0)}</td><td>{dataHora(a.ultimaActividade)}</td><td><Etiqueta estado={a.estado} /></td><td><button className="agricultores-ver" aria-label={`Ver ficha de ${a.nome ?? 'agricultor'}`} title="Ver ficha" onClick={() => setDetalheId(a.id ?? '')}><Icone nome="avancar" tamanho={16} /></button></td></tr>)}
            </tbody></table></div>
            {itens.length > 0 && <p className="agricultores-nota">Os contactos apresentados estão mascarados conforme as permissões da carteira.</p>}
            {novoAberto && <RegistarAgricultor nome={novo.nome ?? ''} email={novo.email ?? ''} nif={novo.nif ?? ''} telefone={novo.telefone ?? ''} erro={erro} ocupado={ocupado} onMudar={setNovo} onFechar={() => { if (!ocupado) setNovoAberto(false) }} onSubmeter={(e) => void criar(e, recarregar)} />}
            {detalheId && <DetalheAgricultor id={detalheId} onFechar={() => setDetalheId('')} />}
          </>}
        </ListaPaginada>
      </Bloco>
      <p className="nossa-permissoes-aviso"><Icone nome="escudo" tamanho={17} /><span><strong>Âmbito e permissões aplicados</strong><small>A lista respeita a equipa e a região autorizadas. Dados de contacto completos dependem das permissões atribuídas.</small></span></p>
    </div>
  )
}

function RegistarAgricultor({ nome, email, nif, telefone, erro, ocupado, onMudar, onFechar, onSubmeter }: {
  nome: string; email: string; nif: string; telefone: string; erro: string; ocupado: boolean
  onMudar: (valor: CreateAgricultorRequest) => void; onFechar: () => void; onSubmeter: (e: FormEvent<HTMLFormElement>) => void
}) {
  const campo = (chave: keyof CreateAgricultorRequest, valor: string) => onMudar({ nome, email, nif, telefone, [chave]: valor })
  return <div className="nossa-modal" role="presentation" onMouseDown={(e) => { if (e.target === e.currentTarget) onFechar() }}><form className="dialogo-fazenda-form" role="dialog" aria-modal="true" aria-labelledby="novo-agricultor-titulo" onSubmit={onSubmeter}>
    <header><p className="agricultor-mini-kicker">N02 · NOVO REGISTO</p><h2 id="novo-agricultor-titulo">Registar agricultor</h2><p className="secundario">Preencha os dados de identificação do cliente.</p></header>
    <label className="campo"><span>Nome completo</span><input required minLength={2} autoFocus autoComplete="name" value={nome} onChange={(e) => campo('nome', e.target.value)} /></label>
    <label className="campo"><span>Email</span><input required type="email" autoComplete="email" value={email} onChange={(e) => campo('email', e.target.value)} /></label>
    <div className="nossa-modal-duas-colunas"><label><span>NIF</span><input required maxLength={20} value={nif} onChange={(e) => campo('nif', e.target.value)} /></label><label><span>Telefone (opcional)</span><input type="tel" autoComplete="tel" value={telefone} onChange={(e) => campo('telefone', e.target.value)} /></label></div>
    <Erro texto={erro} /><div className="dialogo-accoes"><button type="button" className="botao botao-sec" disabled={ocupado} onClick={onFechar}>Cancelar</button><button className="botao" disabled={ocupado}>{ocupado ? 'A registar…' : 'Registar agricultor'}</button></div>
  </form></div>
}

function DetalheAgricultor({ id, onFechar }: { id: string; onFechar: () => void }) {
  const pedido = usePedido((s) => staff.agricultor(id, { signal: s }), [id])
  return <div className="nossa-modal" role="presentation" onMouseDown={(e) => { if (e.target === e.currentTarget) onFechar() }}><section className="dialogo-fazenda-form" role="dialog" aria-modal="true" aria-labelledby="ficha-agricultor-titulo">
    <header><p className="agricultor-mini-kicker">N02 · FICHA DO CLIENTE</p><h2 id="ficha-agricultor-titulo">{pedido.dados?.nome ?? 'Agricultor'}</h2><p className="secundario">Dados fornecidos pelo serviço de carteira.</p></header>
    {pedido.erro ? <Erro texto={pedido.erro} /> : pedido.aCarregar ? <p className="estado">A carregar ficha…</p> : pedido.dados && <div className="nossa-detalhes-grelha"><article><span>Email</span><strong>{pedido.dados.email ?? '—'}</strong></article><article><span>NIF</span><strong>{pedido.dados.nif ?? '—'}</strong></article><article><span>Telefone</span><strong>{pedido.dados.telefone ?? '—'}</strong></article><article><span>Fazendas</span><strong>{pedido.dados.fazendas?.length ?? 0}</strong></article></div>}
    <div className="dialogo-accoes"><button className="botao botao-sec" onClick={onFechar}>Fechar</button></div>
  </section></div>
}

// ---------- N04 ----------
export function Produtos() {
  const p = usePedido((s) => regras.produtos(true, { signal: s }), [])
  const [pesquisa, setPesquisa] = useState('')
  const [estado, setEstado] = useState('')
  const [cultura, setCultura] = useState('')
  const [filtrosAbertos, setFiltrosAbertos] = useState(false)
  const [seleccionado, setSeleccionado] = useState<ProdutoResponse | null>(null)
  const produtosMvp = useMemo(() => (p.dados ?? []).filter((x) => ehCulturaMvp(x.cultura)), [p.dados])
  const produtos = useMemo(() => produtosMvp.filter((x) => {
    const q = pesquisa.trim().toLocaleLowerCase('pt-PT')
    const culturaNome = nomeCulturaMvp(x.cultura, x.culturaNome)
    const texto = [x.nome, culturaNome, x.regiaoNome, x.regiaoCodigo, x.id].filter(Boolean).join(' ').toLocaleLowerCase('pt-PT')
    return (!q || texto.includes(q)) && (!estado || (estado === 'Activo' ? x.activo : !x.activo)) && (!cultura || culturaNome === cultura)
  }), [produtosMvp, pesquisa, estado, cultura])
  const culturas = useMemo(() => [...new Set(produtosMvp.map((x) => nomeCulturaMvp(x.cultura, x.culturaNome)))].sort((a, b) => a.localeCompare(b, 'pt-PT')), [produtosMvp])
  function exportar() {
    const linhas = [['Referência', 'Produto', 'Cultura', 'Região', 'Versão', 'Aprovação automática até (AOA)', 'Apólices em vigor', 'Estado'], ...produtos.map((x) => [x.id, x.nome, nomeCulturaMvp(x.cultura, x.culturaNome), x.regiaoNome, x.versao, x.limiteAutorizacaoAutomatica, x.apolicesEmVigor, x.activo ? 'Activo' : 'Inactivo'])]
    const csv = linhas.map((linha) => linha.map((v) => `"${String(v ?? '').replaceAll('"', '""')}"`).join(',')).join('\r\n')
    const url = URL.createObjectURL(new Blob(['\ufeff', csv], { type: 'text/csv;charset=utf-8' }))
    const link = document.createElement('a'); link.href = url; link.download = 'produtos.csv'; link.click(); window.setTimeout(() => URL.revokeObjectURL(url), 1000)
  }
  return (
    <div className="pilha-g produtos-pagina">
      <div className="produtos-ferramentas">
        <label className="produtos-pesquisa"><Icone nome="lupa" tamanho={18} /><span className="sr-only">Pesquisar produtos</span><input type="search" value={pesquisa} onChange={(e) => setPesquisa(e.target.value)} placeholder="Pesquisar em produtos…" /></label>
        <button className={`botao botao-sec ${filtrosAbertos ? 'activo' : ''}`} onClick={() => setFiltrosAbertos((x) => !x)} aria-expanded={filtrosAbertos}><Icone nome="parametros" tamanho={16} /> Filtros</button>
        <button className="botao botao-sec" onClick={exportar}><Icone nome="documento" tamanho={16} /> Exportar</button>
        <Link className="botao produtos-regras" to="/nossa/parametros"><Icone nome="mais" tamanho={16} /> Regras e aprovações</Link>

      </div>
      {filtrosAbertos && <div className="nossa-filtro-expandido produtos-filtros"><label><span>Estado</span><select value={estado} onChange={(e) => setEstado(e.target.value)}><option value="">Todos os estados</option><option value="Activo">Activo</option><option value="Inactivo">Inactivo</option></select></label><label><span>Cultura</span><select value={cultura} onChange={(e) => setCultura(e.target.value)}><option value="">Todas as culturas</option>{culturas.map((x) => <option key={x}>{x}</option>)}</select></label><button className="botao-texto" onClick={() => { setEstado(''); setCultura('') }}>Limpar filtros</button></div>}
      <Bloco className="produtos-lista-bloco">
        <Cabecalho kicker="N04 · LISTA OPERACIONAL" titulo="Produtos" accoes={<span className="agricultores-atualizado"><i /> Dados actualizados</span>} />
        <Conteudo pedido={p} vazio={() => produtosMvp.length === 0 ? <Vazio titulo="Sem produtos disponíveis para as culturas suportadas" /> : produtos.length === 0 ? <Vazio titulo="Nenhum produto corresponde aos filtros" /> : null}>
          {() => <div className="tabela-rolar"><table className="tabela produtos-tabela"><thead><tr><th>Referência</th><th>Produto / cobertura</th><th>Cultura</th><th>Região</th><th>Versão</th><th className="num">Aprovação automática até</th><th className="num">Apólices</th><th>Estado</th><th><span className="sr-only">Acções</span></th></tr></thead><tbody>
            {produtos.map((x) => <tr key={x.id}><td><strong className="produto-referencia" title={x.id ?? undefined}>{x.id ? x.id.slice(0, 8).toUpperCase() : '—'}</strong></td><td><strong>{x.nome ?? 'Produto sem nome'}</strong>{x.demo && <small><EtiquetaIlustrativa estado="Ilustrativo" /></small>}</td><td>{nomeCulturaMvp(x.cultura, x.culturaNome)}</td><td>{x.regiaoNome ?? x.regiaoCodigo ?? 'Todas'}</td><td>v{numero(x.versao ?? 0)}</td><td className="num">{aoa(x.limiteAutorizacaoAutomatica ?? 0, { casas: false })}</td><td className="num">{numero(x.apolicesEmVigor ?? 0)}</td><td><Etiqueta estado={x.activo ? 'Activo' : 'Inactivo'} /></td><td><button className="produtos-ver" aria-label={`Ver produto ${x.nome ?? ''}`} title="Ver produto" onClick={() => setSeleccionado(x)}><Icone nome="avancar" tamanho={16} /></button></td></tr>)}
          </tbody></table></div>}
        </Conteudo>
      </Bloco>
      <p className="nossa-permissoes-aviso"><Icone nome="escudo" tamanho={17} /><span><strong>Âmbito e permissões aplicados</strong><small>Os produtos e as regiões apresentados seguem as regras da carteira. Alterações de parâmetros e publicação de versões exigem as permissões correspondentes.</small></span></p>
      {seleccionado && <div className="nossa-modal" role="presentation" onMouseDown={(e) => { if (e.target === e.currentTarget) setSeleccionado(null) }}><section className="dialogo-fazenda-form produto-ficha" role="dialog" aria-modal="true" aria-labelledby="produto-ficha-titulo">
        <header><p className="agricultor-mini-kicker">N04 · FICHA DO PRODUTO · V{seleccionado.versao ?? 0}</p><h2 id="produto-ficha-titulo">{seleccionado.nome ?? 'Produto'}</h2><p className="secundario">{nomeCulturaMvp(seleccionado.cultura, seleccionado.culturaNome)} · {seleccionado.regiaoNome ?? seleccionado.regiaoCodigo ?? 'Todas as regiões'}</p></header>
        <div className="nossa-detalhes-grelha"><article><span>Aprovação automática até</span><strong>{aoa(seleccionado.limiteAutorizacaoAutomatica ?? 0, { casas: false })}</strong></article><article><span>Apólices em vigor</span><strong>{numero(seleccionado.apolicesEmVigor ?? 0)}</strong></article></div>
        <p className="secundario">O período, o capital por hectare, o prémio e a tabela de indemnizações vêm dos parâmetros em vigor.</p>
        {seleccionado.avisos?.length ? <div className="pilha">{seleccionado.avisos.map((x) => <p key={x} className="estado estado-aviso">{x}</p>)}</div> : null}
        <div className="dialogo-accoes"><Link className="botao botao-sec" to="/nossa/parametros">Regras e versões</Link><button className="botao botao-sec" onClick={() => setSeleccionado(null)}>Fechar</button></div>
      </section></div>}
    </div>
  )
}

// ---------- N06 ----------
export function PropostasApolices() {
  const [aba, setAba] = useState<'propostas' | 'apolices'>('propostas')
  const [parametros, setParametros] = useSearchParams()
  const aberta = parametros.get('proposta')
  const s = useSessao()
  const a = useAccao()
  return (
    <div className="pilha-g">
      <Separadores abas={[['propostas', 'Propostas'], ['apolices', 'Apólices']]} activa={aba} onMudar={setAba} />
      <Erro texto={a.erro} />
      {aba === 'propostas' && aberta && <VistoriaProposta key={aberta} propostaId={aberta} onFechar={() => setParametros({})} />}
      {aba === 'propostas'
        ? <Bloco><ListaPaginada carregar={(p, t, sig) => staff.propostas(p, t, {}, { signal: sig })} singular="proposta" pluralNome="propostas" vazio={{ titulo: 'Sem propostas' }}>
          {(itens, recarregar) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Proposta</th><th>Agricultor</th><th>Parcela</th><th>Produto</th><th className="num">Capital</th><th className="num">Prémio</th><th>Estado</th><th>Vistoria</th><th /></tr></thead><tbody>
            {itens.map((p) => <tr key={p.id}><td><strong>{p.referencia}</strong><br /><small className="secundario">{dataHora(p.criadaEm)}</small></td><td>{p.agricultor?.nome}</td><td>{p.parcela?.nome} · {p.provincia}</td><td>{p.produto?.nome}</td><td className="num">{aoa(p.capital ?? 0, { casas: false })}</td><td className="num">{aoa(p.premio ?? 0)}</td><td><Etiqueta estado={p.estado} nome={p.estadoNome} /></td>
              <td>{p.estadoVistoria ? <Etiqueta estado={p.estadoVistoria} nome={p.estadoVistoriaNome} /> : '—'}</td>
              <td>{p.estadoVistoria && <button className="botao-texto" onClick={() => { setParametros({ proposta: p.id! }); window.scrollTo({ top: 0, behavior: 'smooth' }) }}>{p.estadoVistoria === 'PorAtribuir' ? 'Enviar inspector' : p.estadoVistoria === 'EmAnalise' ? 'Rever relatório' : 'Ver vistoria'}</button>}{p.estado === 'ProntaAEmitir' && temPermissao(s, 'PodeEmitirApolice') && <button className="botao-texto" disabled={a.ocupado} onClick={() => a.correr(() => staff.emitir(p.id!), recarregar)}>Emitir apólice</button>}</td></tr>)}
          </tbody></table></div>}
        </ListaPaginada></Bloco>
        : <Bloco><ListaPaginada carregar={(p, t, sig) => staff.apolices(p, t, {}, { signal: sig })} singular="apólice" pluralNome="apólices" vazio={{ titulo: 'Sem apólices' }}>
          {(itens) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Apólice</th><th>Agricultor</th><th>Parcela</th><th>Produto</th><th className="num">Capital</th><th>Vigência</th><th>Estado</th><th>Cobertura</th></tr></thead><tbody>
            {itens.map((p) => <tr key={p.id}><td><strong>{p.referencia ?? p.numero}</strong></td><td>{p.agricultor?.nome}</td><td>{p.parcela?.nome} · {p.provincia}</td><td>{p.produto?.nome}</td><td className="num">{aoa(p.capital ?? 0, { casas: false })}</td><td>{p.vigencia ? `${data(p.vigencia.inicio)} a ${data(p.vigencia.fim)}` : '—'}</td><td><Etiqueta estado={p.estado} nome={p.estadoNome} /></td><td><Etiqueta estado={p.estadoCobertura} nome={p.estadoCoberturaNome} /></td></tr>)}
          </tbody></table></div>}
        </ListaPaginada></Bloco>}
    </div>
  )
}

// ---------- N07 ----------
export function Cobrancas() {
  const s = useSessao()
  const a = useAccao()
  // Uma chave por cobrança, reutilizada se o utilizador repetir a confirmação.
  const chaves = useRef(new Map<string, string>())
  const chave = (id: string) => { const m = chaves.current; if (!m.has(id)) m.set(id, novaChaveIdempotencia('premio-confirmar')); return m.get(id)! }
  return (
    <div className="pilha-g">
      <FaixaSimulado texto="cobranças de prémio simuladas; 'Paga' só quando o estado o confirma" />
      <Erro texto={a.erro} />
      <Bloco>
        <Cabecalho kicker="FINANCEIRO" titulo="Cobranças de prémio" />
        <ListaPaginada carregar={(p, t, sig) => staff.cobrancas(p, t, {}, { signal: sig })} singular="cobrança" pluralNome="cobranças" vazio={{ titulo: 'Sem cobranças' }}>
          {(itens, recarregar) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Proposta</th><th>Agricultor</th><th className="num">Valor</th><th>Referência</th><th>Método</th><th>Estado</th><th>Pedido / confirmado</th><th /></tr></thead><tbody>
            {itens.map((c) => <tr key={c.id}><td><strong>{c.propostaReferencia}</strong></td><td>{c.agricultor?.nome} · {c.provincia}</td><td className="num">{aoa(c.valor ?? 0)}</td><td>{c.referenciaPagamento ?? '—'}</td><td>{c.metodo ?? '—'}</td><td><Etiqueta estado={c.estado} nome={estadoPagamentoTexto(c.estado, c.estadoNome)} /></td><td>{dataHora(c.pedidoEm)}<br /><small className="secundario">{c.confirmadoEm ? dataHora(c.confirmadoEm) : `expira ${dataHora(c.expiraEm)}`}</small></td>
              <td>{c.estado === 'Pendente' && temPermissao(s, 'PodeGerirPropriaCarteira') && <button className="botao-texto" disabled={a.ocupado} onClick={() => a.correr(() => staff.confirmarPremioSimulado(c.id!, chave(c.id!)), recarregar)}>Confirmar (simulado)</button>}</td></tr>)}
          </tbody></table></div>}
        </ListaPaginada>
      </Bloco>
    </div>
  )
}

// ---------- N11 ----------
export function Pagamentos() {
  const [aberto, setAberto] = useState('')
  const [estado, setEstado] = useState('')
  return (
    <div className="pilha-g">
      <FaixaSimulado texto="pagamentos de indemnização simulados; 'Recebida' só quando o estado o confirma" />
      <Bloco>
        <Cabecalho kicker="FINANCEIRO" titulo="Pagamentos de indemnização" accoes={<label className="campo"><span>Estado</span><select value={estado} onChange={(e) => setEstado(e.target.value)}><option value="">Todos</option><option value="AAutorizar">A autorizar</option><option value="Reservada">Reservada</option><option value="Enviada">Enviada</option><option value="Recebida">Recebida</option><option value="Rejeitada">Rejeitada</option><option value="Excepcao">Excepção</option></select></label>} />
        <ListaPaginada carregar={(p, t, sig) => staff.pagamentos(p, t, { estado: estado || undefined }, { signal: sig })} deps={[estado]} singular="pagamento" pluralNome="pagamentos" vazio={{ titulo: 'Sem pagamentos' }}>
          {(itens, recarregar) => <div className="pilha">{itens.map((p) => <article key={p.id} className="bloco">
            <Cabecalho kicker={p.referencia ?? undefined} titulo={`${aoa(p.valor ?? 0)} · ${p.agricultor?.nome ?? ''}`} accoes={<Etiqueta estado={p.estado} nome={estadoPagamentoTexto(p.estado, p.estadoNome)} />}>{p.apoliceReferencia} · {p.eventoReferencia} · {p.provincia} · criado por {p.criadoPor ?? 'sistema'} em {dataHora(p.criadoEm)}{p.prazo && ` · pagar até ${data(p.prazo)}`}{p.contaDestino && ` · ${p.contaDestino}`}</Cabecalho>
            <button className="botao-texto" onClick={() => setAberto(aberto === p.id ? '' : p.id!)}>{aberto === p.id ? 'Fechar' : 'Ver cálculo e decidir'}</button>
            {aberto === p.id && <PagamentoDetalhe id={p.id!} onMudou={recarregar} />}
          </article>)}</div>}
        </ListaPaginada>
      </Bloco>
    </div>
  )
}

function PagamentoDetalhe({ id, onMudou }: { id: string; onMudou: () => void }) {
  const s = useSessao()
  const d = usePedido((sig) => staff.pagamento(id, { signal: sig }), [id])
  const chaves = useMemo(() => ({ autorizar: novaChaveIdempotencia('pag-autorizar'), rejeitar: novaChaveIdempotencia('pag-rejeitar') }), [])
  const [motivo, setMotivo] = useState('')
  const [erro, setErro] = useState('')
  const [sepFuncoes, setSepFuncoes] = useState(false)
  const [ocupado, setOcupado] = useState(false)
  async function fazer(f: () => Promise<unknown>) {
    setErro(''); setOcupado(true)
    try { await f(); d.recarregar(); onMudou(); dadosMudaram() } catch (x) {
      if (x instanceof ApiErro && x.separacaoDeFuncoes) { setSepFuncoes(true); setErro('Separação de funções: quem criou ou decidiu este pagamento não o pode autorizar. Outra pessoa da equipa tem de o fazer.') } else setErro(mensagemDeErro(x))
    } finally { setOcupado(false) }
  }
  const podeDecidir = temPermissao(s, 'PodeAutorizarPagamentos')
  return <Conteudo pedido={d}>{(p) => <div className="pilha">
    {p.calculo && <Campos itens={[['Valor observado', `${numero(p.calculo.valorObservado ?? 0)} ${p.calculo.unidade ?? ''}`], ['Limite', `${numero(p.calculo.limite ?? 0)} ${p.calculo.unidade ?? ''}`], ['Regra aplicada', p.calculo.regraAplicada], ['Versão do produto', `v${p.calculo.versaoProduto}`], ['Valor calculado', aoa(p.calculo.valorCalculado ?? 0)]]} />}
    <Campos itens={[['Decidido por', p.decididoPor ?? '—'], ['Autorizado por', p.autorizadoPor ?? '—'], ['Rejeitado por', p.rejeitadoPor ?? '—'], ['Motivo', p.motivoRejeicao ?? p.motivoExcepcao ?? '—']]} />
    {(p.etapas?.length ?? 0) > 0 && <ol className="linha">{p.etapas!.map((e) => <li key={e.codigo}><Etiqueta estado={e.estado} nome={e.nome} /> <small className="secundario">{e.em ? dataHora(e.em) : ''}</small></li>)}</ol>}
    {p.estado === 'AAutorizar' && podeDecidir && <>
      {p.podeAutorizar && !sepFuncoes
        ? <button className="botao" disabled={ocupado} onClick={() => fazer(() => staff.autorizarPagamento(id, chaves.autorizar))}>Autorizar pagamento (simulado)</button>
        : <p className="secundario"><Icone nome="info" tamanho={15} /> {p.motivoNaoPodeAutorizar ?? 'Separação de funções: outra pessoa tem de autorizar.'}</p>}
      <div className="linha"><label className="campo"><span>Motivo para rejeitar</span><input value={motivo} onChange={(e) => setMotivo(e.target.value)} /></label><button className="botao botao-sec" disabled={ocupado || motivo.trim().length < 5} onClick={() => fazer(() => staff.rejeitarPagamento(id, motivo, chaves.rejeitar))}>Rejeitar</button></div>
    </>}
    <Erro texto={erro} />
  </div>}</Conteudo>
}

// ---------- N09 ----------
type AbaEventos = 'fila' | 'todos' | 'duplicados' | 'risco'
const contagem = (v?: number) => (v == null ? '…' : numero(v))
const pontos = (v?: number | null) => (v == null ? '—' : `${numero(v)}%`)

/** Eventos do Anexo A.5 a A.7: fila do Operador, todos os eventos, duplicados rejeitados e alertas de risco de base. */
export function Eventos() {
  const s = useSessao()
  const [aba, setAba] = useState<AbaEventos>(temPermissao(s, 'PodeDecidir') ? 'fila' : 'todos')
  const [versao, setVersao] = useState(0)
  const mudou = () => setVersao((v) => v + 1)
  const duplicados = usePedido((sig) => staff.duplicados({ signal: sig }), [])
  const risco = usePedido((sig) => staff.riscoBase({ signal: sig }), [])
  const totais = usePedido(async (sig) => {
    const [todos, fila, pagamentos] = await Promise.all([staff.eventos(1, 1, {}, { signal: sig }), staff.eventos(1, 1, { estado: 'EmRevisao' }, { signal: sig }), staff.pagamentos(1, 1, {}, { signal: sig })])
    return { todos: todos.total, fila: fila.total, pagamentos: pagamentos.total }
  }, [versao])
  return (
    <div className="pilha-g">
      <Metricas itens={[
        { rotulo: 'Eventos', valor: contagem(totais.dados?.todos) },
        { rotulo: 'À espera do Operador', valor: contagem(totais.dados?.fila) },
        { rotulo: 'Pagamentos', valor: contagem(totais.dados?.pagamentos), nota: <Link to="/nossa/pagamentos">Ver pagamentos</Link> },
        { rotulo: 'Duplicados rejeitados', valor: contagem(duplicados.dados?.length) },
        { rotulo: 'Alertas de risco de base', valor: contagem(risco.dados?.length) },
      ]} />
      <Separadores<AbaEventos> activa={aba} onMudar={setAba} abas={[['fila', 'Fila do Operador'], ['todos', 'Todos os eventos'], ['duplicados', 'Duplicados'], ['risco', 'Risco de base']]} />
      {aba === 'fila' && <ListaEventos key="fila" estado="EmRevisao" titulo="Casos à espera do Operador" texto="Falhou pelo menos uma condição da aprovação automática. O motivo está em cada caso." vazio="Nenhum caso à espera" onMudou={mudou} />}
      {aba === 'todos' && <ListaEventos key="todos" titulo="Eventos de chuva" texto="Um evento por apólice, campanha, tipo e nível." vazio="Sem eventos" onMudou={mudou} />}
      {aba === 'duplicados' && <Bloco>
        <Cabecalho kicker="CLIMA" titulo="Pedidos duplicados rejeitados">O mesmo evento pedido outra vez: foi ignorado e não gerou pagamento.</Cabecalho>
        <Conteudo pedido={duplicados} vazio={(l) => l.length === 0 ? <Vazio titulo="Sem pedidos duplicados" /> : null}>{(l) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Evento</th><th>Apólice</th><th>Pedido por</th><th>Quando</th></tr></thead><tbody>
          {l.map((x) => <tr key={x.id}><td><strong>{x.eventoReferencia}</strong></td><td>{x.apoliceNumero}</td><td>{x.pedidoPor}</td><td>{dataHora(x.recebidoEm)}</td></tr>)}
        </tbody></table></div>}</Conteudo>
      </Bloco>}
      {aba === 'risco' && <Bloco>
        <Cabecalho kicker="CLIMA" titulo="Alertas de risco de base">O sinal do GGPN não concorda com a chuva medida pelo INAMET. Serve para confirmar o evento e medir o risco de base: não muda o valor.</Cabecalho>
        <Conteudo pedido={risco} vazio={(l) => l.length === 0 ? <Vazio titulo="Sem alertas" /> : null}>{(l) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Evento</th><th>Apólice</th><th>Campanha</th><th className="num">Índice</th><th>Alerta</th></tr></thead><tbody>
          {l.map((x) => <tr key={x.eventoId}><td><strong>{x.eventoReferencia}</strong></td><td>{x.apoliceNumero}</td><td>{x.campanha}</td><td className="num">{pontos(x.indicePct)}</td><td>{x.alerta}</td></tr>)}
        </tbody></table></div>}</Conteudo>
      </Bloco>}
    </div>
  )
}

function ListaEventos({ estado, titulo, texto, vazio, onMudou }: { estado?: string; titulo: string; texto: string; vazio: string; onMudou: () => void }) {
  const [aberto, setAberto] = useState('')
  return <Bloco>
    <Cabecalho kicker="CLIMA" titulo={titulo}>{texto}</Cabecalho>
    <ListaPaginada carregar={(p, t, s) => staff.eventos(p, t, { estado }, { signal: s })} singular="evento" pluralNome="eventos" vazio={{ titulo: vazio }}>
      {(itens, recarregar) => <div className="pilha">{itens.map((e) => <article key={e.id} className="bloco">
        <Cabecalho kicker={`${e.referencia ?? ''}${e.campanha ? ` · CAMPANHA ${e.campanha}` : ''}`} titulo={`${e.agricultor?.nome ?? ''} · ${e.apoliceReferencia ?? e.apoliceNumero ?? ''}`} accoes={<Etiqueta estado={e.estado} nome={e.nivel || e.estado !== 'Rejeitado' ? e.estadoNome : 'Sem evento'} />}>
          Índice {pontos(e.indicePct)} ({mm(e.chuvaMm ?? 0)} de {mm(e.normalMm ?? 0)}) · {e.tipo ? `${e.tipo === 'Seca' ? 'seca' : 'excesso'}, nível ${e.nivel}` : 'sem evento'} · {aoa(e.valorCalculado ?? 0)}
        </Cabecalho>
        {e.estado === 'EmRevisao' && e.motivo && <p><strong>Motivo:</strong> {e.motivo}</p>}
        {e.alertaRiscoBase && <p className="secundario"><Icone nome="aviso" tamanho={15} /> {e.alertaRiscoBase}</p>}
        <button className="botao-texto" aria-expanded={aberto === e.id} onClick={() => setAberto(aberto === e.id ? '' : e.id!)}>{aberto === e.id ? 'Fechar' : 'Ver fontes, condições e decisão'}</button>
        {aberto === e.id && <EventoDetalhe id={e.id!} onMudou={() => { recarregar(); onMudou() }} />}
      </article>)}</div>}
    </ListaPaginada>
  </Bloco>
}

function EventoDetalhe({ id, onMudou }: { id: string; onMudou: () => void }) {
  const s = useSessao()
  const d = usePedido((sig) => staff.evento(id, { signal: sig }), [id])
  const a = useAccao()
  const [motivo, setMotivo] = useState('')
  const [verificado, setVerificado] = useState('')
  const decidir = (aprovar: boolean) => a.correr(() => staff.decidirEvento(id, { aprovar, motivo }), () => { setMotivo(''); d.recarregar(); onMudou() })
  const verificar = () => a.correr(async () => {
    const r = await staff.reproduzirEvento(id)
    setVerificado(r.igual ? `Confere: ${aoa(r.valorRecalculado ?? 0)}, com os mesmos dados (${r.hashGravado?.slice(0, 12)}).` : `Não confere: gravado ${aoa(r.valorGuardado ?? 0)}, recalculado ${aoa(r.valorRecalculado ?? 0)}.`)
  })
  return <Conteudo pedido={d}>{(e) => {
    const [principal, confirmacao] = [e.fontes?.find((f) => f.papel === 'Principal'), e.fontes?.find((f) => f.papel !== 'Principal')]
    const diferenca = principal?.indicePct != null && confirmacao?.indicePct != null ? Math.abs(principal.indicePct - confirmacao.indicePct) : null
    const q = e.qualidade
    return <div className="pilha">
      {(e.fontes?.length ?? 0) > 0 && <section><h3>Comparação das fontes</h3><div className="fontes-lado">
        {e.fontes!.map((f) => <article key={f.papel}><small className="secundario">{f.papel}</small><strong>{pontos(f.indicePct)}</strong><span>{f.indicePct == null ? 'Sem valor' : f.nivel ?? 'Sem evento'}</span><small className="secundario">{f.fonte}</small></article>)}
        <article><small className="secundario">Diferença</small><strong>{diferenca == null ? '—' : `${numero(diferenca)} pontos`}</strong><span>A fonte principal prevalece</span></article>
      </div></section>}
      {(e.condicoes?.length ?? 0) > 0 && <section><h3>Condições da aprovação automática</h3><ul className="condicoes-pagamento">
        {e.condicoes!.map((c) => <li key={c.codigo} className={c.cumprida ? '' : 'falhou'}><Icone nome={c.cumprida ? 'certo' : 'aviso'} tamanho={17} /><span>{c.cumprida ? '' : 'Falhou: '}{c.descricao}<small>{c.detalhe}</small></span></li>)}
      </ul></section>}
      <Campos itens={[
        ['Valor a pagar', aoa(e.valorCalculado ?? 0)],
        ['Sinal GGPN', e.sinalGgpn ? <SinalGgpn s={e.sinalGgpn} /> : 'sem dados'],
        ...((e.jaPago ?? 0) > 0 ? [['Já pago nesta campanha', aoa(e.jaPago!)] as [string, string]] : []),
        ...(q ? [['Dados', `${q.emFalta} de ${q.dias} dias em falta, maior falha ${plural(q.maiorFalhaDias ?? 0, 'dia', 'dias')}, ${numero(q.preenchidosPct ?? 0)}% preenchidos com satélite`] as [string, string]] : []),
        ['Regra', e.regra ?? '—'],
        ['Versão dos dados', `${e.fonteVersao ?? '—'}${e.hashDados ? ` · ${e.hashDados.slice(0, 12)}` : ''}`],
        ['Dados extraídos em', e.extraidoEm ? dataHora(e.extraidoEm) : '—'],
        ['Pagamento', e.referenciaPagamento ? `${e.referenciaPagamento}${e.prazoPagamento ? `, até ${data(e.prazoPagamento)}` : ''}` : '—'],
      ]} />
      {e.alertaRiscoBase && <p><Icone nome="aviso" tamanho={15} /> <strong>Risco de base:</strong> {e.alertaRiscoBase}</p>}
      {(e.passos?.length ?? 0) > 0 && <details className="apolice-condicoes"><summary>Cálculo passo a passo</summary><ol>{e.passos!.map((p) => <li key={p}>{p}</li>)}</ol></details>}
      {e.hashDados && <div className="linha"><button className="botao botao-sec" disabled={a.ocupado} onClick={verificar}>Recalcular a partir da evidência</button>{verificado && <span role="status">{verificado}</span>}</div>}
      {(e.decisoes?.length ?? 0) > 0 && <section><h3>Decisão registada</h3><ul>{e.decisoes!.map((x) => <li key={x.decididoEm}><strong>{x.aprovar ? 'Aprovado' : 'Rejeitado'}</strong> por {x.operador} em {dataHora(x.decididoEm)}: {x.motivo}</li>)}</ul></section>}
      {e.estado === 'EmRevisao' && temPermissao(s, 'PodeDecidir') && <div className="linha">
        <label className="campo"><span>Motivo da decisão</span><input value={motivo} onChange={(x) => setMotivo(x.target.value)} /></label>
        {e.nivel != null && <button className="botao" disabled={a.ocupado || motivo.trim().length < 5} onClick={() => decidir(true)}>Aprovar {aoa(e.valorCalculado ?? 0)}</button>}
        <button className="botao botao-sec" disabled={a.ocupado || motivo.trim().length < 5} onClick={() => decidir(false)}>{e.nivel != null ? 'Rejeitar' : 'Confirmar sem evento'}</button>
      </div>}
      {e.estado === 'EmRevisao' && !temPermissao(s, 'PodeDecidir') && <p className="secundario"><Icone nome="info" tamanho={15} /> Só um Operador pode decidir este caso.</p>}
      <Erro texto={a.erro} />
    </div>
  }}</Conteudo>
}

// ---------- N10 ----------
export function Casos() {
  const [estado, setEstado] = useState('')
  const lista = usePedido((s) => casos.listar({ estado: estado || undefined }, { signal: s }), [estado])
  return (
    <Bloco>
      <Cabecalho kicker="OPERAÇÃO" titulo="Casos e triagem" accoes={<label className="campo"><span>Estado</span><select value={estado} onChange={(e) => setEstado(e.target.value)}><option value="">Todos</option><option value="Aberto">Abertos</option><option value="EmAnalise">Em análise</option><option value="AguardaInformacao">A aguardar informação</option><option value="Decidido">Decididos</option><option value="Concluido">Concluídos</option></select></label>} />
      <Conteudo pedido={lista} vazio={(l) => l.length === 0 ? <Vazio titulo="Sem casos" /> : null}>
        {(l) => <div className="tabela-rolar"><p className="secundario">{plural(l.length, 'caso', 'casos')}</p><table className="tabela"><thead><tr><th>Caso</th><th>Agricultor</th><th>Assunto</th><th>Prioridade</th><th>Estado</th><th>Aberto</th></tr></thead><tbody>
          {l.map((c) => <tr key={c.id}><td><Link to={`/nossa/casos/${c.id}`}><strong>{c.referencia ?? c.numero}</strong></Link></td><td>{c.agricultor?.nome}</td><td>{c.assunto}<br /><small className="secundario">{c.tipoNome}</small></td><td><Etiqueta estado={c.prioridade} /></td><td><Etiqueta estado={c.estado} nome={c.estadoNome} /></td><td>{dataHora(c.criadoEm)}</td></tr>)}
        </tbody></table></div>}
      </Conteudo>
    </Bloco>
  )
}

export function CasoDetalhe() {
  const { id = '' } = useParams()
  const s = useSessao()
  const d = usePedido((sig) => casos.obter(id, { signal: sig }), [id])
  const a = useAccao()
  const [texto, setTexto] = useState('')
  const [interna, setInterna] = useState(false)
  const [prioridade, setPrioridade] = useState<PrioridadeCaso>('Normal')
  const [motivo, setMotivo] = useState('')
  const recarregar = () => d.recarregar()
  return (
    <div className="pilha-g">
      <Link to="/nossa/casos" className="botao-texto"><Icone nome="voltar" /> Casos</Link>
      <Conteudo pedido={d}>{(c) => <>
        <Bloco>
          <Cabecalho kicker={c.referencia ?? c.numero ?? undefined} titulo={c.assunto ?? 'Caso'} accoes={<Etiqueta estado={c.estado} nome={c.estadoNome} />}>{c.agricultor?.nome} · {c.tipoNome} · prazo {dataHora(c.prazoResposta)}</Cabecalho>
          <p>{c.descricao}</p>
          <Campos itens={[['Prioridade', c.prioridade], ['Classificação', c.classificacao ?? '—'], ['Apólice', c.apoliceNumero ?? '—'], ['Missão', c.missaoId ? <Link to="/nossa/missoes">ver missões</Link> : '—']]} />
        </Bloco>
        <Bloco>
          <Cabecalho titulo="Linha do tempo" />
          <ol className="pilha">{(c.linhaDoTempo ?? []).map((e) => <li key={e.id}><small className="secundario">{dataHora(e.em)} · {e.autor} · {e.perfil}{e.visivelAgricultor === false && ' · nota interna'}</small><p>{e.texto}</p></li>)}</ol>
          <div className="pilha">
            <label className="campo"><span>Mensagem</span><textarea rows={3} value={texto} onChange={(e) => setTexto(e.target.value)} /></label>
            <label className="linha"><input type="checkbox" checked={interna} onChange={(e) => setInterna(e.target.checked)} /> Nota interna (o agricultor não vê)</label>
            <button className="botao" disabled={a.ocupado || texto.trim().length < 2} onClick={() => a.correr(() => casos.mensagem(id, { texto, visivelAgricultor: !interna }), () => { setTexto(''); recarregar() })}>Enviar</button>
          </div>
        </Bloco>
        {(c.estado === 'Aberto' || c.estado === 'EmAnalise' || c.estado === 'AguardaInformacao') && <Bloco>
          <Cabecalho titulo="Triagem">A triagem classifica e define prioridade. Ao gravar um caso aberto, este passa a Em análise; pedir informação, decidir ou encerrar são acções separadas no fluxo abaixo.</Cabecalho>
          <div className="linha"><label className="campo"><span>Prioridade</span><select value={prioridade} onChange={(e) => setPrioridade(e.target.value as PrioridadeCaso)}><option>Baixa</option><option>Normal</option><option>Alta</option></select></label>
            <button className="botao botao-sec" disabled={a.ocupado} onClick={() => a.correr(() => casos.triagem(id, { prioridade, classificacao: c.assuntoCodigo ?? undefined }), recarregar)}>Gravar triagem</button></div>
        </Bloco>}
        {(c.decisoesPossiveis?.length ?? 0) > 0 && temPermissao(s, 'PodeDecidir') && <Bloco>
          <Cabecalho titulo="Decidir" />
          <label className="campo"><span>Motivo</span><input value={motivo} onChange={(e) => setMotivo(e.target.value)} /></label>
          <div className="linha">{c.decisoesPossiveis!.map((dp) => <button key={dp.tipo} className="botao botao-sec" disabled={a.ocupado || (dp.exigeMotivo && motivo.trim().length < 5)} onClick={() => a.correr(() => casos.decidir(id, { tipo: dp.tipo, motivo: motivo || null }), recarregar)}>{dp.rotulo}</button>)}</div>
        </Bloco>}
        <Erro texto={a.erro} />
      </>}</Conteudo>
    </div>
  )
}

// ---------- N13 ----------
export function Missoes() {
  const lista = usePedido((sig) => staff.missoes({}, { signal: sig }), [])
  const agricultores = usePedido((sig) => staff.agricultores(1, 100, {}, { signal: sig }), [])
  const inspectores = usePedido((sig) => staff.inspectores({ signal: sig }), [])
  const a = useAccao()
  const [nova, setNova] = useState({ tipo: 'VistoriaDeParcela' as TipoMissao, agricultorId: '', fazendaId: '', parcelaId: '', eventoSinistroId: '', objectivo: '', inspectorId: '', dataLimite: '', instrucoes: '' })
  const fazendas = usePedido(nova.agricultorId ? (sig) => staff.fazendas(nova.agricultorId, { signal: sig }) : null, [nova.agricultorId])
  const parcelas = usePedido(nova.fazendaId ? (sig) => staff.parcelas(nova.fazendaId, { signal: sig }) : null, [nova.fazendaId])
  const eventos = usePedido(nova.tipo === 'VerificacaoDeEvento' ? (sig) => staff.eventos(1, 100, {}, { signal: sig }) : null, [nova.tipo])
  const podeCriar = !!nova.agricultorId && !!nova.fazendaId && !!nova.parcelaId && !!nova.inspectorId && !!nova.dataLimite
    && !!nova.instrucoes.trim() && (nova.tipo !== 'Outro' || !!nova.objectivo.trim())
    && (nova.tipo !== 'VerificacaoDeEvento' || !!nova.eventoSinistroId)
  return (
    <div className="pilha-g">
      <Bloco>
        <Cabecalho kicker="OPERAÇÃO" titulo="Missões de campo" />
        <Conteudo pedido={lista} vazio={(l) => l.length === 0 ? <Vazio titulo="Sem missões" /> : null}>
          {(l) => <div className="tabela-rolar"><p className="secundario">{plural(l.length, 'missão', 'missões')}</p><table className="tabela"><thead><tr><th>Missão</th><th>Parcela</th><th>Inspector</th><th>Prazo</th><th>Visita</th><th>Estado</th><th /></tr></thead><tbody>
            {l.map((m) => <tr key={m.id}><td><strong>{m.referencia}</strong><br /><small className="secundario">{m.propostaId ? <Link to={`/nossa/apolices?proposta=${m.propostaId}`}>Vistoria de proposta</Link> : m.tipo === 'VistoriaDeParcela' ? 'Vistoria de parcela' : m.tipo === 'Outro' ? m.objectivo ?? 'Outra intervenção' : 'Verificação de evento'}</small></td><td>{m.parcela?.nomeFazenda} · {m.parcela?.nomeParcela}</td><td>{m.inspectorNome}</td><td>{data(m.dataLimite)}</td><td>{m.estadoVisita ?? '—'}{m.dataProposta && <><br /><small className="secundario">{dataHora(m.dataProposta)}</small></>}</td><td><Etiqueta estado={m.estado} /></td>
              <td>{(m.estado === 'Atribuida' || m.estado === 'EmCurso') && <button className="botao-texto" disabled={a.ocupado} onClick={() => { const motivo = window.prompt('Motivo do cancelamento'); if (motivo) void a.correr(() => staff.cancelarMissao(m.id!, motivo), lista.recarregar) }}>Cancelar</button>}</td></tr>)}
          </tbody></table></div>}
        </Conteudo>
        <Erro texto={a.erro} />
      </Bloco>
      <Bloco>
        <Cabecalho titulo="Nova missão" />
        <form className="pilha" onSubmit={(e) => {
          e.preventDefault()
          void a.correr(() => staff.criarMissao({
            tipo: nova.tipo,
            parcelaId: nova.parcelaId,
            eventoSinistroId: nova.tipo === 'VerificacaoDeEvento' ? nova.eventoSinistroId : null,
            inspectorId: nova.inspectorId,
            dataLimite: nova.dataLimite,
            instrucoes: nova.instrucoes.trim(),
            objectivo: nova.tipo === 'Outro' ? nova.objectivo.trim() : null,
          }), () => {
            lista.recarregar()
            setNova({ tipo: 'VistoriaDeParcela', agricultorId: '', fazendaId: '', parcelaId: '', eventoSinistroId: '', objectivo: '', inspectorId: '', dataLimite: '', instrucoes: '' })
          })
        }}>
          <label className="campo"><span>Tipo de intervenção</span><select required value={nova.tipo} onChange={(e) => {
            const tipo = e.target.value as TipoMissao
            setNova({ ...nova, tipo, eventoSinistroId: tipo === 'VerificacaoDeEvento' ? nova.eventoSinistroId : '', objectivo: tipo === 'Outro' ? nova.objectivo : '' })
          }}><option value="VistoriaDeParcela">Vistoria de parcela</option><option value="VerificacaoDeEvento">Verificação de evento</option><option value="Outro">Outro</option></select></label>
          {nova.tipo === 'Outro' && <label className="campo"><span>Tipo ou objectivo da intervenção</span><input required maxLength={1000} placeholder="Informe o tipo ou objectivo da intervenção" value={nova.objectivo} onChange={(e) => setNova({ ...nova, objectivo: e.target.value })} /></label>}
          <label className="campo"><span>Agricultor</span><select required value={nova.agricultorId} onChange={(e) => setNova({ ...nova, agricultorId: e.target.value, fazendaId: '', parcelaId: '' })}>
            <option value="">{agricultores.aCarregar ? 'A carregar agricultores…' : 'Escolha um agricultor…'}</option>
            {(agricultores.dados?.itens ?? []).map((agricultor) => <option key={agricultor.id} value={agricultor.id}>{agricultor.nome}</option>)}
          </select></label>
          {agricultores.erro && <Erro texto={`Não foi possível carregar os agricultores: ${agricultores.erro}`} />}
          <label className="campo"><span>Fazenda</span><select required disabled={!nova.agricultorId || fazendas.aCarregar} value={nova.fazendaId} onChange={(e) => setNova({ ...nova, fazendaId: e.target.value, parcelaId: '' })}>
            <option value="">{!nova.agricultorId ? 'Seleccione primeiro um agricultor…' : fazendas.aCarregar ? 'A carregar fazendas…' : 'Escolha uma fazenda…'}</option>
            {(fazendas.dados ?? []).map((fazenda) => <option key={fazenda.id} value={fazenda.id}>{fazenda.nome}</option>)}
          </select></label>
          {fazendas.erro && <Erro texto={`Não foi possível carregar as fazendas: ${fazendas.erro}`} />}
          <label className="campo"><span>Parcela</span><select required disabled={!nova.fazendaId || parcelas.aCarregar} value={nova.parcelaId} onChange={(e) => setNova({ ...nova, parcelaId: e.target.value })}>
            <option value="">{!nova.fazendaId ? 'Seleccione primeiro uma fazenda…' : parcelas.aCarregar ? 'A carregar parcelas…' : 'Escolha uma parcela…'}</option>
            {(parcelas.dados ?? []).map((parcela) => <option key={parcela.id} value={parcela.id}>{parcela.nome}</option>)}
          </select></label>
          {parcelas.erro && <Erro texto={`Não foi possível carregar as parcelas: ${parcelas.erro}`} />}
          {nova.tipo === 'VerificacaoDeEvento' && <>
            <label className="campo"><span>Evento a verificar</span><select required value={nova.eventoSinistroId} onChange={(e) => setNova({ ...nova, eventoSinistroId: e.target.value })}>
              <option value="">{eventos.aCarregar ? 'A carregar eventos…' : 'Escolha um evento…'}</option>
              {(eventos.dados?.itens ?? []).map((evento) => <option key={evento.id} value={evento.id}>{evento.referencia ?? evento.apoliceReferencia ?? evento.apoliceNumero} · {evento.agricultor?.nome}</option>)}
            </select></label>
            {eventos.erro && <Erro texto={`Não foi possível carregar os eventos: ${eventos.erro}`} />}
          </>}
          <label className="campo"><span>Inspector</span><select required disabled={inspectores.aCarregar || !!inspectores.erro} value={nova.inspectorId} onChange={(e) => setNova({ ...nova, inspectorId: e.target.value })}>
            <option value="">{inspectores.aCarregar ? 'A carregar inspectors…' : 'Escolha um inspector…'}</option>
            {(inspectores.dados ?? []).map((u) => <option key={u.id} value={u.id}>{u.nomeCompleto}</option>)}
          </select></label>
          {inspectores.erro && <Erro texto={`Não foi possível carregar os inspectors: ${inspectores.erro}`} />}
          <label className="campo"><span>Prazo</span><input required type="date" value={nova.dataLimite} onChange={(e) => setNova({ ...nova, dataLimite: e.target.value })} /></label>
          <label className="campo"><span>Instruções para o inspector</span><textarea required maxLength={2000} rows={3} value={nova.instrucoes} onChange={(e) => setNova({ ...nova, instrucoes: e.target.value })} /></label>
          <button className="botao" type="submit" disabled={a.ocupado || !podeCriar || inspectores.aCarregar}>Criar missão</button>
        </form>
      </Bloco>
    </div>
  )
}

// ---------- N14 ----------
export function RelatoriosEquipa() {
  const s = useSessao()
  const gestor = temPermissao(s, 'PodeGerirUtilizadores')
  const [aba, setAba] = useState<'auditoria' | 'equipa' | 'seguranca'>('auditoria')
  const abas: ['auditoria' | 'equipa' | 'seguranca', string][] = gestor ? [['auditoria', 'Auditoria'], ['equipa', 'Equipa'], ['seguranca', 'Segurança']] : [['auditoria', 'Auditoria']]
  return (
    <div className="pilha-g">
      <Separadores abas={abas} activa={aba} onMudar={setAba} />
      {aba === 'auditoria' && <Auditoria />}
      {aba === 'equipa' && gestor && <Equipa />}
      {aba === 'seguranca' && gestor && <Seguranca />}
      <SemEndpoint titulo="Relatórios exportáveis (CSV/PDF)">Em breve: ainda não há endpoint de exportação.</SemEndpoint>
    </div>
  )
}

function Auditoria() {
  const d = usePedido((s) => staff.auditoria(100, { signal: s }), [])
  return <Bloco><Cabecalho titulo="Últimas acções registadas" /><Conteudo pedido={d} vazio={(l) => l.length === 0 ? <Vazio titulo="Sem registos" /> : null}>
    {(l) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Quando</th><th>Quem</th><th>Acção</th><th>Entidade</th><th>Detalhe</th></tr></thead><tbody>
      {l.map((r) => <tr key={r.id}><td>{dataHora(r.em)}</td><td>{r.actor} <small className="secundario">({r.perfil})</small></td><td>{r.accao}</td><td>{r.entidade}</td><td className="secundario">{r.detalhe}</td></tr>)}
    </tbody></table></div>}
  </Conteudo></Bloco>
}

function Seguranca() {
  const d = usePedido((s) => staff.auditoriaSeguranca(100, { signal: s }), [])
  return <Bloco><Cabecalho titulo="Eventos de segurança" /><Conteudo pedido={d} vazio={(l) => l.length === 0 ? <Vazio titulo="Sem eventos" /> : null}>
    {(l) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Quando</th><th>Tipo</th><th>Conta</th><th>Detalhe</th></tr></thead><tbody>
      {l.map((r) => <tr key={r.id}><td>{dataHora(r.em)}</td><td>{r.tipo}</td><td>{r.emailMascarado ?? '—'}</td><td className="secundario">{r.detalhe}</td></tr>)}
    </tbody></table></div>}
  </Conteudo></Bloco>
}

function Equipa() {
  const a = useAccao()
  const [novo, setNovo] = useState({ email: '', nomeCompleto: '', perfil: 'Operador' as PerfilUtilizador, palavraPasse: '' })
  return <Bloco>
    <Cabecalho titulo="Equipa" />
    <ListaPaginada carregar={(p, t, s) => staff.utilizadores(p, t, {}, { signal: s })} singular="utilizador" pluralNome="utilizadores" vazio={{ titulo: 'Sem utilizadores' }}>
      {(itens, recarregar) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Nome</th><th>Email</th><th>Perfil</th><th>Estado</th><th>Último acesso</th><th /></tr></thead><tbody>
        {itens.map((u) => <tr key={u.id}><td>{u.nomeCompleto}</td><td>{u.email}</td><td>{u.perfil === 'Cliente' ? 'Agricultor' : u.perfil}</td><td><Etiqueta estado={u.estado} /></td><td>{dataHora(u.ultimoLoginEm)}</td>
          <td>{u.estado === 'Activo'
            ? <button className="botao-texto" disabled={a.ocupado} onClick={() => a.correr(() => staff.estadoUtilizador(u.id!, { estado: 'Bloqueado', motivo: 'Bloqueado pelo Gestor' }), recarregar)}>Bloquear</button>
            : <button className="botao-texto" disabled={a.ocupado} onClick={() => a.correr(() => staff.estadoUtilizador(u.id!, { estado: 'Activo', motivo: 'Reactivado pelo Gestor' }), recarregar)}>Reactivar</button>}</td></tr>)}
      </tbody></table></div>}
    </ListaPaginada>
    <Cabecalho titulo="Convidar membro da equipa" />
    <div className="pilha">
      <label className="campo"><span>Nome</span><input value={novo.nomeCompleto} onChange={(e) => setNovo({ ...novo, nomeCompleto: e.target.value })} /></label>
      <label className="campo"><span>Email</span><input type="email" value={novo.email} onChange={(e) => setNovo({ ...novo, email: e.target.value })} /></label>
      <label className="campo"><span>Perfil</span><select value={novo.perfil} onChange={(e) => setNovo({ ...novo, perfil: e.target.value as PerfilUtilizador })}><option value="Operador">Operador</option><option value="Inspector">Inspector</option><option value="Gestor">Gestor</option></select></label>
      <label className="campo"><span>Palavra-passe inicial (mín. 10)</span><input type="password" autoComplete="new-password" value={novo.palavraPasse} onChange={(e) => setNovo({ ...novo, palavraPasse: e.target.value })} /></label>
      <button className="botao" disabled={a.ocupado || !novo.email || !novo.nomeCompleto || novo.palavraPasse.length < 10} onClick={() => a.correr(() => staff.criarUtilizador(novo), () => setNovo({ email: '', nomeCompleto: '', perfil: 'Operador', palavraPasse: '' }))}>Criar conta</button>
      <Erro texto={a.erro} />
    </div>
  </Bloco>
}
