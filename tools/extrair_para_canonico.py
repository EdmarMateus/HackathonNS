#!/usr/bin/env python3
"""
extrair_para_canonico.py: converte formatos que o backend .NET não lê (xlsx, NetCDF, GeoTIFF) para o formato
canónico observacao_v1 (CSV), que se envia com POST /api/v1/lotes e um mapeamento de formato "Canonico".

O script não interpreta nada por conta própria: unidade, códigos de falta, pontos, fuso e folha/variável/banda
vêm todos de um ficheiro de configuração JSON (ver extrair_para_canonico.exemplo.json). Nunca corrige valores em
silêncio: falta fica vazia (nunca zero), negativos e unidades desconhecidas param a extracção com uma mensagem.

Formato de saída (lido por ImportadorFicheiroAdapter): cabeçalho com as 13 colunas do contrato na 1.ª linha,
linhas "#" com a origem (ficheiro, sha256, configuração) e depois uma linha por local e dia.
  fonte,versaoConjunto,localTipo,localCodigo,latitude,longitude,altitude,inicio,fim,granularidade,milimetros,qualidade,hashBruto
Datas em UTC, 00:00Z, com o fim excluído (dia D → inicio D T00:00:00Z, fim D+1 T00:00:00Z).

Uso:
  python3 extrair_para_canonico.py --config entrega.json --entrada chuva.xlsx --saida chuva_canonico.csv
  python3 extrair_para_canonico.py --config entrega.json --entrada precip.nc --saida precip_canonico.csv
  python3 extrair_para_canonico.py --config entrega.json --entrada chirps_2026-11-01.tif --data 2026-11-01 --saida ...

Dependências só para o formato usado (não são precisas para os testes): openpyxl (xlsx), netCDF4 (NetCDF),
rasterio (GeoTIFF). Ver tools/requirements.txt.
"""
from __future__ import annotations

import argparse
import csv
import hashlib
import io
import json
import math
import sys
from dataclasses import dataclass
from datetime import date, datetime, timedelta
from decimal import ROUND_HALF_UP, Decimal, InvalidOperation
from pathlib import Path
from typing import Iterable

COLUNAS = ["fonte", "versaoConjunto", "localTipo", "localCodigo", "latitude", "longitude", "altitude",
           "inicio", "fim", "granularidade", "milimetros", "qualidade", "hashBruto"]

# Factores para mm. Só unidades por dia: um acumulado desde as 00h exige desacumulação e passa pelo mapeamento .NET.
FACTORES_MM = {"mm": Decimal("1"), "polegadas": Decimal("25.4"), "m": Decimal("1000"), "cm": Decimal("10")}
QUALIDADES = {"Actualizado", "Preliminar", "Atrasado"}
CASAS_MM = 4  # como o backend guarda (MmGuardado); o arredondamento a 1 casa só se aplica no fim dos cálculos


class ErroExtracao(Exception):
    def __init__(self, codigo: str, mensagem: str):
        super().__init__(f"{codigo}: {mensagem}")
        self.codigo = codigo


@dataclass(frozen=True)
class Ponto:
    codigo: str
    tipo: str
    latitude: float
    longitude: float
    altitude: float | None = None


@dataclass(frozen=True)
class Linha:
    local: Ponto
    dia: date
    mm: Decimal | None


@dataclass(frozen=True)
class Config:
    fonte: str
    versao_conjunto: str
    qualidade: str
    unidade: str
    codigos_falta: tuple[str, ...]
    pontos: tuple[Ponto, ...]
    xlsx: dict
    netcdf: dict
    geotiff: dict

    @property
    def por_codigo(self) -> dict[str, Ponto]:
        return {p.codigo.upper(): p for p in self.pontos}


# ------------------------------------------------------------ funções puras ----

