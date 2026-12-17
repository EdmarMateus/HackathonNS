import { spawnSync } from 'node:child_process'
import getTypeScriptBinary from '../node_modules/typescript/lib/getExePath.js'

const args = ['-b']
const local = spawnSync(getTypeScriptBinary(), args, { stdio: 'inherit' })

if (local.status === 0) process.exit(0)

if (local.error?.code === 'EACCES' || local.error?.code === 'EPERM') {
  console.warn('O volume não permite executar o TypeScript local; a usar o tsc disponível no sistema.')
  const global = spawnSync('tsc', args, { stdio: 'inherit' })
  if (global.error) {
    console.error(`Não foi possível iniciar o tsc: ${global.error.message}`)
    process.exit(1)
  }
  process.exit(global.status ?? 1)
}

if (local.error) console.error(`Não foi possível iniciar o TypeScript: ${local.error.message}`)
process.exit(local.status ?? 1)
