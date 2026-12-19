#!/usr/bin/env python3
"""
CHIRPS v2.0 mensal de todas as células de 0,05° das 3 províncias piloto (Anexo A.1: referência quando não há estação a < 20 km).

Lê de cada COG mensal só a janela das 3 províncias (cerca de 160 × 80 píxeis), nunca o raster inteiro, e grava um ficheiro compacto que a
API lê em execução: Backend/dados/chirps_mensal_celulas.bin.gz = 1 linha JSON (cabeçalho) + int16 little-endian [mês][linha][coluna],
em décimas de mm; -1 = em falta (nunca zero).

  python tools/chirps_celulas.py            (cerca de 4 minutos; desiste aos --limite-s e não grava nada)
"""
from __future__ import annotations

import argparse
import gzip
import hashlib
import json
import os
import sys
import time
from concurrent.futures import ThreadPoolExecutor, as_completed
from pathlib import Path

import numpy as np

from chirps_cog import MAX_FALTA_PCT, VERSAO_MENSAL, url_mensal

# Limites (graus) da janela: Huíla, Cuanza-Sul e Icolo e Bengo com folga. Múltiplos de 0,05°.
NORTE, SUL, OESTE, LESTE, PASSO = -8.70, -16.60, 13.00, 17.00, 0.05
FALTA = -1
DESTINO = Path(__file__).resolve().parent.parent / "Backend" / "dados" / "chirps_mensal_celulas.bin.gz"


def ler_janela(url: str, abrir=None) -> np.ndarray:
    import rasterio
    from rasterio.windows import Window
    nl, nc = round((NORTE - SUL) / PASSO), round((LESTE - OESTE) / PASSO)
    with (abrir or rasterio.open)(f"/vsicurl/{url}") as r:
        linha, coluna = r.index(OESTE + PASSO / 2, NORTE - PASSO / 2)
        a = r.read(1, window=Window(coluna, linha, nc, nl)).astype("float64")
        if a.shape != (nl, nc):
            raise ValueError(f"janela {a.shape}, esperava {(nl, nc)}")
        mau = (a < 0) | ~np.isfinite(a) | (a == (r.nodata if r.nodata is not None else -9999))
    return np.where(mau, FALTA, np.round(np.where(mau, 0, a) * 10)).astype("<i2")


def gravar(dados: np.ndarray, inicio: int, fim: int, ausentes: list[str], destino: Path) -> str:
    bruto = dados.astype("<i2").tobytes()
    versao = f"{VERSAO_MENSAL}-{inicio}-{fim}-{hashlib.sha256(bruto).hexdigest()[:12]}"
    cab = dict(versao=versao, fonte="CHIRPS v2.0 (CHC/UCSB), COG da Digital Earth Africa", norte=NORTE, oeste=OESTE, passo=PASSO,
               linhas=dados.shape[1], colunas=dados.shape[2], anoInicio=inicio, anoFim=fim, escala=0.1, falta=FALTA, mesesEmFalta=ausentes)
    with destino.open("wb") as f, gzip.GzipFile(fileobj=f, mode="wb", mtime=0) as z:
        z.write(json.dumps(cab, ensure_ascii=False).encode() + b"\n" + bruto)
    return versao


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--inicio", type=int, default=1991)
    ap.add_argument("--fim", type=int, default=2025)
    ap.add_argument("--threads", type=int, default=16)
    ap.add_argument("--limite-s", type=int, default=570)
    a = ap.parse_args()
    meses = [(y, m) for y in range(a.inicio, a.fim + 1) for m in range(1, 13)]
    nl, nc = round((NORTE - SUL) / PASSO), round((LESTE - OESTE) / PASSO)
    dados = np.full((len(meses), nl, nc), FALTA, dtype="<i2")
    t0, falhas, ausentes = time.monotonic(), [], []
    ex = ThreadPoolExecutor(a.threads)
    tarefas = {ex.submit(ler_janela, url_mensal(y, m)): i for i, (y, m) in enumerate(meses)}
    print(f"{len(meses)} ficheiros, janela {nl} × {nc}", flush=True)
    try:
        for n, t in enumerate(as_completed(tarefas, timeout=a.limite_s), 1):
            y, m = meses[tarefas[t]]
            try:
                dados[tarefas[t]] = t.result()
            except Exception as e:
                (ausentes if "404" in str(e) else falhas).append(f"{y}-{m:02d}" if "404" in str(e) else f"{y}-{m:02d}: {str(e)[:120]}")
            if n % 50 == 0 or n == len(meses):
                print(f"{n}/{len(meses)}, {len(falhas)} falhas, {len(ausentes)} inexistentes, {time.monotonic() - t0:.0f} s", flush=True)
    except TimeoutError:
        falhas.append(f"limite de {a.limite_s} s")
    if falhas or len(ausentes) * 100 > MAX_FALTA_PCT * len(meses):
        print(f"INDISPONIVEL: {falhas[:3]}; {len(ausentes)} meses inexistentes. Nada gravado.", file=sys.stderr, flush=True)
        os._exit(1)
    print(f"OK: {DESTINO} versão {gravar(dados, a.inicio, a.fim, sorted(ausentes), DESTINO)}, em falta: {sorted(ausentes)}, "
          f"{time.monotonic() - t0:.0f} s, {DESTINO.stat().st_size // 1024} KB", flush=True)
    return 0


if __name__ == "__main__":
    sys.exit(main())
