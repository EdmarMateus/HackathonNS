#!/usr/bin/env python3
"""
extrair_chuva.py: extrai séries de chuva acumulada para pontos de Angola e escreve CSV no contrato observacao_v1.

Fontes (mapeamento em tools/extrair_chuva.json; o código não conhece nomes de fontes fora desse ficheiro):
  - CHIRPS v3.0, pêntadas, subconjunto África (Climate Hazards Center, UCSB).
    Licença: CC BY 4.0. Citar https://doi.org/10.15780/G2JQ0P e Funk et al. (2026), https://doi.org/10.1038/s41597-026-07096-4
  - CHIRPS v2.0, diário, 0,05° (CHC). Lê só a zona configurada dos .nc anuais, por pedidos HTTP parciais.
    Licença: CC0. Citar Funk et al. (2015), https://doi.org/10.1038/sdata.2015.66
  - ERA5-Land hourly time-series (Copernicus C3S). Chuva desacumulada: o valor vem acumulado desde as 00 UTC.
    Licença: CC BY 4.0 (licença CC-BY do Climate Data Store). Citar https://doi.org/10.24381/ee82e357
  - TAMSAT v3.1, diário (Universidade de Reading). Opcional.
    Licença: CC BY 4.0. Citar Maidment et al. (2017), https://doi.org/10.1038/sdata.2017.63

Formato de saída (lido por ImportadorFicheiroAdapter): cabeçalho "fonte,local,inicio,fim,mm,versao" na 1.ª linha,
seguido de linhas de comentário "#" com licença, citação e mapeamento; mm vazio = em falta (nunca zero).

Uso: ver tools/README.md. Comece sempre por --plano (não descarrega dados, só lê as listagens).
"""
from __future__ import annotations

import argparse
import csv
import hashlib
import http.client
import io
import json
import math
import os
import sys
import time
import urllib.error
import urllib.request
import zipfile
from concurrent.futures import ProcessPoolExecutor, as_completed
from dataclasses import dataclass, field
from datetime import date, datetime, timedelta, timezone
from decimal import ROUND_HALF_UP, Decimal
from html.parser import HTMLParser
from pathlib import Path
from typing import Callable, Iterable

AQUI = Path(__file__).resolve().parent


# ---------------------------------------------------------------- modelo ----

@dataclass(frozen=True)
class Ponto:
    id: str
    tipo: str
    nome: str
    lat: float
    lon: float
    metodo: str
    local: str  # código do LocalObservacao (célula da grelha do backend)


@dataclass(frozen=True)
class Observacao:
    fonte: str
    local: str
    inicio: date
    fim: date
    mm: Decimal | None  # None = em falta
    versao: str


@dataclass
class Origem:
    """Um ficheiro ou pedido de origem, para o manifesto (cadeia: medido → regra → resultado)."""
    url: str
    detalhe: dict = field(default_factory=dict)


class ErroExtracao(Exception):
    def __init__(self, codigo: str, mensagem: str):
        super().__init__(f"{codigo}: {mensagem}")
        self.codigo = codigo


# ------------------------------------------------- funções puras (testadas) ----

def celula(lat: float, lon: float, resolucao: float, prefixo: str) -> str:
    """Código da célula que contém o ponto, igual a FonteChuva.Celula no backend ("CHIRPS:-14.925:13.475")."""
    def centro(v: float) -> float:
        return round(math.floor(v / resolucao) * resolucao + resolucao / 2, 4)
    return f"{prefixo}{centro(lat):.3f}:{centro(lon):.3f}"


def fim_do_mes(ano: int, mes: int) -> int:
    seguinte = date(ano + (mes == 12), mes % 12 + 1, 1)
    return (seguinte - timedelta(days=1)).day


def pentadas(inicio: date, fim: date) -> list[tuple[int, int, int, date, date]]:
    """Pêntadas (ano, mês, n.º 1-6, início, fim) inteiramente dentro de [inicio, fim]. A 6.ª vai do dia 26 ao fim do mês."""
    saida = []
    ano, mes = inicio.year, inicio.month
    while date(ano, mes, 1) <= fim:
        for n in range(1, 7):
            d0 = date(ano, mes, 5 * (n - 1) + 1)
            d1 = date(ano, mes, fim_do_mes(ano, mes) if n == 6 else 5 * n)
            if d0 >= inicio and d1 <= fim:
                saida.append((ano, mes, n, d0, d1))
        ano, mes = (ano + 1, 1) if mes == 12 else (ano, mes + 1)
    return saida


def dias(inicio: date, fim: date) -> Iterable[date]:
    d = inicio
    while d <= fim:
        yield d
        d += timedelta(days=1)


def valor_valido(v: float | None, codigos_em_falta: list[float], minimo: float) -> float | None:
    """Converte o valor bruto da grelha: código de falta, NaN ou abaixo do mínimo → None (em falta, nunca zero)."""
    if v is None or (isinstance(v, float) and math.isnan(v)):
        return None
    if any(abs(v - c) < 1e-6 for c in codigos_em_falta) or v < minimo:
        return None
    return float(v)


def formatar_mm(valor: Decimal | None, casas: int) -> str:
    """ÚNICO ponto de arredondamento da ferramenta: mm com `casas` casas, metade para cima. Em falta → célula vazia."""
    if valor is None:
        return ""
    q = Decimal(1).scaleb(-casas)
    return str(valor.quantize(q, rounding=ROUND_HALF_UP))


