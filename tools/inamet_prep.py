#!/usr/bin/env python3
"""
Prepara as séries diárias do INAMET (13 estações) e importa-as para o PostgreSQL. Idempotente.

  python tools/inamet_prep.py                  # normaliza + tools/out/qualidade.md (não toca na BD)
  DATABASE_URL=postgresql://... python tools/inamet_prep.py --importar
      semeia estacoes_meteorologicas e locais_observacao e importa INAMET (diário) e, se existir, tools/out/chirps_mensal.csv

Dados: DATA_DIR (por defeito ./data). Regras de A.7: em falta ≠ 0; negativo ou > 300 mm/dia → quarentena (não entra nos cálculos).
As leituras ficam em observacoes_precipitacao (fonte, versão, SHA-256 do ficheiro de origem, data de ingestão), a tabela que o motor já lê.
"""
from __future__ import annotations

import argparse
import csv
import hashlib
import os
import sys
from collections import defaultdict
from dataclasses import dataclass
from datetime import date, datetime, timedelta
from decimal import Decimal, InvalidOperation
from pathlib import Path
from urllib.parse import urlsplit

from estacoes_inamet import Estacao, ler_estacoes

SAIDA = Path(__file__).resolve().parent / "out"
INICIO, FIM = date(1991, 1, 1), date(2025, 12, 31)
MAX_MM_DIA = Decimal(300)          # A.7
MAX_FALTA_PCT, MAX_FALHA_DIAS = 10.0, 5  # A.7
OK, FALTA, QUARENTENA = "OK", "FALTA", "QUARENTENA"
CODIGOS_FALTA = {"", "NA", "NAN", "NULL", "-", "-99", "-99.9", "-999", "-999.0", "-9999"}
REGIOES = {"Huila": "CentroSul", "CuanzaSul": "CentroOeste", "IcoloEBengo": "Noroeste"}  # CatalogoProvincias (R6, R3, R1)


@dataclass(frozen=True)
class Leitura:
    data: date
    mm: Decimal | None
    flag: str
    bruto: str
    motivo: str = ""


def ler_data(texto: str) -> date:
    return datetime.strptime(texto.strip(), "%d/%m/%Y" if "/" in texto else "%Y-%m-%d").date()


def classificar(d: date, bruto: str) -> Leitura:
    bruto = bruto.strip()
    if bruto.upper() in CODIGOS_FALTA:
        return Leitura(d, None, FALTA, bruto)
    try:
        mm = Decimal(bruto)
    except InvalidOperation:
        mm = None
    if mm is None or not mm.is_finite():
        return Leitura(d, None, QUARENTENA, bruto, "Valor não numérico")
    if mm < 0:
        return Leitura(d, mm, QUARENTENA, bruto, "Valor negativo")
    if mm > MAX_MM_DIA:
        return Leitura(d, mm, QUARENTENA, bruto, f"Acima de {MAX_MM_DIA} mm/dia")
    return Leitura(d, mm, OK, bruto)


def normalizar(caminho: Path, inicio: date = INICIO, fim: date = FIM) -> list[Leitura]:
    """Uma leitura por dia do calendário. Dia sem linha → FALTA; dia repetido com valores diferentes → QUARENTENA."""
    por_dia: dict[date, Leitura] = {}
    with caminho.open(encoding="utf-8-sig", newline="") as f:
        for linha in csv.DictReader(f):
            if not (linha.get("Date") or "").strip():
                continue
            x = classificar(ler_data(linha["Date"]), linha.get("Precipitation") or "")
            antes = por_dia.get(x.data)
            if antes is not None and antes.bruto != x.bruto:
                x = Leitura(x.data, None, QUARENTENA, f"{antes.bruto}|{x.bruto}"[:40], "Dia repetido com valores diferentes")
            por_dia[x.data] = x
    dias = (inicio + timedelta(i) for i in range((fim - inicio).days + 1))
    return [por_dia.get(d) or Leitura(d, None, FALTA, "") for d in dias]


