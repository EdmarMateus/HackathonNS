# Dados entregues pela NOSSA

Só o que está verificado no código e nos testes. Tudo o que não foi verificado está marcado **[A CONFIRMAR]**.

## Formato (verificado)

- Um CSV por estação, numa pasta por província (ex.: `Huila/Mapunda.csv`, `Icolo-e-Bengo/Zango.csv`, `Cuanza-Sul/CaculoVS.csv`).
- Cabeçalho: `Station Name,Lat.,Lon.,Land Id.,Alt.,Date,Precipitation`.
  - É formato longo: uma linha por dia, com os metadados da estação repetidos em cada linha.
  - `Land Id.` é `AGO`.
- Datas em dois formatos: `AAAA-MM-DD` (Zango) e `DD/MM/AAAA` (Calulo).
- Alguns ficheiros terminam as linhas com uma vírgula (coluna vazia, ignorada).
- Há estações virtuais: o nome traz `(Virtual Station)`, como "Calulo (Virtual Station)".
- O preset de leitura é `nossa_estacao_csv_v1`:
  - Africa/Luanda, dia a começar às 00:00, mm, valor em falta = célula vazia, qualidade `Preliminar`;
  - fonte `NOSSA_ESTACOES` em papel **Sombra** (compara, não decide pagamentos).
- Os ficheiros recebidos ficam `Restrito` por omissão: não saem em exportações.

## Resultado com o pacote real (verificado)

- A aceitação `[FactDatasetsNossa]` (`NOSSA_DATASETS` a apontar para a pasta) correu localmente com os **13 ficheiros** e passou em 7 min 33 s.
- Depois de importados e validados, **Cuanza Sul, Huíla e Icolo e Bengo ficam `EstacaoParcial`**. O estado das outras províncias não foi registado nessa corrida.
- No repositório só há dois excertos para os testes automáticos: `Zango.csv`, com 70 dias desde 1991-01-01, e `CaculoVS.csv`, com 40 dias desde 01/01/1991.

## Perguntas à NOSSA

1. Unidade da precipitação (assumimos mm) e hora de início do dia de observação (assumimos 00:00 de Luanda). **[A CONFIRMAR]**
2. Códigos de falta: hoje só a célula vazia conta como falta. Há outros (`-99`, `9999`)? **[A CONFIRMAR]**
3. O que é uma "Virtual Station": interpolação, satélite ou outro método? Pode contar para a cobertura como estação? **[A CONFIRMAR]**
4. A data `DD/MM/AAAA` é sempre dia/mês? **[A CONFIRMAR]**
5. Licença e uso permitido dos dados (hoje `Restrito`). **[A CONFIRMAR]**

## Fecho dos dados (2026-12-17): como cada pergunta ficou resolvida por configuração

Nenhuma resposta foi assumida como verdadeira; cada uma ficou num sítio onde se muda sem alterar código.

1. **Unidade e hora do dia:** cada observação guarda agora `ValorBruto` e `UnidadeOriginal`. Se a NOSSA disser outra unidade, muda-se o mapeamento do preset e reimporta-se; o valor original não se perde.
2. **Códigos de falta:** `Pacotes:CodigosEmFaltaAdicionais` (por omissão `-999` e `NA`) junta-se à célula vazia em todos os presets. A linha em falta fica com `CodigoFalta` e `LinhaOrigem`; falta nunca conta como zero.
3. **Estação virtual:** fica marcada `LocalObservacao.Virtual = true` e aparece em `GET /estacoes/{id}/qualidade`. Continua em papel Sombra: não decide pagamentos até a NOSSA dizer o método.
4. **Datas `DD/MM/AAAA`:** o preset lê dia/mês; uma data impossível (mês > 12) é recusada com `DATA_ILEGIVEL` e a origem da linha, sem adivinhar. **[A CONFIRMAR]** continua.
5. **Licença:** os ficheiros continuam `Restrito`: fora de exportações, da demonstração e do repositório.

Qualidade: cada valor importado passa por `AvaliarQualidade` (Valida, Suspeita ou Rejeitada) antes das pêntadas. Ver `docs/dados/FONTES-DADOS.md`.

## Importar um ficheiro de cada vez, por província (2026-12-17)

A NOSSA envia um ficheiro de cada vez. A entrada em massa (zip com uma pasta por província) saiu do contrato público; só volta com `Importacao:EmMassaActiva=true`.

1. Escolher a **fonte** (`GET /api/v1/fontes`, normalmente `NOSSA_ESTACOES`), a **província** (`GET /api/v1/provincias`) e escrever o **município** (ou outra região dentro da província).
2. `POST /api/v1/ficheiros-dados` (multipart) com um só CSV, no máximo 5 MB e 50 000 linhas. Formatos lidos sem configurar nada:
   - o ficheiro da NOSSA tal como vem (`Station Name,Lat.,Lon.,Land Id.,Alt.,Date,Precipitation`): o local é a estação do ficheiro, com as coordenadas do ficheiro;
   - só `Date,Precipitation`: o local é o município do formulário. As coordenadas vêm do formulário; sem elas, usa-se o centro da província e o local fica marcado "coordenadas aproximadas".
3. A resposta é a **prévia**: período, local (novo ou existente), contagens (válidas, suspeitas, rejeitadas, duplicadas ignoradas, conflitos em quarentena, lacunas), avisos e o estado da cobertura da província antes e depois.
4. `POST /api/v1/lotes/{loteId}/aceitar` ou `/rejeitar`. A prévia expira em 24 h (`Importacao:ExpiracaoPreviaHoras`).

Regras:

- O mesmo município escrito de outra forma ("Caála", "CAALA", "caala ") é o mesmo local. Um ficheiro novo do mesmo local acrescenta à série.
- O mesmo ficheiro outra vez dá `jaImportado: true` e aceitar não muda nada. Dias que já existiam com outro valor vão para a quarentena; o valor antigo continua a contar até o Gestor decidir.
- Coordenadas fora da província escolhida dão o aviso `COORDENADA_FORA_DA_PROVINCIA`, que não bloqueia.
- Os ficheiros ficam **Restritos** por omissão. `licenca=Livre` só com a autorização da NOSSA.
- Uma estação aceite pelo Gestor com coordenadas exactas fica validada e pode subir a cobertura da província (por exemplo Sem dados → Estação parcial). Com coordenadas aproximadas fica por validar.

Guia do ecrã para o front: `docs/front/formulario-importacao.md`.