def para_decimal(v: float | None) -> Decimal | None:
    """float da origem → Decimal sem ruído binário (repr dá o float mais curto que reproduz o valor)."""
    return None if v is None else Decimal(repr(float(v)))


@dataclass
class ResultadoDesacumulacao:
    diario_mm: dict[date, Decimal | None]
    negativos_anulados: int
    horas_em_falta: int


def desacumular_era5(horas: dict[datetime, float | None], inicio: date, fim: date, inicio_dia_utc_horas: int,
                     factor_para_mm: Decimal, tolerancia_negativa: float) -> ResultadoDesacumulacao:
    """
    Chuva diária a partir da precipitação total ERA5-Land, acumulada desde as 00 UTC.

    Regra (documentação ERA5-Land, secção "Accumulations"): o passo das hh UTC contém a chuva desde as 00 UTC do mesmo
    dia; o das 00 UTC contém as 24 h do dia anterior. Incremento horário que termina em t:
        t às 01 UTC  → acc(t)
        outras horas → acc(t) − acc(t − 1 h)
    O dia D de observação cobre ]D 00:00 + h0, D+1 00:00 + h0] UTC (h0 = inicio_dia_utc_horas) e soma os 24 incrementos
    (com h0 = 0 a soma é exactamente acc(D+1 00 UTC)). Dia com algum incremento em falta → em falta (nunca zero).
    Diferenças negativas pequenas (ruído numérico, até `tolerancia_negativa` na unidade de origem) contam-se mas não se
    anulam hora a hora, para não enviesar a soma; só um total diário negativo dentro da tolerância passa a zero.
    Maiores param a extracção, porque o valor não é acumulado como se assume.
    """
    um = timedelta(hours=1)
    limite = para_decimal(tolerancia_negativa)
    incremento: dict[datetime, Decimal | None] = {}
    negativos = 0
    for t, acc in horas.items():
        if acc is None:
            incremento[t] = None
            continue
        if t.hour == 1:
            incremento[t] = para_decimal(acc)
            continue
        anterior = horas.get(t - um)
        if anterior is None:
            incremento[t] = None
            continue
        diferenca = para_decimal(acc) - para_decimal(anterior)
        if diferenca < 0:
            if diferenca < -limite:
                raise ErroExtracao("NAO_ACUMULADO",
                                   f"{t:%Y-%m-%d %H}h UTC: o valor desce {diferenca} face à hora anterior; "
                                   "a série não parece acumulada desde as 00 UTC.")
            negativos += 1
        # Não se anula hora a hora: a soma do dia telescopa e fica igual ao acumulado no fim do dia.
        incremento[t] = diferenca

    diario: dict[date, Decimal | None] = {}
    em_falta = 0
    for d in dias(inicio, fim):
        abertura = datetime(d.year, d.month, d.day, tzinfo=timezone.utc) + timedelta(hours=inicio_dia_utc_horas)
        soma = Decimal(0)
        completo = True
        for k in range(1, 25):
            v = incremento.get(abertura + k * um)
            if v is None:
                completo = False
                em_falta += 1
            else:
                soma += v
        if completo and soma < 0:
            if soma < -limite:
                raise ErroExtracao("NAO_ACUMULADO", f"{d}: total do dia negativo ({soma}).")
            soma = Decimal(0)  # ruído numérico dentro da tolerância
        diario[d] = soma * factor_para_mm if completo else None
    return ResultadoDesacumulacao(diario, negativos, em_falta)


def dividir(linhas: list[Observacao], max_dados: int) -> list[list[Observacao]]:
    if max_dados <= 0:
        raise ErroExtracao("LIMITE_INVALIDO", "max_linhas_por_ficheiro tem de deixar espaço para dados.")
    return [linhas[i:i + max_dados] for i in range(0, len(linhas), max_dados)] or [[]]


def escrever_csv(caminho: Path, colunas: list[str], comentarios: list[str], linhas: list[Observacao], casas: int) -> str:
    """Escreve UTF-8 sem BOM, LF, separador ",". Devolve o sha256 do ficheiro."""
    buf = io.StringIO()
    buf.write(",".join(colunas) + "\n")
    for c in comentarios:
        buf.write("# " + c.replace("\n", " ") + "\n")
    w = csv.writer(buf, lineterminator="\n")
    for o in linhas:
        w.writerow([o.fonte, o.local, o.inicio.isoformat(), o.fim.isoformat(), formatar_mm(o.mm, casas), o.versao])
    dados = buf.getvalue().encode("utf-8")
    caminho.write_bytes(dados)
    return hashlib.sha256(dados).hexdigest()


# ------------------------------------------------------------------ HTTP ----

class _Listagem(HTMLParser):
    """Lê uma listagem de directório (nginx/Apache): nomes, tamanho e data quando existirem."""
    def __init__(self):
        super().__init__()
        self.hrefs: list[str] = []

    def handle_starttag(self, tag, attrs):
        if tag == "a":
            href = dict(attrs).get("href") or ""
            if href and not href.startswith(("?", "/", "..", "http")):
                self.hrefs.append(href)


def http_get(url: str, user_agent: str, tentativas: int = 8, espera_s: float = 15.0) -> bytes:
    """GET com nova tentativa em 429/5xx (o servidor do CHC limita pedidos)."""
    for i in range(tentativas):
        try:
            req = urllib.request.Request(url, headers={"User-Agent": user_agent})
            with urllib.request.urlopen(req, timeout=120) as r:
                return r.read()
        except urllib.error.HTTPError as e:
            if e.code == 404:
                raise
            if e.code not in (429, 500, 502, 503, 504) or i == tentativas - 1:
                raise
        except urllib.error.URLError:
            if i == tentativas - 1:
                raise
        time.sleep(espera_s * (i + 1))
    raise RuntimeError("inalcançável")