def maior_falha(serie: list[Leitura]) -> int:
    maior = actual = 0
    for x in serie:
        actual = 0 if x.flag == OK else actual + 1
        maior = max(maior, actual)
    return maior


def sha256(p: Path) -> str:
    return hashlib.sha256(p.read_bytes()).hexdigest()


def versao_conjunto(hashes: dict[str, str]) -> str:
    """Muda só se algum ficheiro mudar: uma correcção é uma versão nova, nunca substitui a anterior (A.12)."""
    junto = "".join(f"{c}:{h}\n" for c, h in sorted(hashes.items()))
    return f"inamet-1991-2025-{hashlib.sha256(junto.encode()).hexdigest()[:12]}"


def escrever_relatorio(series: dict[str, tuple[Estacao, list[Leitura]]], hashes: dict[str, str], versao: str) -> Path:
    anos = range(INICIO.year, FIM.year + 1)
    s = ["# Qualidade das séries do INAMET", "",
         f"Gerado por `tools/inamet_prep.py`. Período: {INICIO} a {FIM}. Versão do conjunto: `{versao}`.", "",
         f"Regras (Anexo A.7): no máximo {MAX_FALTA_PCT:.0f}% de dias em falta e nenhuma falha acima de {MAX_FALHA_DIAS} dias seguidos. "
         f"Valor em falta nunca é zero. Negativo ou acima de {MAX_MM_DIA} mm/dia fica em quarentena e conta como falta.", "",
         "## Resumo por estação", "",
         "| Estação | Província | Tipo | Lat | Lon | Alt. (m) | Dias | Em falta | Quarentena | Completude | Maior falha (dias) | Anos que cumprem | Máx. mm/dia |",
         "|---|---|---|---|---|---|---|---|---|---|---|---|---|"]
    por_ano: dict[str, dict[int, tuple[float, int]]] = {}
    for c, (e, serie) in series.items():
        grupos = defaultdict(list)
        for x in serie:
            grupos[x.data.year].append(x)
        por_ano[c] = {a: (100 * sum(x.flag == OK for x in g) / len(g), maior_falha(g)) for a, g in grupos.items()}
        falta, quar = (sum(x.flag == f for x in serie) for f in (FALTA, QUARENTENA))
        bons = sum(p >= 100 - MAX_FALTA_PCT and m <= MAX_FALHA_DIAS for p, m in por_ano[c].values())
        maximo = max((x.mm for x in serie if x.flag == OK), default="—")
        s.append(f"| {c} | {e.provincia} | {'virtual' if e.virtual else 'medida'} | {e.lat} | {e.lon} | {e.altitude:g} | {len(serie)} | {falta} | {quar} | "
                 f"{100 * (len(serie) - falta - quar) / len(serie):.1f}% | {maior_falha(serie)} | {bons}/{len(anos)} | {maximo} |")
    s += ["", "Estação virtual: o próprio ficheiro a identifica como \"Virtual Station\" (série estimada, não medida).", "",
          "## Completude por estação e ano (%)", "", "`*` = não cumpre A.7 nesse ano.", "",
          "| Ano | " + " | ".join(c.removeprefix("INAMET-") for c in series) + " |", "|---|" + "---|" * len(series)]
    for a in anos:
        s.append(f"| {a} | " + " | ".join(
            f"{p:.1f}{'' if p >= 100 - MAX_FALTA_PCT and m <= MAX_FALHA_DIAS else '*'}" for p, m in (por_ano[c][a] for c in series)) + " |")
    s += ["", "## Ficheiros de origem", "", "| Estação | Ficheiro | SHA-256 |", "|---|---|---|"]
    s += [f"| {c} | {e.ficheiro.parent.name}/{e.ficheiro.name} | `{hashes[c]}` |" for c, (e, _) in series.items()]
    destino = SAIDA / "qualidade.md"
    destino.write_text("\n".join(s) + "\n", encoding="utf-8")
    return destino


# ------------------------------------------------------------------- BD ----

