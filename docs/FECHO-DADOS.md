# Fecho dos dados (feature/fecho-dados, 2026-12-17)

Fontes, datasets, qualidade, calibração e validação dos requisitos da NOSSA. Nada foi aplicado à base da Render.

## Estado de cada tarefa

| Tarefa | Estado | Resumo |
|---|---|---|
| D1 Fontes | Feito | GGPEN (confirmação), ERA5 via Open-Meteo (contingência), NASA_POWER (sombra, inactiva), CHIRPS_PENTADAS (sombra). `docs/dados/FONTES-DADOS.md`. |
| D4 Datasets NOSSA | Feito | Valor bruto, unidade, código de falta, linha de origem e `origemDados` por observação; `-999` e `NA` como falta; estações virtuais marcadas. |
| D3 Qualidade | Feito | Valida, Suspeita e Rejeitada sem mudar o valor; quarentena de conflitos resolvida pelo Gestor; saúde por fonte e estação; fonte crítica suspende o evento. |
| D5 Desempenho | Parcial | Retoma corrigida e reactivada; pêntadas 14,1 s → 5,1 s. **200 mil linhas em < 20 s não cumprido** (31,7–48,6 s): `docs/desempenho.md`. |
| D2 Estado dos dados | Feito | `GET /dados/estado`; a importação em massa passa pela qualidade antes das pêntadas. |
| D6 CHIRPS | Feito | `POST /fontes/chirps/importar`, lacunas por estação, `tools/extrair_chuva.py --geotiff-dir` (offline). |
| D7 ERA5 | Feito | Adaptador Open-Meteo (host fixo, tempo limite, tentativas, cache, limite por ciclo) e worker. Copernicus CDS directo e NASA POWER: **FORA DO ÂMBITO** por decisão (importação por ficheiro, F5); fica só a interface `IClienteCopernicusCds` e a NASA_POWER inactiva. ERA5 desligado em produção (Open-Meteo gratuito só não comercial). |
| D8 INAMET + GGPEN | Feito | `idExterno` idempotente (409 se mudar), temperatura, atraso; NDVI e áreas agrícolas; aviso de parcela fora de área; modelo combinado. |
| D9 Backtest e calibração | Feito | `/backtest`, `/calibracao`, `propor-parametros` (só Provisório). A cobertura só conta como Calibrada com os parâmetros do produto Calibrado ou Oficial. |
| D11 Demonstrações | Feito | As 10 do enunciado em `DemonstracoesObrigatoriasTests`; cotação por nível; geração automática idempotente; cenários SemActivacao, EventoDuplicado e FalhaDeDados; exposição e alertas no painel; `/eventos/{id}/evidencia`; auditoria dos pagamentos. `docs/requisitos-nossa.md`. |
| D10 Documentação | Feito | API.md, seguranca.md (§11), PENDENCIAS.md, README, roteiro-demo.md, datasets-nossa.md, desempenho.md, openapi.json (208 caminhos), demo.http. |

## Decisões

1. As fontes já semeadas mantêm o seu papel. As novas seguem o modelo da NOSSA: INAMET decide, GGPEN confirma, ERA5 é contingência, CHIRPS é sombra.
2. Foi criada `CHIRPS_PENTADAS` em vez de mudar a `CHIRPS`, que é diária e recusa pêntadas (`GRANULARIDADE_DIFERENTE_DA_FONTE`).
3. Os códigos de falta adicionais (`-999`, `NA`) são globais aos pacotes (`Pacotes:CodigosEmFaltaAdicionais`).
4. O alerta ao Gestor é um registo de auditoria e uma linha em `alertas` do painel, não um email.
5. A quarentena só se aplica a lotes e pacotes; uma observação isolada com outro valor segue as regras existentes.
6. Um valor acima do máximo diário fica Suspeito, não Rejeitado: o valor bruto é preservado e uma pessoa decide.
7. O modelo combinado depende dos dados: uma estação decisora com uma grelha de confirmação atribuída exige a confirmação; sem ela, o resultado é Preliminar.
8. Os dados simulados e os que vêm só do ERA5 dão no máximo um evento Preliminar, nunca Aprovado nem Pago.
9. As listas (arrays) de configuração ficam como valores por omissão nas classes, porque o binder acrescenta elementos às listas do appsettings em vez de as substituir.
10. O ERA5 fica ligado por omissão (o Open-Meteo não pede chave); desliga-se com `FontesExternas:Era5Activo=false`. **Actualização (importação por ficheiro, F5):** desligado em `appsettings.Production.json` (plano gratuito do Open-Meteo só para uso não comercial), ligado em Development e Staging; muda-se com `FontesExternas__Era5Activo`.
11. O índice novo (FonteDadosId, EstadoQualidade) foi retirado: custava na importação em massa.
12. A geração concorrente usa um bloqueio por chave dentro do processo e, entre processos, o índice único `ChaveIdempotencia`. Uma violação 23505 no Postgres passa a 409 `CHAVE_DUPLICADA`, nunca 500.
13. A geração automática reutiliza `GerarAsync`. Uma janela sem pêntadas completas fica para o ciclo seguinte (a falta não conta como zero).
14. A ordem de pagamento e a confirmação ficam auditadas com a mesma acção (`PagarEventoSinistro`). O teste exige as duas entradas.
15. A regra 17 (nenhum service conhece o nome de uma fonte) mantém-se:
    - a série da estação escolhe-se pelo tipo `Estacao`;
    - a grelha de referência das lacunas vem de `Qualidade:FonteReferenciaLacunas`;
    - as constantes `FontesConhecidas` passaram para `Configuracao`.
