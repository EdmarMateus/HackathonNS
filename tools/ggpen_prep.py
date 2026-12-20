#!/usr/bin/env python3
"""
Camadas do GGPEN recortadas e simplificadas para a subscrição (Anexo A.4) e para o Sinal GGPN (A.5). Os originais ficam em
DATA_DIR/GGPN; a API só lê as camadas processadas de Backend/dados e nunca DATA_DIR/GGPN. Classes e regras: docs/DADOS_GGPN.md.

Entrada: DATA_DIR/GGPN (aptidao_culturas, limites, agroclima, ndvi) e Backend/dados/angola-provincias.geojson. Saída, em Backend/dados/:
  limites_piloto.geojson     as 3 províncias (Huíla e Icolo e Bengo: GGPEN; Cuanza-Sul: geoBoundaries, o GGPEN não o enviou)
  aptidao_<cultura>.geojson  aptidão do solo por cultura (props: classe, apto) e a % de solo apto por província
  agroclima_ggpn.json        SPI-3, % da chuva normal e NDVI do mês, em grelha
  ndvi_huila.bin.gz          mediana do NDVI anual em células de 16 × 16 pixels (cerca de 160 m)
  ndvi_zonas.json            NDVI por município e por zona apta de cada cultura
  camadas_ggpn.json          inventário das camadas: ficheiros, SHA-256, versão e cobertura (inclui os rios, que nenhum cálculo usa)
  relevo_piloto.bin.gz       altitude média SRTM a 0,01° (lida por janela, com resolução reduzida; precisa de rede)

  python tools/ggpen_prep.py                       # tudo
  python tools/ggpen_prep.py aptidao agroclima     # só estas partes (limites, aptidao, agroclima, ndvi, relevo, manifesto)
A imagem Docker corre "limites aptidao agroclima manifesto". O ndvi (originais de 3,3 GB) e o relevo (precisa de rede) correm-se
localmente e os resultados, pequenos, ficam no Git.
  python tools/ggpen_prep.py aptidao --origem Feijao=/caminho/Feijoeiro.geojson
"""
from __future__ import annotations

import argparse
import gzip
import hashlib
import json
import os
import re
import struct
import sys
import time
import unicodedata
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
# Culturas do piloto: nome na API e ficheiro em aptidao_culturas/.
CULTURAS = {"Milho": "Milho.geojson", "Feijao": "Feijoeiro.geojson", "BatataDoce": "Batata-doce.geojson"}
NOMES = {"Milho": "Milho", "Feijao": "Feijão", "BatataDoce": "Batata-doce"}
BLOCO_NDVI, MAX_KB = 16, 5 * 1024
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


def normalizar(classe: str | None) -> str:
    """As camadas não escrevem as classes da mesma maneira ("Muito Boa", "Muito boa"): compara-se sem maiúsculas nem acentos."""
    sem = unicodedata.normalize("NFD", classe or "")
    return " ".join("".join(c for c in sem if not unicodedata.combining(c)).lower().split())


def classes_aptas(classes) -> set[str]:
    """"Boa" e "Muito boa" são aptas. Uma camada que não as tem (feijão) usa a sua melhor classe: "Satisfatório"."""
    c = {normalizar(x) for x in classes}
    return c & {"boa", "muito boa"} or c & {"satisfatorio"}


