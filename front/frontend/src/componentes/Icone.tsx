import type { CSSProperties } from 'react'
import iconeFolha from '../assets/design_icons/icone-001-32-1136.svg?url'
import iconeEscudo from '../assets/design_icons/icone-035-32-2341.svg?url'
import iconeChuva from '../assets/design_icons/icone-019-32-2096.svg?url'
import iconeSino from '../assets/design_icons/icone-014-32-2002.svg?url'
import iconeAjuda from '../assets/design_icons/icone-026-32-2229.svg?url'
import iconeMais from '../assets/design_icons/icone-132-32-19435.svg?url'
import iconeAviso from '../assets/design_icons/icone-053-32-4370.svg?url'
import iconeCerto from '../assets/design_icons/icone-043-32-2862.svg?url'
import iconeDocumento from '../assets/design_icons/icone-033-32-2327.svg?url'
import iconeCamera from '../assets/design_icons/icone-073-32-15577.svg?url'
import iconeMoeda from '../assets/design_icons/icone-020-32-2111.svg?url'
import iconeMapa from '../assets/design_icons/icone-125-32-18736.svg?url'
import iconeLocalizacao from '../assets/design_icons/icone-113-32-18371.svg?url'
import iconeCarteira from '../assets/design_icons/icone-120-32-18441.svg?url'
import iconePessoa from '../assets/design_icons/icone-075-32-16075.svg?url'
import iconeSair from '../assets/design_icons/icone-040-32-2397.svg?url'
import iconeVoltar from '../assets/design_icons/icone-010-32-1429.svg?url'
import iconeAvancar from '../assets/design_icons/icone-021-32-2136.svg?url'
import iconeGrafico from '../assets/design_icons/icone-023-32-2207.svg?url'
import iconeLista from '../assets/design_icons/icone-038-32-2368.svg?url'
import iconeMensagem from '../assets/design_icons/icone-025-32-2224.svg?url'
import iconeLupa from '../assets/design_icons/icone-130-32-19418.svg?url'
import iconeParametros from '../assets/design_icons/icone-115-32-18386.svg?url'
import iconeCalendario from '../assets/design_icons/icone-051-32-4340.svg?url'
import iconeCasa from '../assets/design_icons/icone-046-32-2955.svg?url'
import iconePlanta from '../assets/design_icons/icone-011-32-1435.svg?url'
import iconeEdificio from '../assets/design_icons/icone-070-32-12744.svg?url'
import iconePrancheta from '../assets/design_icons/icone-094-32-29057.svg?url'
import iconeServidor from '../assets/design_icons/icone-081-32-28418.svg?url'