def verificar_destino(url: str, permitir_remoto: bool) -> None:
    host = urlsplit(url).hostname or ""
    if host not in ("localhost", "127.0.0.1", "::1") and not permitir_remoto:
        raise SystemExit(f"ERRO: a BD está em {host}, que não é local. Para importar mesmo assim, junte --permitir-remoto.")


def versao_id(cur, fonte: str, versao: str):
    cur.execute('SELECT "Id" FROM fontes_dados WHERE "Codigo" = %s', (fonte,))
    f = cur.fetchone()
    if f is None:
        raise SystemExit(f"ERRO: a fonte {fonte} não existe. Arranque a API uma vez (migrações e seed) antes de importar.")
    cur.execute('''INSERT INTO versoes_conjunto_dados ("Id","FonteDadosId","Versao","Estado","CreatedAt")
                   VALUES (gen_random_uuid(), %s, %s, 'Final', now()) ON CONFLICT ("FonteDadosId","Versao") DO NOTHING''', (f[0], versao))
    cur.execute('SELECT "Id" FROM versoes_conjunto_dados WHERE "FonteDadosId" = %s AND "Versao" = %s', (f[0], versao))
    return f[0], cur.fetchone()[0]


def semear_estacoes(cur, estacoes: list[Estacao]) -> dict[str, str]:
    for e in estacoes:
        cur.execute('''INSERT INTO estacoes_meteorologicas ("Id","Nome","Provincia","Latitude","Longitude","Altitude","Fonte","Codigo","Tipo","Demo","CreatedAt")
                       VALUES (gen_random_uuid(),%s,%s,%s,%s,%s,'Inamet',%s,'Estacao',false,now())
                       ON CONFLICT ("Codigo") WHERE "Codigo" IS NOT NULL DO UPDATE SET "Nome"=EXCLUDED."Nome","Provincia"=EXCLUDED."Provincia",
                         "Latitude"=EXCLUDED."Latitude","Longitude"=EXCLUDED."Longitude","Altitude"=EXCLUDED."Altitude","UpdatedAt"=now()''',
                    (e.nome, e.provincia, e.lat, e.lon, e.altitude, e.codigo))
        cur.execute('''INSERT INTO locais_observacao ("Id","Tipo","Codigo","Latitude","Longitude","Altitude","Regiao","Provincia","Estado","Virtual",
                         "Municipio","MunicipioNormalizado","OrigemCoordenadas","CreatedAt")
                       VALUES (gen_random_uuid(),'Estacao',%s,%s,%s,%s,%s,%s,'Validado',%s,%s,%s,'Informada',now())
                       ON CONFLICT ("Codigo") DO UPDATE SET "Latitude"=EXCLUDED."Latitude","Longitude"=EXCLUDED."Longitude",
                         "Altitude"=EXCLUDED."Altitude","Virtual"=EXCLUDED."Virtual","UpdatedAt"=now()''',
                    (e.codigo, e.lat, e.lon, e.altitude, REGIOES[e.provincia], e.provincia, e.virtual, e.municipio, e.municipio.upper()))
    cur.execute('SELECT "Codigo","Id" FROM locais_observacao WHERE "Codigo" = ANY(%s)', ([e.codigo for e in estacoes],))
    return dict(cur.fetchall())


def importar_linhas(cur, fonte: str, versao: str, granularidade: str, linhas) -> int:
    """linhas: (local_id, inicio, fim, mm, qualidade, estado, motivo, bruto, hash, origem). Só insere o que ainda não existe."""
    f, v = versao_id(cur, fonte, versao)
    cur.execute('''CREATE TEMP TABLE stg (local uuid, inicio date, fim date, mm numeric(12,4), qualidade text, estado text,
                   motivo text, bruto text, hash text, origem text) ON COMMIT DROP''')
    with cur.copy("COPY stg FROM STDIN") as c:
        for x in linhas:
            c.write_row(x)
    cur.execute('''INSERT INTO observacoes_precipitacao ("Id","FonteDadosId","VersaoId","LocalObservacaoId","Inicio","Fim","Granularidade","Milimetros",
                     "Qualidade","IngeridaEm","HashOrigem","HashBruto","EstadoQualidade","MotivoQualidade","ValorBruto","UnidadeOriginal","LinhaOrigem","OrigemDados","CreatedAt")
                   SELECT gen_random_uuid(), %s, %s, local, inicio, fim, %s, mm, qualidade, now(), hash, hash, estado, motivo, bruto, 'mm', origem, 'real', now() FROM stg
                   ON CONFLICT ("FonteDadosId","VersaoId","LocalObservacaoId","Inicio","Fim") DO NOTHING''', (f, v, granularidade))
    n = cur.rowcount
    cur.execute("DROP TABLE stg")
    return n