def mediana_blocos(a: np.ndarray, n: int) -> np.ndarray:
    """Mediana em blocos de n × n pixels; os que não têm nenhum pixel com dados ficam NaN."""
    nl, nc = -(-a.shape[0] // n), -(-a.shape[1] // n)
    cheio = np.full((nl * n, nc * n), np.nan, dtype="f4")
    cheio[:a.shape[0], :a.shape[1]] = a
    b = cheio.reshape(nl, n, nc, n).swapaxes(1, 2).reshape(nl, nc, n * n)
    r = np.full((nl, nc), np.nan, dtype="f4")
    tem = ~np.isnan(b).all(axis=2)
    r[tem] = np.nanmedian(b[tem], axis=1) if tem.any() else r[tem]
    return r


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


def ler_limites() -> dict:
    """Os limites já gerados, em UTM (evita repetir a união dos municípios quando só se corre uma parte)."""
    with (SAIDA / "limites_piloto.geojson").open(encoding="utf-8") as f:
        return {x["properties"]["provincia"]: make_valid(transform(PARA_UTM, shape(x["geometry"]))) for x in json.load(f)["features"]}


def aptidao(ggpen: Path, lim: dict, origens: dict[str, str]) -> None:
    piloto = unary_union(list(lim.values()))
    for cultura, ficheiro in CULTURAS.items():
        origem = Path(origens.get(cultura, ggpen / "aptidao_culturas" / ficheiro))
        if not origem.is_file():
            sys.exit(f"ERRO: falta a camada de aptidão {origem}.")
        camada = ler(origem)
        aptas = classes_aptas(f["properties"].get("SUITABILIT") for f in camada)
        if not aptas:
            sys.exit(f"ERRO: {origem.name} não tem nenhuma classe de aptidão conhecida no campo SUITABILIT.")
        saida, area = [], dict.fromkeys(lim, 0.0)
        for f in camada:
            classe = normalizar(f["properties"].get("SUITABILIT"))
            g = make_valid(make_valid(shape(f["geometry"])).intersection(piloto))
            if classe in aptas:
                for p, l in lim.items():
                    area[p] += g.intersection(l).area
            for p in poligonos(make_valid(g.simplify(TOLERANCIA_M))):
                if p.area >= AREA_MIN_HA * 1e4:
                    saida += [feature(q, classe=classe.capitalize(), apto=classe in aptas) for q in poligonos(para_wgs(p))]
        escrever(f"aptidao_{cultura.lower()}.geojson", saida, fonte=f"GGPEN, {origem.name}", cultura=cultura, classesAptas=sorted(aptas),
                 toleranciaM=TOLERANCIA_M, pctAptaPorProvincia={p: round(100 * area[p] / l.area, 1) for p, l in lim.items()})


def agroclima(ggpen: Path) -> None:
    """Uma entrada por raster <indicador>_<ano>_<mês>_<província>.tif. Acrescentar um mês é só pôr o ficheiro na pasta e voltar a correr."""
    import rasterio
    nomes = {"SPI3": "Spi3", "Chuva_pct_normal_SPI3": "PctNormal", "NDVI": "Ndvi"}
    camadas = []
    for f in sorted((ggpen / "agroclima").glob("*.tif")):
        m = re.fullmatch(r"(.+)_(\d{4})_(\d{2})_(.+)", f.stem)
        if not m or m[1] not in nomes:
            print(f"  {f.name}: não é usado")
            continue
        with rasterio.open(f) as r:
            a, passo, t = r.read(1).astype("f4"), r.res[0], r.transform
        if passo < 0.01:  # o NDVI mensal vem a 250 m; aqui basta a zona
            a, passo = mediana_blocos(a, 8), passo * 8
        camadas.append(dict(indicador=nomes[m[1]], provincia={"Huila": "Huila", "Icolo_e_Bengo": "IcoloEBengo"}[m[4]], ano=int(m[2]), mes=int(m[3]),
                            norte=t.f, oeste=t.c, passo=passo, linhas=a.shape[0], colunas=a.shape[1],
                            valores=[None if np.isnan(v) else round(float(v), 2) for v in a.ravel()]))
        print(f"  {f.name}: {a.shape[0]} × {a.shape[1]}, {int((~np.isnan(a)).sum())} células com dados")
    destino = SAIDA / "agroclima_ggpn.json"
    destino.write_text(json.dumps({"fonte": "GGPEN, agroclima", "camadas": camadas}, separators=(",", ":")), encoding="utf-8")
    print(f"{destino.name}: {len(camadas)} camadas, {destino.stat().st_size // 1024} KB", flush=True)


def ndvi(ggpen: Path) -> None:
    """Lê um mosaico de cada vez, às faixas: nunca há mais do que uma faixa em memória."""
    import rasterio
    from rasterio.features import rasterize
    from rasterio.transform import from_origin
    from rasterio.windows import Window
    tiles = sorted((ggpen / "ndvi").glob("NDVI_Anual_*_Huila-*.tif"))
    if not tiles:
        sys.exit(f"ERRO: não há NDVI em {ggpen / 'ndvi'}.")
    ano = int(tiles[0].name.split("_")[2])
    partes = []
    for t in tiles:
        linha0, coluna0 = (int(x) for x in t.stem.split("-")[1:])
        with rasterio.open(t) as r:
            passo_px = r.res[0]
            if (linha0, coluna0) == (0, 0):
                oeste, norte = r.transform.c, r.transform.f
            faixa = 512
            blocos = np.vstack([mediana_blocos(r.read(1, window=Window(0, y, r.width, min(faixa, r.height - y))), BLOCO_NDVI) for y in range(0, r.height, faixa)])
        partes.append((linha0 // BLOCO_NDVI, coluna0 // BLOCO_NDVI, blocos))
        print(f"  {t.name}: {blocos.shape[0]} × {blocos.shape[1]} células", flush=True)
    grelha = np.full((max(y + b.shape[0] for y, _, b in partes), max(x + b.shape[1] for _, x, b in partes)), np.nan, dtype="f4")
    for y, x, b in partes:
        grelha[y:y + b.shape[0], x:x + b.shape[1]] = b
    passo = passo_px * BLOCO_NDVI

    dados = np.where(np.isnan(grelha), -32768, np.round(np.nan_to_num(grelha) / 0.02)).astype("<i2")
    cab = dict(versao=f"ggpen-ndvi-anual-{ano}", fonte="GGPEN, NDVI anual (Sentinel-2, mediana)", norte=norte, oeste=oeste, passo=passo, linhas=grelha.shape[0],
               colunas=grelha.shape[1], escala=0.02, falta=-32768, anoInicio=ano, anoFim=ano)
    destino = SAIDA / "ndvi_huila.bin.gz"
    with destino.open("wb") as f, gzip.GzipFile(fileobj=f, mode="wb", mtime=0) as z:
        z.write(json.dumps(cab, ensure_ascii=False).encode() + b"\n" + dados.tobytes())
    kb = destino.stat().st_size // 1024
    print(f"{destino.name}: {grelha.shape[0]} × {grelha.shape[1]}, {kb} KB{' (ACIMA DE 5 MB)' if kb > MAX_KB else ''}", flush=True)

    # Estatísticas por zona, sobre as mesmas células que a API consulta.
    tr = from_origin(oeste, norte, passo, passo)
    def mascara(geoms):
        return rasterize([(g, 1) for g in geoms], out_shape=grelha.shape, transform=tr, dtype="uint8").astype(bool) if geoms else np.zeros(grelha.shape, bool)
    def resumo(m):
        v = grelha[m & ~np.isnan(grelha)]
        return None if v.size == 0 else dict(celulas=int(v.size), p10=round(float(np.percentile(v, 10)), 3), mediana=round(float(np.median(v)), 3), p90=round(float(np.percentile(v, 90)), 3))
    aptas = {}
    for cultura in CULTURAS:
        with (SAIDA / f"aptidao_{cultura.lower()}.geojson").open(encoding="utf-8") as f:
            aptas[cultura] = mascara([shape(x["geometry"]) for x in json.load(f)["features"] if x["properties"]["apto"]])
    zonas = []
    for f in sorted(ler(ggpen / "limites" / "Municipios_do_Huila.geojson"), key=lambda x: x["properties"]["AUMU_INAP"]):
        m = mascara([transform(PARA_WGS, make_valid(shape(f["geometry"])))])
        zonas.append(dict(provincia="Huila", municipio=f["properties"]["AUMU_INAP"], todo=resumo(m), zonaApta={c: resumo(m & a) for c, a in aptas.items()}))
    (SAIDA / "ndvi_zonas.json").write_text(json.dumps(dict(fonte=cab["fonte"], ano=ano, zonas=zonas), ensure_ascii=False, indent=1), encoding="utf-8")
    print(f"ndvi_zonas.json: {len(zonas)} municípios", flush=True)


def linhas_shp(caminho: Path) -> list[list[list[tuple[float, float]]]]:
    """Polilinhas de um shapefile (tipos 3, 13 e 23): por registo, as partes com os seus pontos (x, y)."""
    b, i, r = caminho.read_bytes(), 100, []
    while i + 8 <= len(b):
        _, palavras = struct.unpack(">ii", b[i:i + 8])
        c = b[i + 8:i + 8 + palavras * 2]
        i += 8 + palavras * 2
        if struct.unpack("<i", c[:4])[0] not in (3, 13, 23):
            continue
        np_, nt = struct.unpack("<ii", c[36:44])
        ini = [*struct.unpack(f"<{np_}i", c[44:44 + 4 * np_]), nt]
        xy = np.frombuffer(c, "<f8", 2 * nt, 44 + 4 * np_).reshape(nt, 2)
        r.append([[(float(x), float(y)) for x, y in xy[a:z]] for a, z in zip(ini, ini[1:])])
    return r


def manifesto(ggpen: Path) -> None:
    """Inventário das camadas para o ecrã "Fontes de dados". A versão sai dos próprios ficheiros: muda só quando eles mudam."""
    from pyproj import CRS, Geod
    camadas = []

    def junta(codigo, nome, uso, ficheiros, cobertura, nota=None):
        fs = [dict(nome=f.name, sha256=hashlib.sha256(f.read_bytes()).hexdigest()) for f in ficheiros]
        versao = hashlib.sha256("".join(f"{f['nome']}:{f['sha256']}\n" for f in fs).encode()).hexdigest()[:12]
        camadas.append(dict(codigo=codigo, nome=nome, uso=uso, versao=versao, ficheiros=fs, cobertura=cobertura, nota=nota))

    def zona(provincia, valor, unidade):
        return dict(provincia=provincia, valor=valor, unidade=unidade)

    for cultura, ficheiro in CULTURAS.items():
        d = json.loads((SAIDA / f"aptidao_{cultura.lower()}.geojson").read_text(encoding="utf-8"))
        junta(f"APTIDAO_{cultura.upper()}", f"Aptidão do solo: {NOMES[cultura]}", "Decide se a cultura se vende na província e na parcela (A.4).",
              [ggpen / "aptidao_culturas" / ficheiro], [zona(p, v, "% de solo apto") for p, v in d["pctAptaPorProvincia"].items()],
              "Classes aptas: " + ", ".join(d["classesAptas"]) + ".")
    municipios = {"Huila": "Municipios_do_Huila.geojson", "IcoloEBengo": "Municipios_do_Icolo_e_Bengo.geojson"}
    junta("MUNICIPIOS", "Limites dos municípios", "Dão o limite das províncias no mapa e a zona das estatísticas de NDVI.",
          [ggpen / "limites" / f for f in municipios.values()], [zona(p, len(ler(ggpen / "limites" / f)), "municípios") for p, f in municipios.items()],
          "O GGPN não enviou o Cuanza-Sul: o limite dessa província vem do geoBoundaries.")
    rios = {"Huila": "Huila", "IcoloEBengo": "Icolo_e_Bengo"}
    cobertura, ficheiros, geod = [], [], Geod(ellps="WGS84")
    for p, sufixo in rios.items():
        f = ggpen / "hidrografia" / f"Rede_hidrografica_HydroSHEDS_{sufixo}.shp"
        ficheiros.append(f)
        graus = CRS.from_wkt(f.with_suffix(".prj").read_text()).is_geographic
        partes = [x for registo in linhas_shp(f) for x in registo]
        metros = sum(geod.line_length(*zip(*x)) if graus else float(np.hypot(*np.diff(np.array(x), axis=0).T).sum()) for x in partes)
        cobertura.append(zona(p, round(metros / 1000), "km de rios"))
    junta("RIOS", "Rede hidrográfica (HydroSHEDS)", "Contexto do terreno. Nenhum cálculo a usa.", ficheiros, cobertura, "Sem dados do Cuanza-Sul.")

    agro = json.loads((SAIDA / "agroclima_ggpn.json").read_text(encoding="utf-8"))["camadas"]
    for indicador, prefixo, nome in (("Spi3", "SPI3", "SPI-3"), ("PctNormal", "Chuva_pct_normal_SPI3", "Chuva de 3 meses em % da normal"), ("Ndvi", "NDVI", "NDVI do mês")):
        ls = [c for c in agro if c["indicador"] == indicador]
        if not ls:
            continue
        meses = ", ".join(sorted({f"{c['mes']:02d}/{c['ano']}" for c in ls}))
        junta(indicador.upper(), f"{nome} ({meses})", "Confirma ou não o evento medido pelo INAMET (A.5). Nunca altera o valor.",
              sorted((ggpen / "agroclima").glob(f"{prefixo}_[0-9]*.tif")),
              [zona(c["provincia"], sum(v is not None for v in c["valores"]), "células com dados") for c in ls])
    z = json.loads((SAIDA / "ndvi_zonas.json").read_text(encoding="utf-8"))
    junta("NDVI_ANUAL", f"Estatísticas do NDVI anual ({z['ano']})", "Recusa terreno sem vegetação: construído, água ou solo nu (A.4).",
          [SAIDA / "ndvi_zonas.json", SAIDA / "ndvi_huila.bin.gz"],
          [zona("Huila", sum(x["todo"] is not None for x in z["zonas"]), "municípios com NDVI")],
          "Calculadas fora do servidor a partir dos mosaicos de 10 m; a versão é a destes ficheiros e não a dos originais.")
    destino = SAIDA / "camadas_ggpn.json"
    destino.write_text(json.dumps({"fonte": "GGPN", "camadas": camadas}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(f"{destino.name}: {len(camadas)} camadas", flush=True)


PARTES = ("limites", "aptidao", "agroclima", "ndvi", "relevo", "manifesto")


def main() -> int:
    ap = argparse.ArgumentParser(description="Prepara as camadas do GGPEN para Backend/dados.")
    ap.add_argument("partes", nargs="*", help=f"partes a gerar ({', '.join(PARTES)}); sem nada, todas")
    ap.add_argument("--origem", action="append", default=[], metavar="CULTURA=FICHEIRO", help="outro ficheiro de aptidão para uma cultura")
    a = ap.parse_args()
    if desconhecidas := set(a.partes) - set(PARTES):
        ap.error(f"partes desconhecidas: {', '.join(sorted(desconhecidas))}")
    origens = dict(o.split("=", 1) for o in a.origem)
    if desconhecidas := set(origens) - set(CULTURAS):
        ap.error(f"culturas desconhecidas em --origem: {', '.join(sorted(desconhecidas))}")
    partes = a.partes or PARTES
    t0, ggpen = time.monotonic(), pasta_ggpen()
    if "limites" in partes:
        lim = limites(ggpen)
        escrever("limites_piloto.geojson", [feature(para_wgs(g.simplify(TOLERANCIA_M)), provincia=p, areaKm2=round(g.area / 1e6)) for p, g in lim.items()],
                 fonte="GGPEN (Huíla, Icolo e Bengo); geoBoundaries gbOpen AGO ADM1, CC BY 4.0 (Cuanza-Sul)")
    if "aptidao" in partes:
        aptidao(ggpen, ler_limites(), origens)
    if "agroclima" in partes:
        agroclima(ggpen)
    if "ndvi" in partes:
        ndvi(ggpen)
    if "relevo" in partes:
        relevo()
    if "manifesto" in partes:
        manifesto(ggpen)
    print(f"OK em {time.monotonic() - t0:.0f} s")
    return 0


if __name__ == "__main__":
    sys.exit(main())
