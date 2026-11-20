type Props = { color: string; title: string; detail: string; date: string }

export function TimelineItem({ color, title, detail, date }: Props) {
  return <div className="timeline-item"><i className={color}>◉</i><span><strong>{title}</strong><small>{detail}</small></span><time>{date}</time></div>
}