16. `tools/gerar-openapi.sh` desliga os dois workers novos, para não haver chamadas externas ao gerar o contrato.

## Resultado da suite

`dotnet test` com o .NET 8 de `/usr/lib/dotnet`, sem `DOTNET_ROLL_FORWARD`: **683 testes, 675 aprovados, 0 falhas, 8 ignorados**, em 2,9 min.
Os 8 ignorados são os 6 de `PostgresVolumeTests` (sem `CADELABS_TESTE_PG`) e os 2 do pacote real da NOSSA (sem `NOSSA_DATASETS`).
A 1.ª corrida, com a máquina sobrecarregada, teve 11 falhas:
- 6 eram tempos limite de 100 s e passaram isoladas;
- as outras 5 foram corrigidas: a regra 17 em `QualidadeDadosService`, os GETs dos 3 enums novos e as contagens do seed em `ObservacoesEndpointTests`.

## Testes alterados

- **Novos:**
  - `FechoDadosTests`, `FechoDadosConsensoTests` e `FechoDadosBacktestTests`;
  - `DemonstracoesObrigatoriasTests`: 7 testes, entre eles a concorrência (8 pedidos simultâneos dão 1 evento) e a geração automática idempotente.
- **`ObservacoesEndpointTests`:** o número de fontes semeadas passou de 7 para 11, e o ERA5 usa o adaptador `Era5OpenMeteo`. É uma consequência directa do seed novo; nenhuma regra mudou.
- **`PostgresVolumeTests`:**
  - a retoma foi reactivada (corrigida);
  - os 200 mil em < 20 s continuam com `Skip`, com os números novos;
  - a fixture corre `AvaliarQualidade` entre a importação e as pêntadas.
- **`Falsos.cs`:** `GetByIdExternoAsync`.
- **Python:** `test_extrair_chuva.py` (2 testes CHIRPS offline; 20 OK).

## Migração

Só uma: `20261216221705_FechoDadosQualidade` (10 `AddColumn`, 11 `CreateIndex`, 4 `CreateTable`; sem drops nem renomeações no `Up`). A API aplica-a no arranque. Para a testar antes, numa base **local**:

```bash
cd /home/dosvaldo/Documentos/Hackathons/HackathonNS/Backend
DOTNET_ROLL_FORWARD=Major dotnet ef database update --project src/CadeLabs.Infrastructure --startup-project src/CadeLabs.Api --connection "Host=127.0.0.1;Port=5432;Database=cadelabs_local;Username=postgres;Password=A_TUA_SENHA_LOCAL"
```

Nunca correr `dotnet ef migrations remove`: liga-se à base configurada nos user-secrets, que pode ser a da Render.

## Desempenho (antes e depois)

| Passo | Antes | Depois |
|---|---|---|
| Importar 200 mil linhas | 32–37 s | 31,7 s (48,6 s com a máquina muito carregada) |
| Reimportar | 8,2–9,8 s | 9,6–13,9 s |
| Pêntadas | 14,1 s | 5,1 s |
| Climatologia | 1,7 s | 1,7 s |
| Retoma do worker | falhava | passa |
| Janela de 30 dias | — | mediana 9,9 ms, p95 18,8 ms |

Pormenores e causa em `docs/desempenho.md`.

## Números a confirmar com a NOSSA

- Níveis: limites de 70, 50 e 30 % da normal; capital de 25, 50 e 100 %; probabilidades de 30, 15 e 5 %.
- Carregamento `CARREGAMENTO_TOTAL_PCT`.
- `FONTES_TOLERANCIA_MM`, `MARGEM_ERRO_FONTE_MM` e `CALIBRACAO_PENTADA_SECA_MM` (5 mm).
- `DADOS_ATRASO_MAX_DIAS`, `FRESCURA_JANELA_DIAS`, `CALIBRACAO_PARES_MIN`.
- Meses da época das chuvas por região (por omissão, Novembro a Março).
- As 5 perguntas de `docs/datasets-nossa.md`: unidade, códigos de falta, estação virtual, formato de data e licença.
- A licença do ERA5/Open-Meteo para uso comercial: o plano gratuito é só para uso não comercial.

## O que não foi possível verificar

- A importação de 200 mil linhas abaixo de 20 s: não cumprida. Precisa de mudanças não aditivas aos índices.
- A corrida no Postgres depois de a qualidade ter entrado no pipeline: a fixture foi alterada, mas não voltou a correr com `CADELABS_TESTE_PG`. O tempo de `AvaliarQualidade` com 200 mil linhas não foi medido.
- Chamadas reais ao Open-Meteo: os testes nunca usam a rede (`HttpMessageHandler` falso).
- `GeoTIFF` CHIRPS reais: o modo offline foi testado com um leitor falso.
- A aplicação da migração a uma base real.
- O pacote real da NOSSA (`NOSSA_DATASETS`) com o pipeline de qualidade novo.
- As medições correram com a máquina sobrecarregada (swap cheia, carga entre 13 e 25), por isso os tempos variam ±30 %.
