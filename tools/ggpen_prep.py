#!/usr/bin/env python3
"""
Camadas do GGPEN recortadas e simplificadas para a subscrição (Anexo A.4). Os originais ficam em DATA_DIR/GGPN, fora do git;
a API só lê as camadas processadas e nunca DATA_DIR/GGPN.

Entrada: DATA_DIR/GGPN (o nome com que a pasta veio) e Backend/dados/angola-provincias.geojson. Saída, em Backend/dados/:
  mascara_agricola.geojson   polígonos cultivados do ano mais recente, por província piloto (props: provincia, areaHa, ano)
  aptidao_milho.geojson      aptidão do milho recortada (props: classe)
  limites_piloto.geojson     as 3 províncias (Huíla e Icolo e Bengo: GGPEN; Cuanza-Sul: geoBoundaries, o GGPEN não o enviou)
  relevo_piloto.bin.gz       altitude média SRTM a 0,01° (lida por janela, com resolução reduzida)

  python tools/ggpen_prep.py
"""
from __future__ import annotations

import gzip
import json
import os
import sys
import time
from pathlib import Path

import numpy as np
from pyproj import Transformer
from shapely import make_valid, set_precision
from shapely.geometry import mapping, shape
from shapely.ops import transform, unary_union

RAIZ = Path(__file__).resolve().parent.parent
DADOS = Path(os.environ.get("DATA_DIR", RAIZ / "data"))
SAIDA = RAIZ / "Backend" / "dados"
TOLERANCIA_M, AREA_MIN_HA = 60.0, 2.0
SRTM = "https://deafrica-input-datasets.s3.af-south-1.amazonaws.com/srtm_dem/srtm_africa.tif"
PARA_WGS = Transformer.from_crs(32733, 4326, always_xy=True).transform
PARA_UTM = Transformer.from_crs(4326, 32733, always_xy=True).transform


def pasta_ggpen() -> Path:
    pasta = DADOS / "GGPN"
    return pasta if pasta.is_dir() else sys.exit(f"ERRO: não há {pasta}.")


def ler(caminho: Path) -> list[dict]:
    with caminho.open(encoding="utf-8") as f:
        d = json.load(f)
    crs = json.dumps(d.get("crs", {}))
    if "32733" not in crs and "geoBoundaries" not in json.dumps(d.get("atribuicao", "")) and "CRS84" not in crs:
        sys.exit(f"ERRO: {caminho.name}: sistema de coordenadas inesperado {crs}")
    return d["features"]