def linhas_inamet(series, hashes, locais):
    for c, (_, serie) in series.items():
        for x in serie:
            # Quarentena: o valor fica só em ValorBruto, para nenhum cálculo o somar até o INAMET confirmar.
            q = {OK: ("Actualizado", "Valida"), FALTA: ("EmFalta", "Valida"), QUARENTENA: ("Suspeito", "Suspeita")}[x.flag]
            yield (locais[c], x.data, x.data, x.mm if x.flag == OK else None, *q, x.motivo or None, x.bruto or None, hashes[c], None)


def linhas_chirps(caminho: Path, locais):
    h = sha256(caminho)
    with caminho.open(encoding="utf-8", newline="") as f:
        for r in csv.DictReader(f):
            a, m = int(r["ano"]), int(r["mes"])
            fim = date(a + m // 12, m % 12 + 1, 1) - timedelta(1)
            mm = Decimal(r["mm"]) if r["mm"] else None
            yield (locais[r["ponto"]], date(a, m, 1), fim, mm, "Actualizado" if mm is not None else "EmFalta", "Valida", None, r["mm"] or None,
                   h, r["url"].rsplit("/", 1)[1])


def importar(url: str, series, hashes, versao: str) -> None:
    import psycopg
    with psycopg.connect(url, connect_timeout=10) as con, con.cursor() as cur:
        locais = semear_estacoes(cur, [e for e, _ in series.values()])
        print(f"BD: {len(locais)} estações semeadas; INAMET: {importar_linhas(cur, 'INAMET', versao, 'Diaria', linhas_inamet(series, hashes, locais))} leituras novas.")
        chirps = SAIDA / "chirps_mensal.csv"
        if chirps.is_file():
            from chirps_cog import BASE, VERSAO_MENSAL
            n = importar_linhas(cur, "CHIRPS", VERSAO_MENSAL, "Mensal", linhas_chirps(chirps, locais))
            print(f"BD: CHIRPS mensal: {n} leituras novas ({BASE}/rainfall_chirps_monthly/).")
        else:
            print("AVISO: sem tools/out/chirps_mensal.csv: fonte de confirmação indisponível (os casos vão ao Operador, A.6).")


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--importar", action="store_true", help="importa para a BD de DATABASE_URL")
    ap.add_argument("--permitir-remoto", action="store_true", help="aceita uma BD que não seja local")
    a = ap.parse_args()
    url = os.environ.get("DATABASE_URL", "")
    if a.importar:
        if not url:
            raise SystemExit("ERRO: defina DATABASE_URL.")
        verificar_destino(url, a.permitir_remoto)

    estacoes = ler_estacoes()
    series = {e.codigo: (e, normalizar(e.ficheiro)) for e in estacoes}
    hashes = {e.codigo: sha256(e.ficheiro) for e in estacoes}
    versao = versao_conjunto(hashes)
    SAIDA.mkdir(exist_ok=True)
    with (SAIDA / "inamet_diario.csv").open("w", encoding="utf-8", newline="") as f:
        w = csv.writer(f)
        w.writerow(["estacao", "data", "mm", "flag"])
        w.writerows((c, x.data, "" if x.mm is None else x.mm, x.flag) for c, (_, s) in series.items() for x in s)
    print(f"{len(series)} estações, versão {versao}; {escrever_relatorio(series, hashes, versao)}")
    if a.importar:
        importar(url, series, hashes, versao)
    return 0


if __name__ == "__main__":
    sys.exit(main())
