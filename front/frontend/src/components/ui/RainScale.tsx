type Props = { value: number }

/** Escala de leitura do índice de chuva, usada no painel e no simulador. */
export function RainScale({ value }: Props) {
  const position = `${Math.min(97, Math.max(2, (value / 320) * 100))}%`
  return <div className="rain-scale"><div className="scale-bar"><i style={{ left: position }} /></div><div className="scale-caption"><span>Gatilho Seca<br />≤ 80 mm</span><span>Zona Segura<br />81–179</span><span>Gatilho Excesso<br />≥ 180 mm</span></div></div>
}
