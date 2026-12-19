// Revisão visual: percorre os ecrãs de cada perfil a 390, 768 e 1440 px, guarda capturas em front/qa/ e mede problemas
// objectivos (transbordo horizontal, alvos de toque < 44 px, contraste de texto < 4.5:1, erros visíveis, ecrã vazio).
// Uso: QA_BASE=http://127.0.0.1:5178 QA_CONTAS=/caminho/contas.json node scripts/qa-capturas.mjs [perfil...]
// QA_CONTAS: { gestor, operador, inspector, agricultor: { email, palavraPasse }, missaoId } (só da sessão; nunca no repositório).
import { chromium } from '@playwright/test'
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs'
import { join } from 'node:path'

const BASE = process.env.QA_BASE ?? 'http://127.0.0.1:5178'
const SAIDA = process.env.QA_SAIDA ?? new URL('../../qa/', import.meta.url).pathname
const contas = process.env.QA_CONTAS ? JSON.parse(readFileSync(process.env.QA_CONTAS, 'utf8')) : {}
const LARGURAS = (process.env.QA_LARGURAS ?? '390,768,1440').split(',').map(Number)
const pedidos = process.argv.slice(2)
mkdirSync(SAIDA, { recursive: true })

const PERFIS = {
  publico: { conta: null, rotas: ['/', '/entrar', '/criar-conta', ['/criar-conta#erros', async (p) => { await p.getByRole('button', { name: /Criar conta e entrar/ }).click(); await p.waitForTimeout(300) }]] },
  agricultor: { conta: 'agricultor', rotas: ['/agricultor', '/agricultor/fazendas', '/agricultor/localizacao', '/agricultor/clima', '/agricultor/simular', '/agricultor/propostas', '/agricultor/pagamento', '/agricultor/apolices', ['/agricultor/apolices/:primeira', async (p) => { await ir(p, '/agricultor/apolices'); await p.locator('table a').first().click() }], '/agricultor/indemnizacoes', '/agricultor/problema', '/agricultor/pedidos', '/agricultor/notificacoes', '/agricultor/ajuda'] },
  gestor: { conta: 'gestor', rotas: ['/nossa', '/nossa/agricultores', '/nossa/provincias', '/nossa/produtos', '/nossa/parametros', ['/nossa/parametros#produtos', async (p) => { await p.getByRole('tab', { name: 'Versões de produto' }).click() }], '/nossa/apolices', '/nossa/cobrancas', '/nossa/pagamentos',
    ...['Fontes', 'Cobertura', 'Qualidade', 'Ficheiros', 'Backtest', 'Calibração'].map((aba) => [`/nossa/clima#${aba}`, async (p) => { await p.getByRole('tab', { name: aba }).click() }]),
    '/nossa/eventos', '/nossa/casos', ['/nossa/casos/:primeiro', async (p) => { await ir(p, '/nossa/casos'); await p.locator('table a').first().click() }], '/nossa/missoes', '/nossa/relatorios', ['/nossa/relatorios#equipa', async (p) => { await p.getByRole('tab', { name: 'Equipa' }).click() }]] },
  operador: { conta: 'operador', rotas: ['/nossa', '/nossa/pagamentos', '/nossa/relatorios'] },
  inspector: { conta: 'inspector', rotas: ['/inspector', ['/inspector/missoes/:missao', async (p) => { await ir(p, `/inspector/missoes/${contas.missaoId}`) }], '/inspector/sincronizacao'] },
}

/** Medições feitas na página. */
function medir() {
  const largura = document.documentElement.clientWidth
  const transborda = document.documentElement.scrollWidth > largura + 1
  const visivel = (el) => { const r = el.getBoundingClientRect(); const s = getComputedStyle(el); return r.width > 0 && r.height > 0 && s.visibility !== 'hidden' && s.display !== 'none' }
  const nome = (el) => (el.getAttribute('aria-label') || el.textContent || el.getAttribute('name') || el.id || el.tagName).trim().replace(/\s+/g, ' ').slice(0, 40)
  const pequenos = [...document.querySelectorAll('button, a[href], input:not([type=hidden]), select, textarea, [role=tab]')]
    .filter((el) => visivel(el) && !el.closest('.tabela td, p, li > small, dd') )
    .filter((el) => { const r = el.getBoundingClientRect(); return (r.height < 43.5 || (r.width < 43.5 && el.tagName !== 'INPUT')) && !(el.type === 'checkbox') })
    .map((el) => `${el.tagName.toLowerCase()} "${nome(el)}" ${Math.round(el.getBoundingClientRect().width)}x${Math.round(el.getBoundingClientRect().height)}`)
  // contraste: cor do texto contra o primeiro fundo opaco dos antepassados
  const rgb = (c) => (c.match(/[\d.]+/g) ?? []).map(Number)
  const lum = ([r, g, b]) => { const f = (v) => { v /= 255; return v <= 0.03928 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4 }; return 0.2126 * f(r) + 0.7152 * f(g) + 0.0722 * f(b) }
  const fundo = (el) => { for (let e = el; e; e = e.parentElement) { const s = getComputedStyle(e); if (s.backgroundImage !== 'none') return null; const c = rgb(s.backgroundColor); if (c.length >= 3 && (c[3] ?? 1) > 0.95) return c } return [255, 255, 255] }
  const baixos = []
  for (const el of document.querySelectorAll('body *')) {
    if (!visivel(el) || el.children.length > 0 && ![...el.childNodes].some((n) => n.nodeType === 3 && n.textContent.trim())) continue
    const texto = [...el.childNodes].filter((n) => n.nodeType === 3).map((n) => n.textContent).join('').trim()
    if (!texto) continue
    const s = getComputedStyle(el); const bg = fundo(el); if (!bg) continue
    const fg = rgb(s.color); if ((fg[3] ?? 1) < 0.5) continue
    const [a, b] = [lum(fg), lum(bg)].sort((x, y) => y - x); const ratio = (a + 0.05) / (b + 0.05)
    const grande = parseFloat(s.fontSize) >= 24 || (parseFloat(s.fontSize) >= 18.66 && Number(s.fontWeight) >= 700)
    if (ratio < (grande ? 3 : 4.5)) baixos.push(`"${texto.slice(0, 30)}" ${ratio.toFixed(2)}:1`)
  }
  const main = document.querySelector('main')
  const erros = [...document.querySelectorAll('.estado-erro, [role=alert]')].filter(visivel).map((e) => e.textContent.trim().slice(0, 90))
  return { transborda, scrollWidth: document.documentElement.scrollWidth, largura, pequenos: [...new Set(pequenos)].slice(0, 12), contraste: [...new Set(baixos)].slice(0, 10), erros, vazio: !main || main.innerText.trim().length < 20 }
}