def listar(url: str, user_agent: str) -> set[str]:
    p = _Listagem()
    p.feed(http_get(url, user_agent).decode("utf-8", "replace"))
    return set(p.hrefs)


def sha256_ficheiro(p: Path) -> str:
    h = hashlib.sha256()
    with p.open("rb") as f:
        for bloco in iter(lambda: f.read(1 << 20), b""):
            h.update(bloco)
    return h.hexdigest()


# --------------------------------------------------------------- fontes ----

@dataclass
class Contexto:
    cfg: dict
    pontos: list[Ponto]
    inicio: date
    fim: date
    cache: Path
    plano: bool
    aceito_grande: bool
    manter_brutos: bool
    log: Callable[[str], None]
    pasta_geotiff: Path | None = None  # modo offline (CHIRPS): GeoTIFF já descarregados, nenhum pedido HTTP


@dataclass
class Extraccao:
    observacoes: list[Observacao]
    origens: list[Origem]
    notas: list[str]


def _cache_json(p: Path) -> dict | None:
    try:
        return json.loads(p.read_text(encoding="utf-8"))
    except (OSError, ValueError):
        return None


def _confirmar_volume(ctx: Contexto, mb: float, fonte: str) -> None:
    limite = ctx.cfg["limite_mb_sem_confirmacao"]
    if mb > limite and not ctx.aceito_grande and not ctx.plano:
        raise ErroExtracao("DESCARGA_GRANDE",
                           f"{fonte}: cerca de {mb:,.0f} MB a descarregar (limite sem confirmação: {limite} MB). "
                           "Corra primeiro com --plano e repita com --aceito-descarga-grande.")


def extrair_chirps_local(ctx: Contexto, f: dict, abrir: Callable | None = None) -> Extraccao:
    """
    Modo offline: lê as pêntadas GeoTIFF de ctx.pasta_geotiff (nomes como em padrao_ficheiro; também aceites dentro de
    subpastas final/ e prelim/), amostra o valor em cada ponto (estações e centróides das zonas) e não faz pedidos HTTP.
    Ficheiro em falta → sem linha (nunca zero). `abrir` permite testar sem GDAL (fixture sintética).
    """
    pasta = ctx.pasta_geotiff
    if pasta is None or not pasta.is_dir():
        raise ErroExtracao("PASTA_INEXISTENTE", f"--geotiff-dir {pasta} não é uma pasta.")
    if abrir is None:
        import rasterio  # só aqui: os testes passam um leitor falso
        abrir = rasterio.open
    inicio = max(ctx.inicio, date.fromisoformat(f["inicio_dados"]))
    obs: list[Observacao] = []
    origens: list[Origem] = []
    em_falta = 0
    for (ano, mes, n, d0, d1) in pentadas(inicio, ctx.fim):
        nome = f["padrao_ficheiro"].format(ano=ano, mes=mes, pentada=n)
        candidatos = [(pasta / "final" / nome, f["versao_final"], "final"), (pasta / nome, f["versao_final"], "final"),
                      (pasta / "prelim" / nome, f["versao_prelim"], "prelim")]
        achado = next(((c, v, e) for c, v, e in candidatos if c.is_file()), None)
        if achado is None:
            em_falta += 1
            continue
        caminho, versao, estado = achado
        with abrir(str(caminho)) as ds:
            brutos = [float(v[0]) for v in ds.sample([(p.lon, p.lat) for p in ctx.pontos])]
        origens.append(Origem(caminho.name, {"estado": estado, "sha256": sha256_ficheiro(caminho)}))
        for p, bruto in zip(ctx.pontos, brutos):
            v = valor_valido(bruto, f["codigos_em_falta"], f["valor_minimo_valido"])
            obs.append(Observacao(f["codigo"], p.local, d0, d1, para_decimal(v), versao))
    notas = [f"Modo offline ({pasta}): {em_falta} pêntadas sem ficheiro na pasta, sem linha no CSV.",
             "origemDados: real (valores lidos dos GeoTIFF oficiais; nada simulado)."]
    return Extraccao(obs, origens, notas)


