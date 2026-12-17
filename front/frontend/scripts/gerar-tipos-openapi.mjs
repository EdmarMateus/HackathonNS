/**
 * Gera src/api/openapi-tipos.ts a partir de docs/openapi.json (fonte de verdade do backend).
 * Uso: npm run gerar:tipos   (ou: node scripts/gerar-tipos-openapi.mjs)
 *
 * Produz:
 *  - um tipo por schema (interfaces para objectos, uniões de texto para enums);
 *  - CAMINHOS_API / CaminhoApi: os caminhos que existem, para o cliente não inventar endpoints;
 *  - METODOS_API: métodos HTTP aceites por caminho.
 * Determinístico (sem data), para o diff só mudar quando o contrato muda.
 */
import fs from 'node:fs'
import path from 'node:path'

const raiz = path.resolve(import.meta.dirname, '../../..')
const specPath = path.join(raiz, 'docs/openapi.json')
const outPath = path.join(raiz, 'front/frontend/src/api/openapi-tipos.ts')
const spec = JSON.parse(fs.readFileSync(specPath, 'utf8'))
const schemas = spec.components?.schemas ?? {}

const nome = (raw) => raw.replace(/[^A-Za-z0-9_]/g, '_')
const refNome = ($ref) => nome($ref.split('/').pop())
const comentario = (t, ind = '') => (t ? `${ind}/** ${String(t).replace(/\*\//g, '* /').replace(/\s+/g, ' ').trim()} */\n` : '')

function tipo(schema, ind = '') {
  if (!schema) return 'unknown'
  const base = tipoBase(schema, ind)
  return schema.nullable && base !== 'unknown' ? `${base} | null` : base
}

function tipoBase(schema, ind) {
  if (schema.$ref) return refNome(schema.$ref)
  if (schema.oneOf) return schema.oneOf.map((s) => tipo(s, ind)).join(' | ')
  if (schema.anyOf) return schema.anyOf.map((s) => tipo(s, ind)).join(' | ')
  if (schema.allOf) return schema.allOf.length === 1 ? tipo(schema.allOf[0], ind) : schema.allOf.map((s) => tipo(s, ind)).join(' & ')
  if (schema.enum) return schema.enum.map((v) => JSON.stringify(v)).join(' | ')
  switch (schema.type) {
    case 'string': return schema.format === 'binary' ? 'Blob' : 'string'
    case 'integer':
    case 'number': return 'number'
    case 'boolean': return 'boolean'
    case 'array': return `Array<${tipo(schema.items ?? {}, ind)}>`
  }
  if (schema.type === 'object' || schema.properties || schema.additionalProperties) return objecto(schema, ind)
  return 'unknown'
}

function objecto(schema, ind) {
  const props = schema.properties ?? {}
  const req = new Set(schema.required ?? [])
  const dentro = `${ind}  `
  const linhas = Object.entries(props).map(([k, v]) => {
    const chave = /^[A-Za-z_$][A-Za-z0-9_$]*$/.test(k) ? k : JSON.stringify(k)
    return `${comentario(v.description, dentro)}${dentro}${chave}${req.has(k) ? '' : '?'}: ${tipo(v, dentro)}`
  })
  if (schema.additionalProperties && typeof schema.additionalProperties === 'object') linhas.push(`${dentro}[chave: string]: ${tipo(schema.additionalProperties, dentro)}`)
  if (linhas.length === 0) return 'Record<string, unknown>'
  return `{\n${linhas.join('\n')}\n${ind}}`
}

const saida = [
  '/* GERADO de docs/openapi.json por scripts/gerar-tipos-openapi.mjs — não editar à mão. Regenerar: npm run gerar:tipos */',
  `/* ${spec.info?.title ?? 'API'} ${spec.info?.version ?? ''} · ${Object.keys(schemas).length} schemas · ${Object.keys(spec.paths ?? {}).length} caminhos */`,
  '',
]

for (const [n, schema] of Object.entries(schemas)) {
  const id = nome(n)
  saida.push(comentario(schema.description).trimEnd())
  if (!schema.enum && (schema.type === 'object' || schema.properties)) saida.push(`export interface ${id} ${objecto(schema, '')}`)
  else saida.push(`export type ${id} = ${tipo(schema)}`)
  saida.push('')
}

const metodos = ['get', 'post', 'put', 'delete', 'patch']
const caminhos = Object.keys(spec.paths ?? {}).sort()
saida.push('/** Todos os caminhos publicados pela API. O cliente só chama estes (ver api/caminhos.ts). */')
saida.push(`export const CAMINHOS_API = [\n${caminhos.map((c) => `  ${JSON.stringify(c)},`).join('\n')}\n] as const`)
saida.push('')
saida.push('export type CaminhoApi = (typeof CAMINHOS_API)[number]')
saida.push('')
saida.push('/** Métodos aceites por caminho. */')
saida.push(`export const METODOS_API: Record<CaminhoApi, ReadonlyArray<'GET' | 'POST' | 'PUT' | 'DELETE' | 'PATCH'>> = {\n${caminhos.map((c) => `  ${JSON.stringify(c)}: [${metodos.filter((m) => spec.paths[c][m]).map((m) => `'${m.toUpperCase()}'`).join(', ')}],`).join('\n')}\n}`)
saida.push('')

fs.mkdirSync(path.dirname(outPath), { recursive: true })
fs.writeFileSync(outPath, saida.filter((l, i, a) => !(l === '' && a[i - 1] === '')).join('\n'))
console.log(`ok: ${Object.keys(schemas).length} schemas, ${caminhos.length} caminhos -> ${path.relative(raiz, outPath)}`)