/** Ícones de traço simples. Decorativos por omissão (aria-hidden); o texto ao lado dá o significado. */
const caminhos = {
  casa: 'M3 11 12 4l9 7M5 10v10h5v-6h4v6h5V10',
  folha: 'M20 4C10 4 4 9 4 17c0 1.1.9 2 2 2 8 0 13-5 14-15zM4 19c3-4 6-6 11-8',
  planta: 'M12 21V11M12 14c-4 0-6-2-6-6 4 0 6 2 6 6ZM12 11c0-4 2-6 6-6 0 4-2 6-6 6ZM7 21h10',
  edificio: 'M3 21h18M5 10h14M7 10v11M11 10v11M15 10v11M19 10v11M3 10l9-6 9 6M3 10h18',
  prancheta: 'M9 4h6v3H9zM7 6h10a2 2 0 0 1 2 2v12H5V8a2 2 0 0 1 2-2zM8 12h6M8 16h4',
  escudo: 'M12 3 4 6v6c0 4.5 3.4 8 8 9 4.6-1 8-4.5 8-9V6z',
  chuva: 'M7 15a4 4 0 1 1 .8-7.9A5.5 5.5 0 0 1 18.5 9 3.5 3.5 0 1 1 18 16H7M8 19l-1 2M12 19l-1 2M16 19l-1 2',
  sino: 'M6 16h12l-1.5-2.5V10a4.5 4.5 0 0 0-9 0v3.5zM10 19a2 2 0 0 0 4 0',
  ajuda: 'M12 21a9 9 0 1 0 0-18 9 9 0 0 0 0 18zM9.5 9.5a2.5 2.5 0 1 1 3.5 2.3c-.6.3-1 .8-1 1.5v.7M12 17h.01',
  mais: 'M12 5v14M5 12h14',
  aviso: 'M12 4 2.5 20h19zM12 10v4M12 17h.01',
  certo: 'M5 12.5 10 17l9-10',
  cruz: 'M6 6l12 12M18 6 6 18',
  relogio: 'M12 21a9 9 0 1 0 0-18 9 9 0 0 0 0 18zM12 7v5l3 2',
  documento: 'M7 3h7l4 4v14H7zM14 3v4h4M10 12h5M10 16h5',
  calendario: 'M4 5h16v15H4zM8 3v4M16 3v4M4 10h16',
  camera: 'M4 7h3l2-3h6l2 3h3a2 2 0 0 1 2 2v10H2V9a2 2 0 0 1 2-2zM12 16a3.5 3.5 0 1 0 0-7 3.5 3.5 0 0 0 0 7z',
  moeda: 'M3 7h18v10H3zM12 15a3 3 0 1 0 0-6 3 3 0 0 0 0 6zM6 10v4M18 10v4',
  mapa: 'M12 21s6-5.5 6-11a6 6 0 1 0-12 0c0 5.5 6 11 6 11zM12 12a2 2 0 1 0 0-4 2 2 0 0 0 0 4z',
  localizacao: 'M3 6l6-3 6 3 6-3v15l-6 3-6-3-6 3zM9 3v15M15 6v15',
  carteira: 'M4 6h15a2 2 0 0 1 2 2v11H5a2 2 0 0 1-2-2V6zM3 8V5a2 2 0 0 1 2-2h13M15 12h6v4h-6a2 2 0 0 1 0-4z',
  pessoa: 'M12 12a4 4 0 1 0 0-8 4 4 0 0 0 0 8zM4 21c1-4 4-6 8-6s7 2 8 6',
  menu: 'M4 7h16M4 12h16M4 17h16',
  sair: 'M15 4h4v16h-4M10 8l-4 4 4 4M6 12h10',
  voltar: 'M15 5l-7 7 7 7',
  avancar: 'M9 5l7 7-7 7',
  consola: 'M3 5h18v14H3zM7 10l3 2-3 2M12 15h5',
  info: 'M12 21a9 9 0 1 0 0-18 9 9 0 0 0 0 18zM12 11v5M12 8h.01',
  pausa: 'M12 21a9 9 0 1 0 0-18 9 9 0 0 0 0 18zM10 9v6M14 9v6',
  grafico: 'M4 20V4M4 20h16M8 16v-4M12 16V8M16 16v-6',
  lista: 'M9 6h11M9 12h11M9 18h11M4 6h.01M4 12h.01M4 18h.01',
  mensagem: 'M4 5h16v11H8l-4 4z',
  lupa: 'M11 18a7 7 0 1 0 0-14 7 7 0 0 0 0 14zM20 20l-4-4',
  parametros: 'M4 7h10M18 7h2M4 17h4M12 17h8M14 4v6M8 14v6',
  balanca: 'M12 4v16M5 20h14M6 8h12M6 8l-3 6a3 3 0 0 0 6 0zM18 8l-3 6a3 3 0 0 0 6 0z',
  servidor: 'M4 4h16v6H4zM4 14h16v6H4zM8 7h.01M8 17h.01',
  nuvem: 'M7 18a4.5 4.5 0 0 1-.4-9A6 6 0 0 1 18 9.5a4 4 0 0 1 0 8.5M12 20v-8M8.5 15.5 12 12l3.5 3.5',
  ligacao: 'M2.5 9.5a14 14 0 0 1 19 0M5.5 13a9.5 9.5 0 0 1 13 0M8.8 16.3a4.8 4.8 0 0 1 6.4 0M12 20h.01',
  actualizar: 'M20 11a8 8 0 0 0-14.5-3.5L3 10M3 4.5V10h5.5M4 13a8 8 0 0 0 14.5 3.5L21 14M21 19.5V14h-5.5',
  telefone: 'M5 3h4l2 5-2.5 1.8a12 12 0 0 0 5.7 5.7L16 13l5 2v4a2 2 0 0 1-2 2A16 16 0 0 1 3 5a2 2 0 0 1 2-2z',
  navegar: 'M21 3 3 10.5l7.5 3L13.5 21z',
} as const

export type NomeIcone = keyof typeof caminhos

const iconesDoDesign: Partial<Record<NomeIcone, string>> = {
  casa: iconeCasa,
  folha: iconeFolha,
  planta: iconePlanta,
  edificio: iconeEdificio,
  prancheta: iconePrancheta,
  escudo: iconeEscudo,
  chuva: iconeChuva,
  sino: iconeSino,
  ajuda: iconeAjuda,
  mais: iconeMais,
  aviso: iconeAviso,
  certo: iconeCerto,
  documento: iconeDocumento,
  camera: iconeCamera,
  moeda: iconeMoeda,
  mapa: iconeMapa,
  localizacao: iconeLocalizacao,
  carteira: iconeCarteira,
  pessoa: iconePessoa,
  sair: iconeSair,
  voltar: iconeVoltar,
  avancar: iconeAvancar,
  grafico: iconeGrafico,
  lista: iconeLista,
  mensagem: iconeMensagem,
  lupa: iconeLupa,
  parametros: iconeParametros,
  calendario: iconeCalendario,
  servidor: iconeServidor,
}

export function Icone({ nome, tamanho = 20, titulo }: { nome: NomeIcone; tamanho?: number; titulo?: string }) {
  const ficheiro = iconesDoDesign[nome]
  if (ficheiro) {
    const estilo = {
      '--icone-tamanho': `${tamanho}px`,
      maskImage: `url("${ficheiro}")`,
      WebkitMaskImage: `url("${ficheiro}")`,
    } as CSSProperties
    return <span className="icone icone-design" style={estilo} aria-hidden={titulo ? undefined : true} role={titulo ? 'img' : undefined} aria-label={titulo} />
  }

  return (
    <svg width={tamanho} height={tamanho} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={1.8} strokeLinecap="round" strokeLinejoin="round" aria-hidden={titulo ? undefined : true} role={titulo ? 'img' : undefined} aria-label={titulo} focusable="false" className="icone">
      <path d={caminhos[nome]} />
    </svg>
  )
}