def ler_config(texto: str) -> Config:
    """Lê e valida a configuração. Erros com códigos estáveis (CONFIG_INVALIDA)."""
    try:
        c = json.loads(texto)
    except json.JSONDecodeError as e:
        raise ErroExtracao("CONFIG_INVALIDA", f"JSON inválido: {e}") from e
    erros = []
    for campo in ("fonte", "versaoConjunto", "unidade"):
        if not str(c.get(campo) or "").strip():
            erros.append(f"falta '{campo}'")
    unidade = str(c.get("unidade") or "").strip().lower()
    if unidade and unidade not in FACTORES_MM:
        erros.append(f"unidade '{unidade}' desconhecida (aceites: {', '.join(FACTORES_MM)}; acumulados desde as 00h passam pelo mapeamento .NET)")
    qualidade = c.get("qualidade", "Preliminar")
    if qualidade not in QUALIDADES:
        erros.append(f"qualidade '{qualidade}' inválida ({', '.join(sorted(QUALIDADES))})")
    pontos = []
    for i, p in enumerate(c.get("pontos") or []):
        try:
            lat, lon = float(p["latitude"]), float(p["longitude"])
        except (KeyError, TypeError, ValueError):
            erros.append(f"pontos[{i}]: latitude e longitude numéricas obrigatórias")
            continue
        if not (-90 <= lat <= 90 and -180 <= lon <= 180):
            erros.append(f"pontos[{i}]: coordenadas fora do intervalo")
        tipo = p.get("tipo", "Estacao")
        if tipo not in ("Estacao", "Celula"):
            erros.append(f"pontos[{i}]: tipo '{tipo}' inválido (Estacao ou Celula)")
        if not str(p.get("codigo") or "").strip():
            erros.append(f"pontos[{i}]: falta 'codigo'")
        alt = p.get("altitude")
        pontos.append(Ponto(str(p.get("codigo", "")).strip(), tipo, lat, lon, None if alt is None else float(alt)))
    if not pontos:
        erros.append("'pontos' vazio: indique os locais (código e coordenadas)")
    if erros:
        raise ErroExtracao("CONFIG_INVALIDA", "; ".join(erros))
    return Config(
        fonte=str(c["fonte"]).strip(), versao_conjunto=str(c["versaoConjunto"]).strip(), qualidade=qualidade, unidade=unidade,
        codigos_falta=tuple(str(x).strip() for x in c.get("codigosEmFalta", [])),
        pontos=tuple(pontos), xlsx=c.get("xlsx") or {}, netcdf=c.get("netcdf") or {}, geotiff=c.get("geotiff") or {})


def converter_valor(bruto: object, unidade: str, codigos_falta: Iterable[str]) -> Decimal | None:
    """
    Valor bruto → mm. Vazio, None, NaN e os códigos de falta → None (falta, nunca zero).
    Negativo que não seja código de falta → erro (nunca se corrige em silêncio).
    """
    if bruto is None:
        return None
    if isinstance(bruto, float) and math.isnan(bruto):
        return None
    texto = str(bruto).strip()
    codigos = {c.strip() for c in codigos_falta}
    if texto == "" or texto in codigos:
        return None
    try:
        v = Decimal(texto.replace(",", ".")) if not isinstance(bruto, (int, float, Decimal)) else Decimal(str(bruto))
    except InvalidOperation as e:
        raise ErroExtracao("VALOR_ILEGIVEL", f"'{texto}' não é número nem código de falta {sorted(codigos)}") from e
    for c in codigos:  # -9999 e -9999.0 são o mesmo código
        try:
            if Decimal(c.replace(",", ".")) == v:
                return None
        except InvalidOperation:
            pass
    if v < 0:
        raise ErroExtracao("VALOR_NEGATIVO", f"{texto}: negativo e não é código de falta. Acrescente-o a codigosEmFalta se for.")
    return (v * FACTORES_MM[unidade]).quantize(Decimal(1).scaleb(-CASAS_MM), rounding=ROUND_HALF_UP).normalize()


def ler_data(valor: object, formato: str | None) -> date:
    if isinstance(valor, datetime):
        return valor.date()
    if isinstance(valor, date):
        return valor
    texto = str(valor).strip()
    try:
        return datetime.strptime(texto, formato).date() if formato else date.fromisoformat(texto[:10])
    except ValueError as e:
        raise ErroExtracao("DATA_ILEGIVEL", f"'{texto}' não corresponde ao formato {formato or 'AAAA-MM-DD'}") from e


def indice_mais_proximo(valores: list[float], alvo: float) -> int:
    """Índice do valor mais próximo (eixos de latitude/longitude de uma grelha, crescentes ou decrescentes)."""
    if not valores:
        raise ErroExtracao("EIXO_VAZIO", "eixo sem valores")
    return min(range(len(valores)), key=lambda i: abs(valores[i] - alvo))


