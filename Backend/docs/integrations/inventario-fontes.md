# Integração e qualidade climática

## Disponibilidade

| Fonte prevista | Uso possível | Estado real nesta preparação |
|---|---|---|
| INAMET | Principal nacional | API, ficheiros, acesso, licença e SLA não confirmados |
| GGPEN / TECH-AGRO | Geoespacial e índices complementares | Produtos, formatos e direitos não confirmados |
| CHIRPS | Histórico e contingência | Variante, resolução, licença e homologação por confirmar |
| ERA5 / ERA5-Land | Comparação e lacunas | Produto, acesso, latência e adequação contratual por confirmar |

Não foram executadas consultas nem inventados endpoints. Uma fonte de comparação não se torna fonte de liquidação. Fonte alternativa exige homologação e previsão no PolicySnapshot. Não interpolar valores entre fontes para liquidar.

## Caminho CSV proposto

1. Operator submete ficheiro limitado em tamanho/linhas, com source_id, dataset_version e perfil de importação autorizado.
2. Guardar artefacto privado, hash SHA-256, nome sanitizado, origem e licença. Mesmo hash/fonte/versão retorna importação existente; reutilização inconsistente dá conflito.
3. Validar cabeçalhos, codificação, separador, decimal, unidades e datas; nunca adivinhar silenciosamente formato.
4. Validar linhas em staging; relatório por linha e QualityIssue. Na demo, publicação atómica do lote: erro bloqueante impede disponibilizar lote parcial ao motor.
5. Publicar observações imutáveis e gerar trabalho de avaliação por outbox. Correcção usa nova DatasetVersion com ligação à anterior.

Campos obrigatórios propostos: source_id, dataset_version, product_variant, station_or_cell_id, latitude, longitude, observation_start, observation_end, original_value, original_unit, quality, finality, origin_reference, license_reference. Recepção e checksum são capturados pelo servidor; normalized_value_mm é derivado apenas por conversão validada. Timestamp com offset obrigatório. Para CSV diário, cada linha deve corresponder exactamente ao dia meteorológico definido no perfil.

Valores negativos, NaN, infinitos, intervalos invertidos, coordenadas fora de domínio e unidade desconhecida são inválidos. Repetição exacta de linha deduplica; mesma chave com valor diferente bloqueia publicação e cria conflito. Não presumir que a versão mais recente é automaticamente a contratualmente seleccionável.

## Geografia e qualidade

Mapear parcela à estação/célula por método documentado, com versão, distância e cobertura. Não inventar precisão ao associar um ponto a um pixel. Fixar o mapeamento na evidência e na apólice quando aplicável. Falta de correspondência bloqueia.

Qualidade distingue missing, invalid, conflicting, late, preliminary e valid. Atraso e preliminar dependem das regras contratadas. Seleccionar exactamente um dado admissível por dia; cobertura conta dias esperados e conhecidos. P30 exige 30 dias completos, não 30 linhas. Conservar original, normalizado, conversão, revisão e justificação da selecção.

## Adaptadores

Porta de ingestão devolve observações com proveniência e problemas de qualidade, sem decidir indemnizações. Adaptadores CSV e futuros fornecedores têm parsing, timeout, rate limit e erros próprios. Contrato exacto e testes com ficheiro real autorizado precedem cada integração. SPI, NDVI, CDD e humidade ficam fora do motor inicial; previsões apenas podem originar alertas claramente identificados.
