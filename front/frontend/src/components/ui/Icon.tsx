import type { ReactNode } from 'react'

type IconName =
  | 'home' | 'sliders' | 'cloudRain' | 'wallet' | 'help' | 'bell' | 'arrowLeft' | 'arrowRight'
  | 'umbrella' | 'calendar' | 'refresh' | 'plus' | 'file' | 'cloudOff'
  | 'mapPin' | 'radio' | 'sun' | 'alert' | 'zap' | 'xCircle' | 'check'
  | 'download' | 'phone' | 'paperclip' | 'headphones' | 'globe' | 'send'

type Props = { name: IconName; size?: number; strokeWidth?: number }

/** Ícones SVG leves, sem depender de emojis ou de uma biblioteca externa. */
export function Icon({ name, size = 18, strokeWidth = 1.8 }: Props) {
  const common = { fill: 'none', stroke: 'currentColor', strokeWidth, strokeLinecap: 'round' as const, strokeLinejoin: 'round' as const }

  const shapes: Record<IconName, ReactNode> = {
    home: <><path {...common} d="M3 10.5 9 4l6 6.5" /><path {...common} d="M4.5 9.5V15h9V9.5M7.5 15v-3h3v3" /></>,
    sliders: <><path {...common} d="M4 5h12M4 12h12M4 19h12" /><circle {...common} cx="8" cy="5" r="1.6" /><circle {...common} cx="12" cy="12" r="1.6" /><circle {...common} cx="7" cy="19" r="1.6" /></>,
    cloudRain: <><path {...common} d="M5 13.5a4 4 0 1 1 1-7.87A5 5 0 0 1 15.7 8.2 3.2 3.2 0 1 1 15 14H5Z" /><path {...common} d="M7 16l-.7 2M11 16l-.7 2M15 16l-.7 2" /></>,
    wallet: <><path {...common} d="M3.5 6.5h11A1.5 1.5 0 0 1 16 8v7.5H4A1.5 1.5 0 0 1 2.5 14V6a2 2 0 0 1 2-2h9" /><path {...common} d="M12 10h4v3h-4a1.5 1.5 0 0 1 0-3Z" /><circle cx="13" cy="11.5" r=".5" fill="currentColor" /></>,
    help: <><circle {...common} cx="9" cy="9" r="6.5" /><path {...common} d="M6.9 7.2a2.2 2.2 0 1 1 3.1 2c-.7.3-1 .7-1 1.5" /><path {...common} d="M9 13.2h.01" /></>,
    bell: <><path {...common} d="M4.5 12.5h9l-1-1.6V8a3.5 3.5 0 0 0-7 0v2.9l-1 1.6Z" /><path {...common} d="M7.5 14.5a1.7 1.7 0 0 0 3 0" /></>,
    arrowLeft: <><path {...common} d="m10.5 5-4 4 4 4" /><path {...common} d="M6.5 9H15" /></>,
    arrowRight: <><path {...common} d="m7.5 5 4 4-4 4" /><path {...common} d="M3 9h8.5" /></>,
    umbrella: <><path {...common} d="M3 10a6 6 0 0 1 12 0c-1.2-1-2.3-1.4-3.5 0-1.2-1.4-2.3-1.4-3.5 0-1.2-1.4-2.3-1-5 0Z" /><path {...common} d="M9 10v4a2 2 0 0 0 3 1.7" /></>,
    calendar: <><rect {...common} x="3" y="4.5" width="12" height="11" rx="2" /><path {...common} d="M6 3v3M12 3v3M3 8h12" /><path {...common} d="M6 11h.01M9 11h.01M12 11h.01" /></>,
    refresh: <><path {...common} d="M14.5 6.5A5.5 5.5 0 1 0 15 12" /><path {...common} d="M14.5 3.5v3h-3" /></>,
    plus: <><path {...common} d="M9 4v10M4 9h10" /></>,
    file: <><path {...common} d="M5 2.8h5l3 3V15H5z" /><path {...common} d="M10 2.8v3h3M7 9h4M7 12h4" /></>,
    cloudOff: <><path {...common} d="m3 4 12 10" /><path {...common} d="M5 13.5a4 4 0 0 1 1-7.87A5 5 0 0 1 15.7 8.2" /><path {...common} d="M15 14H8" /></>,
    mapPin: <><path {...common} d="M9 15s4-3.8 4-7a4 4 0 1 0-8 0c0 3.2 4 7 4 7Z" /><circle {...common} cx="9" cy="8" r="1.3" /></>,
    radio: <><circle {...common} cx="9" cy="9" r="2" /><path {...common} d="M4.8 4.8a6 6 0 0 0 0 8.4M13.2 4.8a6 6 0 0 1 0 8.4" /><path {...common} d="M2.5 2.5a9 9 0 0 0 0 13M15.5 2.5a9 9 0 0 1 0 13" /></>,
    sun: <><circle {...common} cx="9" cy="9" r="3" /><path {...common} d="M9 2v1.5M9 14.5V16M2 9h1.5M14.5 9H16M4 4l1 1M13 13l1 1M14 4l-1 1M5 13l-1 1" /></>,
    alert: <><path {...common} d="m9 2.8 6 11H3l6-11Z" /><path {...common} d="M9 7v3M9 12h.01" /></>,
    zap: <><path {...common} d="m10 2-6 8h4l-1 6 6-8H9l1-6Z" /></>,
    xCircle: <><circle {...common} cx="9" cy="9" r="6.5" /><path {...common} d="m6.5 6.5 5 5M11.5 6.5l-5 5" /></>,
    check: <><circle {...common} cx="9" cy="9" r="6.5" /><path {...common} d="m6 9 2 2 4-4" /></>,
    download: <><path {...common} d="M9 3v8M6 8l3 3 3-3M4 14.5h10" /></>,
    phone: <><path {...common} d="M5 3.5 7 3l1.2 3-1.5 1.2a10 10 0 0 0 4.1 4.1L12 9.8 15 11l-.5 2c-.3 1.3-1.7 2-2.9 1.5A13 13 0 0 1 4.5 6.4C4 5.2 4 3.8 5 3.5Z" /></>,
    paperclip: <><path {...common} d="m12.5 5.5-5.8 5.8a2.1 2.1 0 0 0 3 3l5-5a3.2 3.2 0 1 0-4.5-4.5l-5.4 5.4" /></>,
    headphones: <><path {...common} d="M3.5 10a5.5 5.5 0 0 1 11 0v3.5" /><path {...common} d="M3.5 11.5h2v4h-2zM12.5 11.5h2v4h-2z" /></>,
    globe: <><circle {...common} cx="9" cy="9" r="6.5" /><path {...common} d="M2.7 9h12.6M9 2.5c2 2 2 11 0 13M9 2.5c-2 2-2 11 0 13" /></>,
    send: <><path {...common} d="m3 3 12 6-12 6 2.5-6L3 3Z" /><path {...common} d="M5.5 9H15" /></>,
  }

  return <svg width={size} height={size} viewBox="0 0 18 18" aria-hidden="true">{shapes[name]}</svg>
}