def linhas_de_tabela(cabecalho: list[str], registos: Iterable[list[object]], cfg: Config) -> list[Linha]:
    """Tabela longa (estação, data, valor), já lida (de xlsx ou outro). Estação fora de 'pontos' → erro."""
    x = cfg.xlsx
    nomes = [str(c).strip() for c in cabecalho]
    def coluna(chave: str) -> int:
        nome = x.get(chave)
        if not nome or nome not in nomes:
            raise ErroExtracao("COLUNA_INEXISTENTE", f"xlsx.{chave} = '{nome}' não está no cabeçalho {nomes}")
        return nomes.index(nome)
    ie, idt, iv = coluna("colunaEstacao"), coluna("colunaData"), coluna("colunaValor")
    pontos = cfg.por_codigo
    mapa = {str(k).upper(): str(v).upper() for k, v in (x.get("estacoes") or {}).items()}
    saida, vistos = [], {}
    for n, r in enumerate(registos, start=2):
        if all(c is None or str(c).strip() == "" for c in r):
            continue
        est = str(r[ie]).strip().upper()
        ponto = pontos.get(mapa.get(est, est))
        if ponto is None:
            raise ErroExtracao("ESTACAO_EM_FALTA", f"linha {n}: estação '{est}' sem ponto na configuração (pontos ou xlsx.estacoes)")
        dia = ler_data(r[idt], x.get("formatoData"))
        mm = converter_valor(r[iv], cfg.unidade, cfg.codigos_falta)
        chave = (ponto.codigo, dia)
        if chave in vistos:
            if vistos[chave] != mm:
                raise ErroExtracao("DIA_REPETIDO_COM_VALOR_DIFERENTE", f"linha {n}: {ponto.codigo} {dia} já tinha {vistos[chave]}, agora {mm}")
            continue
        vistos[chave] = mm
        saida.append(Linha(ponto, dia, mm))
    return saida


def escrever_canonico(linhas: list[Linha], cfg: Config, hash_bruto: str, comentarios: list[str]) -> bytes:
    """CSV observacao_v1: UTF-8 sem BOM, LF, separador ",", ordenado por local e dia."""
    buf = io.StringIO()
    buf.write(",".join(COLUNAS) + "\n")
    for c in comentarios:
        buf.write("# " + c.replace("\n", " ") + "\n")
    w = csv.writer(buf, lineterminator="\n")
    for l in sorted(linhas, key=lambda l: (l.local.codigo, l.dia)):
        mm = "" if l.mm is None else format(l.mm, "f")
        w.writerow([cfg.fonte, cfg.versao_conjunto, l.local.tipo, l.local.codigo, repr(l.local.latitude), repr(l.local.longitude),
                    "" if l.local.altitude is None else repr(l.local.altitude),
                    f"{l.dia.isoformat()}T00:00:00Z", f"{(l.dia + timedelta(days=1)).isoformat()}T00:00:00Z", "Diaria",
                    mm, "EmFalta" if l.mm is None else cfg.qualidade, hash_bruto])
    return buf.getvalue().encode("utf-8")


# ------------------------------------------------------------------ leitores ----

def ler_xlsx(caminho: Path, cfg: Config) -> list[Linha]:
    try:
        import openpyxl  # noqa: PLC0415 (só quando é preciso)
    except ImportError as e:
        raise ErroExtracao("DEPENDENCIA_EM_FALTA", "pip install openpyxl (ver tools/requirements.txt)") from e
    livro = openpyxl.load_workbook(caminho, read_only=True, data_only=True)
    folha = livro[cfg.xlsx["folha"]] if cfg.xlsx.get("folha") else livro.worksheets[0]
    linhas = list(folha.iter_rows(values_only=True))
    cab = int(cfg.xlsx.get("linhaCabecalho", 1)) - 1
    if cab >= len(linhas):
        raise ErroExtracao("CABECALHO_EM_FALTA", f"a folha tem {len(linhas)} linhas")
    return linhas_de_tabela([str(c or "") for c in linhas[cab]], [list(r) for r in linhas[cab + 1:]], cfg)