def extrair_chirps(ctx: Contexto, f: dict) -> Extraccao:
    if ctx.pasta_geotiff is not None:
        return extrair_chirps_local(ctx, f)
    ua = ctx.cfg["user_agent"]
    inicio = max(ctx.inicio, date.fromisoformat(f["inicio_dados"]))
    lista = pentadas(inicio, ctx.fim)
    ctx.log(f"CHIRPS: a ler as listagens oficiais ({f['url_final']} e {f['url_prelim']})")
    finais = listar(f["url_final"], ua)
    prelims = listar(f["url_prelim"], ua)

    plano: list[tuple[tuple, str, str, str]] = []  # (pentada, url, versao, estado)
    nao_publicadas = 0
    for p in lista:
        ano, mes, n, _, _ = p
        nome = f["padrao_ficheiro"].format(ano=ano, mes=mes, pentada=n)
        if nome in finais:
            plano.append((p, f["url_final"] + nome, f["versao_final"], "final"))
        elif nome in prelims:
            plano.append((p, f["url_prelim"] + nome, f["versao_prelim"], "prelim"))
        else:
            nao_publicadas += 1

    cache_dir = ctx.cache / "chirps"
    por_ler = [x for x in plano if _cache_json(cache_dir / x[3] / (x[1].rsplit("/", 1)[1] + ".json")) is None]
    mb = len(por_ler) * f["kb_lidos_por_ficheiro_estimado"] / 1024
    ctx.log(f"CHIRPS: {len(plano)} pêntadas publicadas ({sum(x[3] == 'final' for x in plano)} finais, "
            f"{sum(x[3] == 'prelim' for x in plano)} preliminares), {nao_publicadas} ainda sem ficheiro; "
            f"{len(por_ler)} por ler (leitura parcial por HTTP, ~{mb:,.0f} MB estimados).")
    _confirmar_volume(ctx, mb, "CHIRPS")
    if ctx.plano:
        return Extraccao([], [], [])

    import rasterio  # só aqui: os testes das funções puras não precisam de GDAL

    env = dict(GDAL_HTTP_USERAGENT=ua, GDAL_HTTP_MAX_RETRY="8", GDAL_HTTP_RETRY_DELAY="15",
               GDAL_DISABLE_READDIR_ON_OPEN="EMPTY_DIR", CPL_VSIL_CURL_ALLOWED_EXTENSIONS=".tif")
    obs: list[Observacao] = []
    origens: list[Origem] = []
    with rasterio.Env(**env):
        for i, ((ano, mes, n, d0, d1), url, versao, estado) in enumerate(plano, 1):
            ficheiro_cache = cache_dir / estado / (url.rsplit("/", 1)[1] + ".json")
            dados = _cache_json(ficheiro_cache)
            if dados is None:
                with rasterio.open("/vsicurl/" + url) as ds:
                    brutos = [float(v[0]) for v in ds.sample([(p.lon, p.lat) for p in ctx.pontos])]
                    dados = {"url": url, "lido_em": datetime.now(timezone.utc).isoformat(timespec="seconds"),
                             "crs": str(ds.crs), "resolucao": list(ds.res),
                             "valores": {p.id: v for p, v in zip(ctx.pontos, brutos)}}
                ficheiro_cache.parent.mkdir(parents=True, exist_ok=True)
                ficheiro_cache.write_text(json.dumps(dados), encoding="utf-8")
                time.sleep(f["pausa_entre_ficheiros_s"])
            if i % 200 == 0:
                ctx.log(f"CHIRPS: {i}/{len(plano)}")
            origens.append(Origem(url, {"estado": estado, "lido_em": dados["lido_em"]}))
            for p in ctx.pontos:
                v = valor_valido(dados["valores"].get(p.id), f["codigos_em_falta"], f["valor_minimo_valido"])
                obs.append(Observacao(f["codigo"], p.local, d0, d1, para_decimal(v), versao))
    notas = [f"Pêntadas ainda sem ficheiro publicado (nem final nem preliminar): {nao_publicadas}, sem linha no CSV."]
    return Extraccao(obs, origens, notas)


def _ler_csv_era5(conteudo: bytes, f: dict) -> tuple[dict[datetime, float | None], tuple[float, float] | None]:
    if conteudo[:2] == b"PK":  # o CDS pode entregar um zip
        with zipfile.ZipFile(io.BytesIO(conteudo)) as z:
            nomes = [n for n in z.namelist() if n.lower().endswith(".csv")]
            if not nomes:
                raise ErroExtracao("ERA5_SEM_CSV", "O zip recebido do CDS não tem nenhum CSV.")
            conteudo = z.read(nomes[0])
    texto = conteudo.decode("utf-8-sig")
    linhas = [l for l in texto.splitlines() if l.strip() and not l.lstrip().startswith("#")]
    leitor = csv.DictReader(linhas)
    cab = {c.strip().lower(): c for c in (leitor.fieldnames or [])}
    col_t = next((cab[c] for c in f["colunas_tempo"] if c in cab), None)
    col_v = next((cab[c] for c in f["colunas_valor"] if c in cab), None)
    if col_t is None or col_v is None:
        raise ErroExtracao("ERA5_COLUNAS", f"Colunas do CSV do CDS não reconhecidas: {leitor.fieldnames}. "
                                           "Acrescente os nomes a colunas_tempo/colunas_valor em extrair_chuva.json.")
    horas: dict[datetime, float | None] = {}
    grelha = None
    for r in leitor:
        t = datetime.fromisoformat(r[col_t].strip().replace("Z", "").replace(" ", "T"))
        t = t.replace(tzinfo=timezone.utc) if t.tzinfo is None else t.astimezone(timezone.utc)
        bruto = (r[col_v] or "").strip()
        horas[t] = None if bruto in ("", "nan", "NaN", "--") else float(bruto)
        if grelha is None and "latitude" in cab and "longitude" in cab:
            try:
                grelha = (float(r[cab["latitude"]]), float(r[cab["longitude"]]))
            except ValueError:
                pass
    return horas, grelha


