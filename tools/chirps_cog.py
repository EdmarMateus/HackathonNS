#!/usr/bin/env python3
"""
CHIRPS v2.0 por píxel, a partir dos COG públicos da Digital Earth Africa. Nunca descarrega rasters inteiros: lê uma janela de 1 píxel por ponto.

  mensal  — 1991–2025 nas 13 estações, para o teste de consistência do risco (Anexo A.2, passo 6). Saída: tools/out/chirps_mensal.csv
  diario  — só os dias em falta de um ponto (preenchimento de falhas, Anexo A.7); no máximo MAX_DIAS por pedido.

  python tools/chirps_cog.py mensal
  python tools/chirps_cog.py diario --ponto INAMET-CELA-BAMBUCA --lat -11.116667 --lon 15.016667 --dias 2020-01-15,2020-01-16
"""
from __future__ import annotations

import argparse
import csv
import os
import sys
import time
from concurrent.futures import ThreadPoolExecutor, as_completed
from datetime import date
from pathlib import Path

os.environ.update(GDAL_DISABLE_READDIR_ON_OPEN="EMPTY_DIR", GDAL_HTTP_MULTIPLEX="YES", VSI_CACHE="TRUE",
                  CPL_VSIL_CURL_ALLOWED_EXTENSIONS=".tif", GDAL_HTTP_TIMEOUT="30", GDAL_HTTP_CONNECTTIMEOUT="10",
                  GDAL_HTTP_MAX_RETRY="2", GDAL_HTTP_RETRY_DELAY="1")

BASE = "https://deafrica-input-datasets.s3.af-south-1.amazonaws.com"
SAIDA = Path(__file__).resolve().parent / "out"
VERSAO_MENSAL, VERSAO_DIARIA = "v2.0-mensal", "v2.0-diario"
MAX_DIAS = 31
MAX_FALTA_PCT = 10  # A.2, passo 5
COLUNAS = ["ponto", "ano", "mes", "mm", "url"]


def url_mensal(ano: int, mes: int) -> str:
    return f"{BASE}/rainfall_chirps_monthly/chirps-v2.0_{ano}.{mes:02d}.tif"


def url_diario(d: date) -> str:
    return f"{BASE}/rainfall_chirps_daily/{d:%Y/%m}/chirps-v2.0_{d:%Y.%m.%d}.tif"


def ler_pixeis(url: str, pontos: list[tuple[str, float, float]], abrir=None) -> list[tuple[str, float | None]]:
    """mm de cada ponto (código, lat, lon). Sem dados (nodata, negativo ou fora da grelha) → None, nunca zero."""
    import rasterio
    from rasterio.windows import Window
    with (abrir or rasterio.open)(f"/vsicurl/{url}") as r:
        saida = []
        for codigo, lat, lon in pontos:
            linha, coluna = r.index(lon, lat)
            if not (0 <= linha < r.height and 0 <= coluna < r.width):
                saida.append((codigo, None))
                continue
            v = float(r.read(1, window=Window(coluna, linha, 1, 1))[0, 0])
            saida.append((codigo, round(v, 4) if v >= 0 and v != r.nodata else None))
        return saida


def ler_dias_em_falta(ponto: str, lat: float, lon: float, dias: list[date], abrir=None) -> list[tuple[str, date, float | None, str]]:
    """Adaptador de A.7: só os dias pedidos, só o píxel do ponto."""
    if len(dias) > MAX_DIAS:
        raise ValueError(f"{len(dias)} dias pedidos; o preenchimento de falhas lê no máximo {MAX_DIAS}.")
    with ThreadPoolExecutor(8) as ex:
        valores = list(ex.map(lambda d: ler_pixeis(url_diario(d), [(ponto, lat, lon)], abrir)[0][1], dias))
    return [(ponto, d, mm, url_diario(d)) for d, mm in zip(dias, valores)]


def mensal(inicio: int, fim: int, threads: int, limite_s: int) -> int:
    from estacoes_inamet import ler_estacoes
    pontos = [(e.codigo, e.lat, e.lon) for e in ler_estacoes()]
    meses = [(a, m) for a in range(inicio, fim + 1) for m in range(1, 13)]
    t0, linhas, falhas, ausentes = time.monotonic(), [], [], []
    print(f"CHIRPS mensal: {len(meses)} ficheiros, {len(pontos)} pontos, {threads} threads.", flush=True)
    ex = ThreadPoolExecutor(threads)
    tarefas = {ex.submit(ler_pixeis, url_mensal(a, m), pontos): (a, m) for a, m in meses}
    try:
        for n, t in enumerate(as_completed(tarefas, timeout=limite_s), 1):
            a, m = tarefas[t]
            try:
                linhas += [(p, a, m, "" if mm is None else mm, url_mensal(a, m)) for p, mm in t.result()]
            except Exception as e:
                if "404" in str(e):  # mês que o espelho não tem: fica em falta, explícito (nunca zero)
                    ausentes.append(f"{a}-{m:02d}")
                    linhas += [(p, a, m, "", url_mensal(a, m)) for p, _, _ in pontos]
                else:
                    falhas.append((a, m, str(e)[:120]))
            if n % 50 == 0 or n == len(meses):
                print(f"{n}/{len(meses)} ficheiros, {len(falhas)} falhas, {len(ausentes)} inexistentes, {time.monotonic() - t0:.0f} s", flush=True)
    except TimeoutError:
        falhas.append((0, 0, f"limite de {limite_s} s"))
    if len(ausentes) * 100 > MAX_FALTA_PCT * len(meses):
        falhas.append((0, 0, f"{len(ausentes)} meses inexistentes"))
    if falhas:
        print(f"INDISPONIVEL: {len(falhas)} falhas, ex.: {falhas[:3]}. Nada gravado.", file=sys.stderr, flush=True)
        os._exit(1)  # não espera pelas leituras ainda penduradas
    SAIDA.mkdir(exist_ok=True)
    destino = SAIDA / "chirps_mensal.csv"
    with destino.open("w", encoding="utf-8", newline="") as f:
        w = csv.writer(f)
        w.writerow(COLUNAS)
        w.writerows(sorted(linhas))
    sem_ficheiro = ", ".join(sorted(ausentes)) or "nenhum"
    print(f"OK: {destino} ({len(linhas)} linhas; meses em falta: {sem_ficheiro}; {time.monotonic() - t0:.0f} s)", flush=True)
    return 0


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = ap.add_subparsers(dest="modo", required=True)
    m = sub.add_parser("mensal")
    m.add_argument("--inicio", type=int, default=1991)
    m.add_argument("--fim", type=int, default=2025)
    m.add_argument("--threads", type=int, default=16)
    m.add_argument("--limite-s", type=int, default=570)
    d = sub.add_parser("diario")
    d.add_argument("--ponto", required=True)
    d.add_argument("--lat", type=float, required=True)
    d.add_argument("--lon", type=float, required=True)
    d.add_argument("--dias", required=True, help="AAAA-MM-DD separados por vírgulas")
    a = ap.parse_args()
    if a.modo == "mensal":
        return mensal(a.inicio, a.fim, a.threads, a.limite_s)
    w = csv.writer(sys.stdout)
    w.writerow(["ponto", "data", "mm", "url"])
    w.writerows((p, dia, "" if mm is None else mm, u) for p, dia, mm, u in
                ler_dias_em_falta(a.ponto, a.lat, a.lon, [date.fromisoformat(x) for x in a.dias.split(",")]))
    return 0


if __name__ == "__main__":
    sys.exit(main())