def ler_netcdf(caminho: Path, cfg: Config) -> list[Linha]:
    """Grelha diária (tempo, lat, lon): o valor de cada ponto é o da célula mais próxima (sem interpolação)."""
    try:
        import netCDF4  # noqa: PLC0415
    except ImportError as e:
        raise ErroExtracao("DEPENDENCIA_EM_FALTA", "pip install netCDF4 (ver tools/requirements.txt)") from e
    n = cfg.netcdf
    with netCDF4.Dataset(caminho) as ds:
        var = ds.variables[n.get("variavel", "precip")]
        unidades_ficheiro = str(getattr(var, "units", "")).strip()
        if n.get("unidadesEsperadas") and unidades_ficheiro != n["unidadesEsperadas"]:
            raise ErroExtracao("UNIDADE_DIFERENTE", f"o ficheiro diz '{unidades_ficheiro}', a configuração espera '{n['unidadesEsperadas']}'")
        tempo = ds.variables[n.get("tempo", "time")]
        dias = [d.date() if hasattr(d, "date") else date(d.year, d.month, d.day)
                for d in netCDF4.num2date(tempo[:], tempo.units, getattr(tempo, "calendar", "standard"))]
        lats = [float(v) for v in ds.variables[n.get("lat", "lat")][:]]
        lons = [float(v) for v in ds.variables[n.get("lon", "lon")][:]]
        var.set_auto_mask(True)
        saida = []
        for p in cfg.pontos:
            i, j = indice_mais_proximo(lats, p.latitude), indice_mais_proximo(lons, p.longitude)
            serie = var[:, i, j]
            for k, dia in enumerate(dias):
                v = serie[k]
                bruto = None if getattr(v, "mask", False) is True else float(v)
                saida.append(Linha(p, dia, converter_valor(bruto, cfg.unidade, cfg.codigos_falta)))
    return saida


def ler_geotiff(caminho: Path, cfg: Config, dia: date) -> list[Linha]:
    """Um GeoTIFF = um dia. O valor de cada ponto é o do píxel que o contém; nodata do ficheiro = falta."""
    try:
        import rasterio  # noqa: PLC0415
    except ImportError as e:
        raise ErroExtracao("DEPENDENCIA_EM_FALTA", "pip install rasterio (ver tools/requirements.txt)") from e
    banda = int(cfg.geotiff.get("banda", 1))
    saida = []
    with rasterio.open(caminho) as r:
        if r.crs and r.crs.to_epsg() not in (4326, None):
            raise ErroExtracao("CRS_NAO_SUPORTADO", f"{r.crs}: só WGS84 (EPSG:4326); reprojecte antes")
        nodata = r.nodata
        for p, valores in zip(cfg.pontos, r.sample([(p.longitude, p.latitude) for p in cfg.pontos], indexes=banda)):
            v = float(valores[0])
            bruto = None if nodata is not None and v == nodata else v
            saida.append(Linha(p, dia, converter_valor(bruto, cfg.unidade, cfg.codigos_falta)))
    return saida


# ---------------------------------------------------------------------- main ----

def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(description="Converte xlsx, NetCDF ou GeoTIFF para o CSV canónico observacao_v1.")
    ap.add_argument("--config", required=True, type=Path)
    ap.add_argument("--entrada", required=True, type=Path)
    ap.add_argument("--saida", required=True, type=Path)
    ap.add_argument("--data", help="Dia do GeoTIFF (AAAA-MM-DD), se não estiver em geotiff.data")
    a = ap.parse_args(argv)
    try:
        cfg = ler_config(a.config.read_text(encoding="utf-8"))
        bruto = a.entrada.read_bytes()
        hash_bruto = hashlib.sha256(bruto).hexdigest()
        ext = a.entrada.suffix.lower()
        if ext in (".xlsx", ".xlsm"):
            linhas = ler_xlsx(a.entrada, cfg)
        elif ext in (".nc", ".nc4", ".netcdf"):
            linhas = ler_netcdf(a.entrada, cfg)
        elif ext in (".tif", ".tiff"):
            dia = a.data or cfg.geotiff.get("data")
            if not dia:
                raise ErroExtracao("DATA_EM_FALTA", "indique --data AAAA-MM-DD ou geotiff.data")
            linhas = ler_geotiff(a.entrada, cfg, date.fromisoformat(dia))
        else:
            raise ErroExtracao("FORMATO_NAO_SUPORTADO", f"'{ext}': CSV e JSON vão directamente para POST /api/v1/lotes")
        comentarios = [f"Origem: {a.entrada.name}, sha256 {hash_bruto}, {len(bruto)} bytes.",
                       f"Configuração: {a.config.name}, unidade {cfg.unidade}, faltas {list(cfg.codigos_falta)}.",
                       "Gerado por tools/extrair_para_canonico.py. Envie com POST /api/v1/lotes e mapeamento de formato Canonico."]
        dados = escrever_canonico(linhas, cfg, hash_bruto, comentarios)
        a.saida.write_bytes(dados)
        falta = sum(1 for l in linhas if l.mm is None)
        print(f"{a.saida}: {len(linhas)} linhas ({falta} em falta), {len({l.local.codigo for l in linhas})} locais, "
              f"sha256 {hashlib.sha256(dados).hexdigest()}")
        return 0
    except ErroExtracao as e:
        print(f"ERRO {e}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
