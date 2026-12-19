/** Estado da ligação no topo da área do Inspector. Ao voltar a rede (ou ao abrir a área), envia o que ficou na fila. */
import { useEffect } from 'react'
import { filaCampo } from '../campo/fila'
import { Icone } from '../componentes/Icone'
import { useOnline } from '../ecras/inspector/comum'
import { dadosMudaram } from '../estado/dados'

export function LigacaoCampo() {
  const online = useOnline()
  useEffect(() => {
    if (online) void filaCampo.reenviarPendentes().then((r) => { if (r.enviadas > 0) dadosMudaram() })
  }, [online])
  return <span className={`topo-ligacao ${online ? '' : 'desligada'}`} role="status"><Icone nome="ligacao" tamanho={15} />{online ? 'Online' : 'Offline'}</span>
}