def extrair_era5(ctx: Contexto, f: dict) -> Extraccao:
    inicio = max(ctx.inicio, date.fromisoformat(f["inicio_dados"]))
    formulario = json.loads(http_get(f["url_formulario"], ctx.cfg["user_agent"]))
    data_max = next(date.fromisoformat(w["details"]["maxEnd"]) for w in formulario if w.get("name") == "date")
    # O dia D precisa da hora 00 UTC de D+1 (mais o desvio do início do dia).
    extra = 1 + math.ceil(f["inicio_dia_utc_horas"] / 24)
    fim = min(ctx.fim, data_max - timedelta(days=extra))
    pedido_fim = fim + timedelta(days=extra)
    mb = len(ctx.pontos) * f["mb_por_ponto_estimado"]
    ctx.log(f"ERA5-Land: {len(ctx.pontos)} pedidos ao CDS ({inicio} a {pedido_fim}; último dia publicado {data_max}); "
            f"~{mb:,.0f} MB; dias completos até {fim}.")
    _confirmar_volume(ctx, mb, "ERA5-Land")
    if ctx.plano:
        return Extraccao([], [], [])

    import cdsapi  # precisa de ~/.cdsapirc (chave pessoal; nunca no repositório)

    cliente = cdsapi.Client()
    obs: list[Observacao] = []
    origens: list[Origem] = []
    notas: list[str] = []
    cache_dir = ctx.cache / "era5land"
    cache_dir.mkdir(parents=True, exist_ok=True)
    factor = Decimal(str(f["factor_para_mm"]))
    for p in ctx.pontos:
        pedido = {"variable": [f["variavel"]],
                  "location": {"latitude": p.lat, "longitude": p.lon},
                  "date": [f"{inicio.isoformat()}/{pedido_fim.isoformat()}"],
                  "data_format": "csv"}
        bruto = cache_dir / f"{p.id}_{inicio}_{pedido_fim}.csv"
        if not bruto.exists():
            ctx.log(f"ERA5-Land: pedido {p.id} ({p.lat}, {p.lon}); o CDS pode pôr o pedido em fila.")
            temporario = bruto.with_suffix(".parcial")
            cliente.retrieve(f["dataset"], pedido).download(str(temporario))
            temporario.replace(bruto)
        horas, grelha = _ler_csv_era5(bruto.read_bytes(), f)
        r = desacumular_era5(horas, inicio, fim, f["inicio_dia_utc_horas"], factor, f["tolerancia_negativa_m"])
        for d, mm in r.diario_mm.items():
            obs.append(Observacao(f["codigo"], p.local, d, d, mm, f["versao"]))
        origens.append(Origem(f"cds:{f['dataset']}", {"ponto": p.id, "pedido": pedido, "ficheiro_bruto": bruto.name,
                                                      "sha256": sha256_ficheiro(bruto), "ponto_grelha": grelha}))
        notas.append(f"{p.id}: ponto da grelha ERA5-Land {grelha}; {r.negativos_anulados} diferenças negativas "
                     f"(ruído) anuladas; {sum(v is None for v in r.diario_mm.values())} dias em falta.")
    return Extraccao(obs, origens, notas)


def extrair_tamsat(ctx: Contexto, f: dict) -> Extraccao:
    inicio = max(ctx.inicio, date.fromisoformat(f["inicio_dados"]))
    lista = list(dias(inicio, ctx.fim))
    cache_dir = ctx.cache / "tamsat"
    por_ler = [d for d in lista if _cache_json(cache_dir / f"{d.isoformat()}.json") is None]
    mb = len(por_ler) * f["mb_por_ficheiro_estimado"]
    ctx.log(f"TAMSAT: {len(lista)} dias ({inicio} a {ctx.fim}); {len(por_ler)} ficheiros por descarregar, ~{mb:,.0f} MB "
            f"(ficheiro inteiro: o netCDF não permite ler só o ponto a uma velocidade útil).")
    _confirmar_volume(ctx, mb, "TAMSAT")
    if ctx.plano:
        return Extraccao([], [], [])

    import netCDF4
    import numpy as np

    ua = ctx.cfg["user_agent"]
    obs: list[Observacao] = []
    origens: list[Origem] = []
    nao_publicados = 0
    for i, d in enumerate(lista, 1):
        ficheiro_cache = cache_dir / f"{d.isoformat()}.json"
        dados = _cache_json(ficheiro_cache)
        if dados is None:
            url = f["url_base"] + f["padrao_ficheiro"].format(ano=d.year, mes=d.month, dia=d.day)
            try:
                conteudo = http_get(url, ua)
            except urllib.error.HTTPError as e:
                if e.code == 404:
                    nao_publicados += 1
                    continue
                raise
            bruto = cache_dir / "brutos" / url.rsplit("/", 1)[1]
            bruto.parent.mkdir(parents=True, exist_ok=True)
            bruto.write_bytes(conteudo)
            with netCDF4.Dataset(str(bruto)) as ds:
                lat = np.asarray(ds.variables["lat"][:])
                lon = np.asarray(ds.variables["lon"][:])
                var = ds.variables[f["variavel"]]
                var.set_auto_mask(False)
                valores, grelha = {}, {}
                for p in ctx.pontos:
                    iy, ix = int(np.abs(lat - p.lat).argmin()), int(np.abs(lon - p.lon).argmin())
                    valores[p.id] = float(var[0, iy, ix])
                    grelha[p.id] = [float(lat[iy]), float(lon[ix])]
                dados = {"url": url, "sha256": hashlib.sha256(conteudo).hexdigest(),
                         "unidade": getattr(var, "units", None),
                         "inicio_dia": getattr(ds.variables["time"], "day_begins", None),
                         "valores": valores, "grelha": grelha}
            if not ctx.manter_brutos:
                bruto.unlink()
            ficheiro_cache.parent.mkdir(parents=True, exist_ok=True)
            ficheiro_cache.write_text(json.dumps(dados), encoding="utf-8")
            time.sleep(f["pausa_entre_ficheiros_s"])
        if i % 365 == 0:
            ctx.log(f"TAMSAT: {i}/{len(lista)}")
        origens.append(Origem(dados["url"], {"sha256": dados["sha256"], "unidade": dados["unidade"],
                                              "inicio_dia": dados["inicio_dia"]}))
        for p in ctx.pontos:
            v = valor_valido(dados["valores"].get(p.id), f["codigos_em_falta"], f["valor_minimo_valido"])
            obs.append(Observacao(f["codigo"], p.local, d, d, para_decimal(v), f["versao"]))
    return Extraccao(obs, origens, [f"Dias sem ficheiro publicado (404): {nao_publicados}, sem linha no CSV."])