def escrever(nome: str, features: list[dict], **extra) -> None:
    destino = SAIDA / nome
    destino.write_text(json.dumps({"type": "FeatureCollection", **extra, "features": features}, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
    print(f"{nome}: {len(features)} features, {destino.stat().st_size // 1024} KB", flush=True)


def para_wgs(g):
    return make_valid(set_precision(transform(PARA_WGS, g), 1e-5))


def poligonos(g) -> list:
    if g.is_empty:
        return []
    if g.geom_type == "Polygon":
        return [g]
    return [p for x in getattr(g, "geoms", []) for p in poligonos(x)]


def feature(g, **props) -> dict:
    return {"type": "Feature", "properties": props, "geometry": mapping(g)}


def limites(ggpen: Path) -> dict:
    r = {}
    for prov, ficheiro in (("Huila", "Municipios_do_Huila.geojson"), ("IcoloEBengo", "Municipios_do_Icolo_e_Bengo.geojson")):
        r[prov] = unary_union([make_valid(shape(f["geometry"])) for f in ler(ggpen / "limites" / ficheiro)]).buffer(0)
    cs = next(f for f in ler(SAIDA / "angola-provincias.geojson") if f["properties"]["shapeISO"] == "AO-CUS")
    r["CuanzaSul"] = make_valid(transform(PARA_UTM, shape(cs["geometry"])))
    return r


def relevo(norte=-8.70, sul=-16.60, oeste=13.00, leste=17.00, passo=0.01) -> None:
    import rasterio
    from rasterio.enums import Resampling
    from rasterio.windows import from_bounds
    nl, nc = round((norte - sul) / passo), round((leste - oeste) / passo)
    with rasterio.open(f"/vsicurl/{SRTM}") as r:
        a = r.read(1, window=from_bounds(oeste, sul, leste, norte, r.transform), out_shape=(nl, nc), resampling=Resampling.average, masked=True)
    dados = np.where(np.ma.getmaskarray(a), -32768, np.round(a.filled(0))).astype("<i2")
    cab = dict(versao="srtm-africa-0.01", fonte="SRTM (Digital Earth Africa)", norte=norte, oeste=oeste, passo=passo, linhas=nl, colunas=nc,
               escala=1, falta=-32768)
    with (SAIDA / "relevo_piloto.bin.gz").open("wb") as f, gzip.GzipFile(fileobj=f, mode="wb", mtime=0) as z:
        z.write(json.dumps(cab, ensure_ascii=False).encode() + b"\n" + dados.tobytes())
    print(f"relevo_piloto.bin.gz: {nl} × {nc}, {dados[dados > -32768].min()} a {dados.max()} m", flush=True)


def main() -> int:
    t0, ggpen = time.monotonic(), pasta_ggpen()
    lim = limites(ggpen)
    escrever("limites_piloto.geojson", [feature(para_wgs(g.simplify(TOLERANCIA_M)), provincia=p, areaKm2=round(g.area / 1e6)) for p, g in lim.items()],
             fonte="GGPEN (Huíla, Icolo e Bengo); geoBoundaries gbOpen AGO ADM1, CC BY 4.0 (Cuanza-Sul)")

    # Icolo e Bengo (2024) está, na camada de 2018–2021, dentro das antigas Luanda e Bengo: conta o recorte, não o nome.
    areas = ler(next((ggpen / "areas_cultivadas").glob("*.geojson")))
    nomes = {"Huila": ("Huíla",), "CuanzaSul": ("Cuanza Sul",), "IcoloEBengo": ("Luanda", "Bengo")}
    ano = max(f["properties"]["Ano"] for f in areas)
    saida, so_provincia = [], []
    for prov, antigos in nomes.items():
        g = unary_union([make_valid(shape(f["geometry"])) for f in areas if f["properties"]["Ano"] == ano and f["properties"]["Nome_Prov"] in antigos])
        g = make_valid(g.intersection(lim[prov]))
        partes = [p for p in poligonos(make_valid(g.simplify(TOLERANCIA_M))) if p.area >= AREA_MIN_HA * 1e4]
        print(f"  {prov}: {g.area / 1e4:,.0f} ha originais, {sum(p.area for p in partes) / 1e4:,.0f} ha depois de simplificar", flush=True)
        if g.area > 0.95 * lim[prov].area:  # a camada traz a província inteira com um total de hectares, não os campos
            so_provincia.append(prov)
        saida += [feature(q, provincia=prov, areaHa=round(p.area / 1e4, 1), ano=ano) for p in partes for q in poligonos(para_wgs(p))]
    escrever("mascara_agricola.geojson", saida, fonte=f"GGPEN, áreas cultivadas {ano}", toleranciaM=TOLERANCIA_M, areaMinHa=AREA_MIN_HA, soProvincia=so_provincia)
    if so_provincia:
        print(f"AVISO: em {so_provincia} o polígono do GGPEN cobre a província inteira: a camada não distingue lavras do resto do território.", flush=True)

    piloto = unary_union(list(lim.values()))
    apt = []
    for f in ler(ggpen / "milho" / "Milho.geojson"):
        for p in poligonos(make_valid(make_valid(shape(f["geometry"])).intersection(piloto).simplify(TOLERANCIA_M))):
            apt += [feature(q, classe=f["properties"]["SUITABILIT"]) for q in poligonos(para_wgs(p))]
    escrever("aptidao_milho.geojson", apt, fonte="GGPEN, aptidão do milho")
    relevo()
    print(f"OK em {time.monotonic() - t0:.0f} s")
    return 0


if __name__ == "__main__":
    sys.exit(main())