/** Navegação dentro da SPA (sem recarregar: não gasta o limite de /auth/renovar por minuto). */
async function ir(p, rota) {
  if (!p.url().startsWith(BASE)) { await p.goto(`${BASE}${rota}`); return }
  await p.evaluate((r) => { history.pushState({}, '', r); dispatchEvent(new PopStateEvent('popstate')) }, rota)
}

async function entrarComo(pagina, conta) {
  await pagina.goto(`${BASE}/entrar`)
  await pagina.getByLabel('Email').fill(conta.email)
  await pagina.locator('#palavraPasse').fill(conta.palavraPasse)
  await pagina.getByRole('button', { name: /^Entrar/ }).click()
  await pagina.waitForURL((u) => !u.pathname.startsWith('/entrar'), { timeout: 30000 })
}

async function esperarCalmo(p) {
  await p.waitForLoadState('networkidle', { timeout: 20000 }).catch(() => {})
  await p.waitForFunction(() => !document.querySelector('.estado-carregar'), null, { timeout: 15000 }).catch(() => {})
  await p.waitForTimeout(250)
}

const relatorio = []
const browser = await chromium.launch(process.env.QA_CANAL ? { channel: process.env.QA_CANAL } : {})
for (const [perfil, cfg] of Object.entries(PERFIS)) {
  if (pedidos.length && !pedidos.includes(perfil)) continue
  for (const largura of LARGURAS) {
    const ctx = await browser.newContext({ viewport: { width: largura, height: largura < 700 ? 844 : 900 }, deviceScaleFactor: 1, locale: 'pt-AO', timezoneId: 'Africa/Luanda' })
    const p = await ctx.newPage()
    const consola = []
    p.on('pageerror', (e) => consola.push(`pageerror: ${e.message}`))
    p.on('console', (m) => { if (m.type() === 'error') consola.push(m.text().slice(0, 160)) })
    if (cfg.conta) await entrarComo(p, contas[cfg.conta])
    for (const r of cfg.rotas) {
      const [rota, accao] = Array.isArray(r) ? r : [r, null]
      consola.length = 0
      try {
        if (accao) { if (!rota.includes(':')) await ir(p, rota.split('#')[0]); await esperarCalmo(p); await accao(p) } else await ir(p, rota)
        await esperarCalmo(p)
        const m = await p.evaluate(medir)
        const ficheiro = `${perfil}${rota.replace(/[/:#]+/g, '_')}-${largura}.png`.replace(/_+-/, '-')
        await p.screenshot({ path: join(SAIDA, ficheiro), fullPage: true })
        relatorio.push({ perfil, rota, largura, ficheiro, ...m, consola: [...consola] })
      } catch (e) { relatorio.push({ perfil, rota, largura, falhou: String(e).slice(0, 200) }) }
    }
    await ctx.close()
  }
}
await browser.close()
writeFileSync(join(SAIDA, 'relatorio.json'), JSON.stringify(relatorio, null, 1))
for (const r of relatorio) {
  const prob = r.falhou ? [`FALHOU ${r.falhou}`] : [r.transborda && `transborda ${r.scrollWidth}>${r.largura}`, r.vazio && 'main vazio', r.pequenos.length && `alvos<44: ${r.pequenos.length} (${r.pequenos.slice(0, 3).join('; ')})`, r.contraste.length && `contraste: ${r.contraste.slice(0, 3).join('; ')}`, r.erros.length && `erros: ${r.erros.slice(0, 2).join(' | ')}`, r.consola.length && `consola: ${r.consola.slice(0, 2).join(' | ')}`].filter(Boolean)
  console.log(`${prob.length ? '!!' : 'ok'} ${r.perfil} ${r.rota} @${r.largura}${prob.length ? ` · ${prob.join(' · ')}` : ''}`)
}