class _FicheiroHttp(io.RawIOBase):
    """Ficheiro remoto só de leitura, por pedidos parciais (Range): o leitor HDF5 só traz os blocos da zona pedida."""
    BLOCO = 1 << 18
    MAX_BLOCOS = 64

    def __init__(self, url: str, user_agent: str):
        self.url, self.ua, self.pos, self.lidos = url, user_agent, 0, 0
        self.blocos: dict[int, bytes] = {}
        req = urllib.request.Request(url, method="HEAD", headers={"User-Agent": user_agent})
        with urllib.request.urlopen(req, timeout=60) as r:
            self.tamanho = int(r.headers["Content-Length"])
            self.modificado = r.headers.get("Last-Modified")

    def _pedir(self, inicio: int, fim: int) -> bytes:
        for i in range(6):
            try:
                req = urllib.request.Request(self.url, headers={"User-Agent": self.ua, "Range": f"bytes={inicio}-{fim - 1}"})
                with urllib.request.urlopen(req, timeout=120) as r:
                    dados = r.read()
                    if r.status != 206 or len(dados) != fim - inicio:
                        raise ErroExtracao("LEITURA_PARCIAL", f"{self.url}: o servidor não respeitou o intervalo pedido.")
                self.lidos += len(dados)
                return dados
            except urllib.error.HTTPError as e:
                if e.code not in (429, 500, 502, 503, 504) or i == 5:
                    raise
            except (urllib.error.URLError, TimeoutError, ConnectionError, http.client.IncompleteRead):
                if i == 5:
                    raise
            time.sleep(5 * (i + 1))
        raise RuntimeError("inalcançável")

    def readinto(self, destino) -> int:
        n = min(len(destino), self.tamanho - self.pos)
        if n <= 0:
            return 0
        fim = self.pos + n
        if n >= self.BLOCO:  # bloco de dados comprimido: um só pedido, sem cache
            dados = self._pedir(self.pos, fim)
        else:
            partes = []
            for b in range(self.pos // self.BLOCO, (fim - 1) // self.BLOCO + 1):
                if b not in self.blocos:
                    if len(self.blocos) >= self.MAX_BLOCOS:
                        self.blocos.pop(next(iter(self.blocos)))
                    self.blocos[b] = self._pedir(b * self.BLOCO, min((b + 1) * self.BLOCO, self.tamanho))
                partes.append(self.blocos[b])
            base = self.pos // self.BLOCO * self.BLOCO
            dados = b"".join(partes)[self.pos - base:fim - base]
        destino[:n] = dados
        self.pos = fim
        return n

    def seek(self, pos: int, whence: int = 0) -> int:
        self.pos = pos + (0, self.pos, self.tamanho)[whence]
        return self.pos

    def tell(self) -> int:
        return self.pos

    def readable(self) -> bool:
        return True

    def seekable(self) -> bool:
        return True


def _indices(eixo, minimo: float, maximo: float) -> tuple[int, int]:
    """Índices [i0, i1) das células cujo centro está entre minimo e maximo (eixo crescente)."""
    dentro = [i for i, v in enumerate(eixo) if minimo <= v <= maximo]
    if not dentro:
        raise ErroExtracao("ZONA_VAZIA", f"Nenhuma célula entre {minimo} e {maximo}.")
    return dentro[0], dentro[-1] + 1


def _ler_ano_chirps_v2(url: str, f: dict, ua: str, destino: str) -> dict:
    """Recorta um .nc anual à zona e guarda-o em cache (.npz + .json). Corre num processo próprio."""
    import h5py
    import numpy as np
    z = f["zona"]
    remoto = _FicheiroHttp(url, ua)
    with h5py.File(remoto, "r") as h:
        var = h[f["variavel"]]
        unidade = var.attrs["units"].decode()
        if unidade != f["unidade"]:
            raise ErroExtracao("UNIDADE_INESPERADA", f"{url}: {unidade!r}, esperava {f['unidade']!r}.")
        lats, lons = h["latitude"][:], h["longitude"][:]
        y0, y1 = _indices(lats, z["lat_min"], z["lat_max"])
        x0, x1 = _indices(lons, z["lon_min"], z["lon_max"])
        base = h["time"].attrs["units"].decode()  # "days since 1980-1-1 0:0:0"
        a, m, d = (int(v) for v in base.split("since ")[1].split()[0].split("-"))
        datas = [(date(a, m, d) + timedelta(days=int(t))).isoformat() for t in h["time"][:]]
        chuva = var[:, y0:y1, x0:x1].astype("<f4")
        meta = {"url": url, "tamanho": remoto.tamanho, "last_modified": remoto.modificado, "bytes_lidos": remoto.lidos,
                "sha256_zona": hashlib.sha256(chuva.tobytes()).hexdigest(), "zona": z,
                "lido_em": datetime.now(timezone.utc).isoformat(timespec="seconds")}
    caminho = Path(destino)
    caminho.parent.mkdir(parents=True, exist_ok=True)
    tmp = caminho.with_suffix(".tmp.npz")
    np.savez_compressed(tmp, chuva=chuva, lat=lats[y0:y1], lon=lons[x0:x1], datas=np.array(datas))
    tmp.replace(caminho)
    caminho.with_suffix(".json").write_text(json.dumps(meta), encoding="utf-8")
    return meta


def extrair_chirps_v2(ctx: Contexto, f: dict) -> Extraccao:
    """
    CHIRPS v2.0 diário. Cada .nc anual (~1 GB) é lido por pedidos parciais: só vêm os blocos da zona (as três províncias do
    piloto). O recorte fica em cache, por isso uma célula nova dentro da zona não volta a precisar de rede.
    """
    inicio = max(ctx.inicio, date.fromisoformat(f["inicio_dados"]))
    anos = list(range(inicio.year, ctx.fim.year + 1))
    pasta = ctx.cache / "chirps_v2"
    z = f["zona"]
    for p in ctx.pontos:
        if not (z["lat_min"] <= p.lat <= z["lat_max"] and z["lon_min"] <= p.lon <= z["lon_max"]):
            raise ErroExtracao("PONTO_FORA_DA_ZONA", f"{p.id} ({p.lat}, {p.lon}) está fora da zona configurada.")

    def recorte(ano: int) -> Path:
        return pasta / f"{ano}.npz"

    def em_cache(ano: int) -> bool:
        meta = _cache_json(recorte(ano).with_suffix(".json"))
        return meta is not None and meta["zona"] == z and recorte(ano).is_file()

    por_ler = [a for a in anos if not em_cache(a)]
    mb = len(por_ler) * f["mb_por_ano_estimado"]
    ctx.log(f"CHIRPS v2: {len(anos)} anos, {len(por_ler)} por ler (~{mb:,.0f} MB estimados).")
    _confirmar_volume(ctx, mb, "CHIRPS v2")
    if ctx.plano:
        return Extraccao([], [], [])
    if por_ler:
        with ProcessPoolExecutor(max_workers=f["processos"]) as ex:
            tarefas = {ex.submit(_ler_ano_chirps_v2, f["url_base"] + f["padrao_ficheiro"].format(ano=a), f,
                                 ctx.cfg["user_agent"], str(recorte(a))): a for a in por_ler}
            for t in as_completed(tarefas):
                ctx.log(f"CHIRPS v2: {tarefas[t]} lido ({t.result()['bytes_lidos'] / 1e6:.1f} MB)")

    import numpy as np
    obs: list[Observacao] = []
    origens: list[Origem] = []
    for ano in anos:
        meta = _cache_json(recorte(ano).with_suffix(".json")) or {}
        origens.append(Origem(meta["url"], {k: v for k, v in meta.items() if k != "url"}))
        with np.load(recorte(ano)) as r:
            chuva, lat, lon, datas = r["chuva"], r["lat"], r["lon"], [date.fromisoformat(str(d)) for d in r["datas"]]
        for p in ctx.pontos:
            i, j = int(abs(lat - p.lat).argmin()), int(abs(lon - p.lon).argmin())
            for d, bruto in zip(datas, chuva[:, i, j]):
                if inicio <= d <= ctx.fim:
                    v = valor_valido(float(bruto), f["codigos_em_falta"], f["valor_minimo_valido"])
                    obs.append(Observacao(f["codigo"], p.local, d, d, para_decimal(v), f["versao"]))
    return Extraccao(obs, origens, ["Leitura parcial dos .nc anuais: sha256_zona é o hash do recorte (float32), não do ficheiro inteiro."])


EXTRACTORES: dict[str, Callable[[Contexto, dict], Extraccao]] = {
    "chirps": extrair_chirps,
    "chirps_v2": extrair_chirps_v2,
    "era5land": extrair_era5,
    "tamsat": extrair_tamsat,
}


# ---------------------------------------------------------------- saída ----

def gravar(ctx: Contexto, chave: str, f: dict, ex: Extraccao, saida: Path) -> list[dict]:
    cfg = ctx.cfg
    linhas = sorted(ex.observacoes, key=lambda o: (o.inicio, o.local))
    if not linhas:
        ctx.log(f"{f['codigo']}: sem observações no período; nada escrito.")
        return []
    agora = datetime.now(timezone.utc).isoformat(timespec="seconds")
    comentarios = [
        f"contrato: {cfg['contrato']}; gerado por tools/extrair_chuva.py em {agora}",
        f"fonte: {f['nome']}; página oficial: {f['pagina_oficial']}",
        f"licença dos dados: {f['licenca']}",
        f"citação obrigatória: {f['citacao']}",
        f"granularidade: {f['granularidade']}; unidade: mm (chuva acumulada no período); célula vazia = em falta",
        "mapeamento: " + "; ".join(f"{k}={v}" for k, v in f.items()
                                   if k in ("unidade", "unidade_origem", "inicio_dia_utc", "inicio_dia_utc_horas",
                                            "codigos_em_falta", "variavel", "factor_para_mm")),
        f"mm com {cfg['casas_decimais_mm']} casas (metade para cima), valores float32 da origem; sem outro arredondamento",
    ] + [f"ponto {p.id} ({p.nome}): lat {p.lat}, lon {p.lon} → local {p.local}. {p.metodo}" for p in ctx.pontos]
    max_dados = cfg["max_linhas_por_ficheiro"] - len(comentarios) - 1
    partes = dividir(linhas, max_dados)
    escritos = []
    for parte in partes:
        nome = f"observacao_v1_{f['codigo']}_{parte[0].inicio:%Y%m%d}_{parte[-1].fim:%Y%m%d}.csv"
        sha = escrever_csv(saida / nome, cfg["colunas"], comentarios, parte, cfg["casas_decimais_mm"])
        escritos.append({"ficheiro": nome, "sha256": sha, "linhas": len(parte),
                         "em_falta": sum(o.mm is None for o in parte)})
        ctx.log(f"{f['codigo']}: {nome} ({len(parte)} linhas)")
    manifesto = {
        "contrato": cfg["contrato"], "gerado_em": agora, "fonte": f["codigo"], "chave_config": chave,
        "origemDados": "real", "papel_recomendado_nossa": f.get("papel_recomendado"),
        "periodo_pedido": [ctx.inicio.isoformat(), ctx.fim.isoformat()],
        "licenca": f["licenca"], "citacao": f["citacao"],
        "mapeamento": f, "pontos": [p.__dict__ for p in ctx.pontos],
        "ficheiros": escritos, "notas": ex.notas,
        "origens": [o.__dict__ for o in ex.origens],
    }
    (saida / f"manifesto_{f['codigo']}.json").write_text(json.dumps(manifesto, ensure_ascii=False, indent=1),
                                                         encoding="utf-8")
    return escritos


# ------------------------------------------------------------------ main ----

def carregar_pontos(cfg: dict, filtro: set[str] | None, extra: list[dict] | None = None) -> list[Ponto]:
    pontos = []
    extras = {p["id"] for p in (extra or [])}  # os pontos do --pontos-ficheiro entram sempre
    for p in cfg["pontos"] + (extra or []):
        if filtro and p["id"] not in filtro and p["id"] not in extras:
            continue
        local = celula(p["lat"], p["lon"], cfg["resolucao_celula_graus"], cfg["prefixo_celula"])
        pontos.append(Ponto(p["id"], p["tipo"], p["nome"], p["lat"], p["lon"], p["metodo"], local))
    if not pontos:
        raise ErroExtracao("SEM_PONTOS", "Nenhum ponto seleccionado.")
    return pontos


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(description="Extrai chuva (CHIRPS v3, ERA5-Land, TAMSAT v3.1) para CSV observacao_v1.")
    ap.add_argument("--config", type=Path, default=AQUI / "extrair_chuva.json")
    ap.add_argument("--fontes", default="chirps,era5land", help="lista separada por vírgulas (chaves em 'fontes')")
    ap.add_argument("--inicio", type=date.fromisoformat, help="AAAA-MM-DD (por omissão: inicio_por_omissao)")
    ap.add_argument("--fim", type=date.fromisoformat, default=date.today(), help="AAAA-MM-DD (por omissão: hoje)")
    ap.add_argument("--pontos", help="ids separados por vírgulas (por omissão: todos)")
    ap.add_argument("--saida", type=Path, default=AQUI / "saida")
    ap.add_argument("--cache", type=Path, default=AQUI / ".cache")
    ap.add_argument("--plano", action="store_true", help="só mostra o que faria (lê listagens, não descarrega dados)")
    ap.add_argument("--aceito-descarga-grande", action="store_true")
    ap.add_argument("--geotiff-dir", type=Path, help="CHIRPS offline: pasta com as pêntadas GeoTIFF já descarregadas")
    ap.add_argument("--pontos-ficheiro", type=Path,
                    help="JSON com pontos extra (ex.: estações): [{id, tipo, nome, lat, lon, metodo}]")
    ap.add_argument("--manter-brutos", action="store_true", help="guarda os netCDF do TAMSAT em .cache/tamsat/brutos")
    a = ap.parse_args(argv)

    cfg = json.loads(a.config.read_text(encoding="utf-8"))
    inicio = a.inicio or date.fromisoformat(cfg["inicio_por_omissao"])
    if inicio > a.fim:
        print("ERRO PERIODO_INVALIDO: --inicio depois de --fim.", file=sys.stderr)
        return 2
    try:
        extra = json.loads(a.pontos_ficheiro.read_text(encoding="utf-8")) if a.pontos_ficheiro else None
        pontos = carregar_pontos(cfg, set(a.pontos.split(",")) if a.pontos else None, extra)
        ctx = Contexto(cfg, pontos, inicio, a.fim, a.cache, a.plano, a.aceito_descarga_grande, a.manter_brutos,
                       lambda m: print(m, flush=True), a.geotiff_dir)
        for p in pontos:
            ctx.log(f"ponto {p.id}: ({p.lat}, {p.lon}) → {p.local}")
        if not a.plano:
            a.saida.mkdir(parents=True, exist_ok=True)
        for chave in [c.strip() for c in a.fontes.split(",") if c.strip()]:
            if chave not in cfg["fontes"]:
                raise ErroExtracao("FONTE_DESCONHECIDA", f"'{chave}' não está em 'fontes' de {a.config.name}.")
            if chave not in EXTRACTORES:
                raise ErroExtracao("SEM_EXTRACTOR", f"Não há leitor para '{chave}'.")
            f = cfg["fontes"][chave]
            ex = EXTRACTORES[chave](ctx, f)
            if not a.plano:
                gravar(ctx, chave, f, ex, a.saida)
    except ErroExtracao as e:
        print(f"ERRO {e}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
