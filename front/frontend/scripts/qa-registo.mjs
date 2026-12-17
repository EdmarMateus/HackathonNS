// Registo ponta a ponta no browser: "/" → Criar conta → início do agricultor → Terminar sessão, a 390 e 1440 px.
// Cria contas novas com dados gerados (palavra-passe aleatória, só em memória). Uso:
//   QA_BASE=http://127.0.0.1:5178 node scripts/qa-registo.mjs     (QA_CANAL=chrome para usar o Chrome do sistema)
import { chromium } from '@playwright/test'
import { mkdirSync } from 'node:fs'
import { join } from 'node:path'

const BASE = process.env.QA_BASE ?? 'http://127.0.0.1:5178'
const SAIDA = process.env.QA_SAIDA ?? new URL('../../qa/', import.meta.url).pathname
mkdirSync(SAIDA, { recursive: true })
const browser = await chromium.launch(process.env.QA_CANAL ? { channel: process.env.QA_CANAL } : {})
let falhas = 0
for (const largura of [390, 1440]) {
  const ctx = await browser.newContext({ viewport: { width: largura, height: largura < 700 ? 844 : 900 }, locale: 'pt-AO', timezoneId: 'Africa/Luanda' })
  const p = await ctx.newPage()
  const foto = (n) => p.screenshot({ path: join(SAIDA, `registo-${n}-${largura}.png`), fullPage: true })
  const passo = (ok, texto) => { console.log(`${ok ? 'ok' : '!!'} @${largura} ${texto}`); if (!ok) falhas++ }
  const id = crypto.randomUUID().slice(0, 8)
  try {
    await p.goto(`${BASE}/`)
    await p.getByRole('link', { name: 'Criar conta', exact: true }).first().click()
    await p.waitForURL(/\/criar-conta$/); passo(true, '"/" → /criar-conta')
    // 1) submeter vazio: o botão funciona e explica cada campo
    await p.getByRole('button', { name: /Criar conta e entrar/ }).click()
    const erros = await p.locator('.campo-erro').count()
    const foco = await p.evaluate(() => document.activeElement?.id)
    passo(erros >= 4 && foco === 'nomeCompleto', `submeter vazio mostra ${erros} erros e foca o 1.º campo (${foco})`)
    await foto('1-erros')
    // 2) preencher
    await p.getByLabel('Nome completo').fill(`Agricultora Teste ${id}`)
    await p.getByLabel('Email').fill(`agri.${id}@exemplo.ao`)
    await p.locator('#palavraPasse').fill('curta')
    await p.getByLabel('NIF').click()
    passo(await p.locator('#palavraPasse-erro').isVisible(), 'palavra-passe curta: erro ao sair do campo')
    await p.locator('#palavraPasse').fill(`Chuva-${crypto.randomUUID().slice(0, 10)}`)
    passo(await p.getByText('Comprimento suficiente.').isVisible(), 'indicação de comprimento suficiente')
    await p.getByLabel('NIF').fill(`00${id.replace(/[^0-9a-z]/gi, '')}LA041`.slice(0, 20))
    await p.getByLabel('Telefone (opcional)').fill('923 000 000')
    await foto('2-preenchido')
    await p.getByRole('button', { name: /Criar conta e entrar/ }).click()
    await p.waitForURL(/\/agricultor$/, { timeout: 30000 })
    await p.getByText('Ainda não registou nenhuma fazenda.').waitFor({ timeout: 20000 }); await p.waitForTimeout(600)
    passo(true, 'conta criada, sessão iniciada, início do agricultor'); await foto('3-inicio')
    // 3) terminar sessão (a 390 pelo botão Menu)
    if (largura < 1024) { await p.getByRole('button', { name: 'Menu' }).click(); await foto('4-menu') }
    await p.getByRole('button', { name: /Terminar sessão/ }).filter({ visible: true }).click()
    await p.waitForURL(/\/entrar$/, { timeout: 15000 })
    passo(true, 'sessão terminada → /entrar'); await foto('5-saida')
    await p.goto(`${BASE}/agricultor`); await p.waitForURL(/\/entrar$/)
    passo(true, 'sem sessão, /agricultor volta a /entrar')
  } catch (e) { passo(false, String(e).slice(0, 300)); await foto('falha') }
  await ctx.close()
}
await browser.close()
process.exit(falhas ? 1 : 0)
