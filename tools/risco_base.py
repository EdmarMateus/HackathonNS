#!/usr/bin/env python3
"""Mede o risco de base do produto: o que a apólice teria pago em cada campanha contra a perda estimada da cultura.

  python3 tools/risco_base.py                 # escreve docs/dados/risco-base-resultados.md e docs/dados/risco-base-campanhas.csv

Só biblioteca padrão, sem rede. Lê data/INAMET (chuva diária) e Backend/dados/chirps_mensal_celulas.bin.gz.

Pagamento: tabela do Anexo A.5 sobre a chuva do período ÷ normal 1991-2020 (a regra do RiscoCalculator).
Perda: NÃO é colheita observada (não existe série de colheitas). É um balanço diário de água no solo com a resposta da
cultura à falta de água da FAO-33: perda = Ky × (1 − água usada ÷ água necessária). Só vê a seca: não vê alagamento, pragas nem geada.
"""
import csv
import gzip
import json
import math
import struct
from datetime import date, timedelta
from pathlib import Path

RAIZ = Path(__file__).resolve().parent.parent
SAIDA = RAIZ / "docs" / "dados"
ANOS = range(1991, 2025)          # campanhas 1991/92 a 2024/25
NORMAL = range(1991, 2021)
FALTAS_MAX = 0.10                 # A.2 / A.7
SECA = [(45, 1.00, "Seca severa"), (60, 0.50, "Seca moderada"), (75, 0.25, "Seca ligeira")]
EXCESSO = [(180, 1.00, "Excesso severo"), (160, 0.50, "Excesso moderado"), (140, 0.25, "Excesso ligeiro")]
# dias e Kc por fase e água do ciclo: os parâmetros da aplicação (ParametrosActuariaisSeed); Ky do ciclo: FAO-33.
# A água necessária é o meio do intervalo da FAO usado na aplicação. A batata-doce fica de fora: não há Ky de confiança.
CULTURAS = {
    "Milho": dict(fim=(3, 31), dias=[25, 40, 40, 35], kc=[0.40, 0.80, 1.20, 0.55], agua=(500, 650, 800), ky=1.25),
    "Feijão": dict(fim=(3, 1), dias=[20, 30, 40, 20], kc=[0.40, 0.75, 1.15, 0.35], agua=(300, 400, 500), ky=1.15),
}
SOLO_MM = 100                     # água que o solo guarda ao alcance das raízes
PERDA_MIN = 0.25                  # perda "relevante": a mesma fracção do primeiro nível da tabela
SUSPEITAS = {"CaculoVS"}          # chuva em plena época seca: coordenada por confirmar
PROVINCIAS = ("Huila", "Cuanza-Sul")   # Icolo e Bengo não tem culturas à venda


def data(s):
    if "/" in s:
        d, m, a = s.split("/")
        return date(int(a), int(m), int(d))
    return date.fromisoformat(s)


def ler_estacao(caminho):
    chuva, lat, lon = {}, None, None
    with caminho.open(encoding="utf-8-sig", newline="") as f:
        for r in csv.DictReader(f):
            lat, lon = float(r["Lat."]), float(r["Lon."])
            v = (r["Precipitation"] or "").strip()
            try:
                mm = float(v)
            except ValueError:
                continue              # em falta nunca é zero
            if 0 <= mm <= 300:
                chuva[data(r["Date"])] = mm
    return dict(nome=caminho.stem, provincia=caminho.parent.name, lat=lat, lon=lon, chuva=chuva, virtual=caminho.stem.endswith("VS"))


def periodo(ano, fim):
    return date(ano, 11, 1), date(ano + 1, *fim)


def dias_entre(a, b):
    return [a + timedelta(i) for i in range((b - a).days + 1)]


def acumulado(chuva, ano, fim):
    ds = dias_entre(*periodo(ano, fim))
    v = [chuva[d] for d in ds if d in chuva]
    return None if len(ds) - len(v) > FALTAS_MAX * len(ds) else sum(v) * len(ds) / len(v)


def nivel(i):
    for lim, taxa, nome in SECA:
        if i < lim:
            return taxa, nome
    for lim, taxa, nome in EXCESSO:
        if i > lim:
            return taxa, nome
    return 0.0, "Sem evento"


def indices(totais):
    base = [totais[a] for a in NORMAL if totais.get(a) is not None]
    normal = sum(base) / len(base)
    return normal, {a: 100 * v / normal for a, v in totais.items() if v is not None}


def perda(chuva, ano, c, agua, solo):
    """Perda estimada pela falta de água. Semeia no 1.º dia com 20 mm em 3 dias, até 10 dias depois do início; senão, no fim da janela."""
    ini = date(ano, 11, 1)
    semente = next((ini + timedelta(k) for k in range(11) if sum(chuva.get(ini + timedelta(k - j), 0) for j in range(3)) >= 20), ini + timedelta(10))
    unidade = agua / sum(d * k for d, k in zip(c["dias"], c["kc"]))
    s, usada, dia = 20.0, 0.0, semente
    for n, kc in zip(c["dias"], c["kc"]):
        for _ in range(n):
            s += chuva.get(dia, 0.0)
            eta = min(s, kc * unidade)
            usada += eta
            s = min(solo, s - eta)
            dia += timedelta(1)
    return min(1.0, c["ky"] * max(0.0, 1 - usada / agua))


def dias_secos_seguidos(chuva, ano, fim):
    m = n = 0
    for d in dias_entre(*periodo(ano, fim)):
        n = n + 1 if chuva.get(d, 0) < 1 else 0
        m = max(m, n)
    return m


def postos(v):
    o = sorted(range(len(v)), key=v.__getitem__)
    r, i = [0.0] * len(v), 0
    while i < len(o):
        j = i
        while j + 1 < len(o) and v[o[j + 1]] == v[o[i]]:
            j += 1
        for k in o[i:j + 1]:
            r[k] = (i + j) / 2
        i = j + 1
    return r


def correl(a, b):
    ma, mb = sum(a) / len(a), sum(b) / len(b)
    va, vb = sum((x - ma) ** 2 for x in a), sum((y - mb) ** 2 for y in b)
    return sum((x - ma) * (y - mb) for x, y in zip(a, b)) / math.sqrt(va * vb) if va and vb else float("nan")


def km(a, b, c, d):
    p = math.pi / 180
    h = math.sin((c - a) * p / 2) ** 2 + math.cos(a * p) * math.cos(c * p) * math.sin((d - b) * p / 2) ** 2
    return 12742 * math.asin(math.sqrt(h))


class Chirps:
    def __init__(self):
        with gzip.open(RAIZ / "Backend/dados/chirps_mensal_celulas.bin.gz") as f:
            self.c = json.loads(f.readline())
            self.b = f.read()

    def celula(self, lat, lon):
        return int((self.c["norte"] - lat) / self.c["passo"]), int((lon - self.c["oeste"]) / self.c["passo"])

    def mes(self, l, k, ano, m):
        c = self.c
        i = (((ano - c["anoInicio"]) * 12 + m - 1) * c["linhas"] + l) * c["colunas"] + k
        v = struct.unpack_from("<h", self.b, 2 * i)[0]
        return None if v == c["falta"] else v * c["escala"]

    def milho(self, l, k):            # 1 de Novembro a 31 de Março: meses inteiros
        t = {}
        for a in ANOS:
            v = [self.mes(l, k, a, 11), self.mes(l, k, a, 12)] + [self.mes(l, k, a + 1, m) for m in (1, 2, 3)]
            t[a] = None if None in v else sum(v)
        return t


def pct(a, b):
    return f"{100 * a / b:.1f} %".replace(".", ",") if b else "—"


def num(x, n=1):
    return f"{x:.{n}f}".replace(".", ",")


def casos(estacoes, cultura, agua=None, solo=SOLO_MM):
    c = CULTURAS[cultura]
    r = []
    for e in estacoes:
        normal, idx = indices({a: acumulado(e["chuva"], a, c["fim"]) for a in ANOS})
        for a, i in idx.items():
            t, n = nivel(i)
            r.append(dict(estacao=e["nome"], cultura=cultura, campanha=f"{a}/{(a + 1) % 100:02d}", ano=a, normal=normal, indice=i, nivel=n, pago=t,
                          perda=perda(e["chuva"], a, c, agua or c["agua"][1], solo), cdd=dias_secos_seguidos(e["chuva"], a, c["fim"])))
    return r


def matriz(cs, limiar=PERDA_MIN):
    """Só seca: um pagamento por excesso fica à parte, porque o modelo de perda não vê chuva a mais."""
    s = [x for x in cs if not x["nivel"].startswith("Excesso")]
    m = dict(certo=0, indevido=0, falha=0, nada=0)
    for x in s:
        m[("certo" if x["perda"] >= limiar else "indevido") if x["pago"] else ("falha" if x["perda"] >= limiar else "nada")] += 1
    return m, len(cs) - len(s)


def linha_matriz(nome, m):
    pagos, perdas = m["certo"] + m["indevido"], m["certo"] + m["falha"]
    return f"| {nome} | {m['certo']} | {m['indevido']} | {m['falha']} | {m['nada']} | {pct(m['indevido'], pagos)} | {pct(m['falha'], perdas)} |"


def main():
    todas = [ler_estacao(p) for p in sorted((RAIZ / "data/INAMET").glob("*/*.csv"))]
    est = [e for e in todas if e["provincia"] in PROVINCIAS and e["nome"] not in SUSPEITAS]
    o = ["# Risco de base: resultados", "", "Gerado por `python3 tools/risco_base.py`. Não editar à mão. A explicação está em `docs/RISCO_DE_BASE.md`.", "",
         f"{len(est)} estações da Huíla e do Cuanza-Sul, campanhas 1991/92 a 2024/25. Perda = estimativa FAO-33, não colheita observada.", ""]
    cab = ["| {} | Pagou e houve perda | Pagou sem perda | Perda sem pagamento | Nem uma nem outra | Pagamentos sem perda | Perdas sem pagamento |", "|---|--:|--:|--:|--:|--:|--:|"]
    tudo = []
    o += [f"## 1. Seca: pagamento contra perda estimada (perda relevante: {PERDA_MIN:.0%} ou mais)", "", cab[0].format("Cultura"), cab[1]]
    por = {k: casos(est, k) for k in CULTURAS}
    for k, cs in por.items():
        tudo += cs
        o.append(linha_matriz(k, matriz(cs)[0]))
    o += ["", "Excesso de chuva, à parte (o modelo de perda não o avalia):", ""]
    for k, cs in por.items():
        ex = matriz(cs)[1]
        o.append(f"- {k}: {ex} pagamentos por excesso em {len(cs)} campanhas-estação ({pct(ex, len(cs))}); "
                 f"{sum(1 for x in cs if x['nivel'].startswith('Seca'))} por seca.")
    mi = por["Milho"]
    o += ["", "## 2. Milho, por estação", "", cab[0].format("Estação"), cab[1]]
    for e in est:
        o.append(linha_matriz(e["nome"], matriz([x for x in mi if x["estacao"] == e["nome"]])[0]))
    o += ["", "## 3. Sensibilidade do milho aos pressupostos da perda", "", cab[0].format("Pressuposto"), cab[1]]
    for ag in CULTURAS["Milho"]["agua"]:
        o.append(linha_matriz(f"Água necessária {ag} mm", matriz(casos(est, "Milho", ag))[0]))
    for so in (60, 150):
        o.append(linha_matriz(f"Solo guarda {so} mm", matriz(casos(est, "Milho", None, so))[0]))
    for li in (0.15, 0.35):
        o.append(linha_matriz(f"Perda relevante a partir de {li:.0%}", matriz(mi, li)[0]))

    o += ["", "### Perda habitual e perda fora do comum", "",
          "Acrescentado depois de ver a secção 1. O índice compara com a normal do sítio: não paga a falta de água que acontece em quase todos os anos. "
          "Aqui a perda só conta se for relevante e estiver pelo menos 25 pontos acima da perda mediana da estação.", "", cab[0].format("Cultura"), cab[1]]
    for k, cs in por.items():
        med = {e["nome"]: sorted(x["perda"] for x in cs if x["estacao"] == e["nome"]) for e in est}
        med = {n: v[len(v) // 2] for n, v in med.items()}
        o.append(linha_matriz(k, matriz([{**x, "perda": x["perda"] - med[x["estacao"]]} for x in cs])[0]))
        o2 = ", ".join(f"{n} {100 * v:.0f} %" for n, v in med.items())
        habitual = habitual + [f"- {k}, perda mediana: {o2}."] if k != "Milho" else [f"- {k}, perda mediana: {o2}."]
    o += [""] + habitual
    o += ["", "## 4. Escolha do indicador (milho)", "", "Correlação de postos (Spearman) com a perda estimada, média das estações. Mais perto de 1 é melhor.", "", "| Indicador | Correlação |", "|---|--:|"]
    def media(f):
        v = []
        for e in est:
            xs = [x for x in mi if x["estacao"] == e["nome"]]
            if len({x["perda"] for x in xs}) > 1:
                v.append(correl(postos([f(x) for x in xs]), postos([x["perda"] for x in xs])))
        return num(sum(v) / len(v), 2)
    o += [f"| Chuva do período ÷ normal (usado) | {media(lambda x: -x['indice'])} |", f"| Maior sequência de dias secos | {media(lambda x: x['cdd'])} |"]

    o += ["", "## 5. Níveis de severidade (milho, só seca)", "", "Diferença média entre a percentagem paga e a perda estimada, nas campanhas com pagamento ou com perda relevante.", "", "| Desenho | Diferença média (pontos) |", "|---|--:|"]
    rel = [x for x in mi if not x["nivel"].startswith("Excesso") and (x["pago"] or x["perda"] >= PERDA_MIN)]
    for nome, f in (("Três níveis: 25 / 50 / 100 % (usado)", lambda x: x["pago"]), ("Um só nível: 100 % abaixo de 75 % da normal", lambda x: 1.0 if x["indice"] < 75 else 0.0),
                    ("Um só nível: 100 % abaixo de 45 % da normal", lambda x: 1.0 if x["indice"] < 45 else 0.0)):
        o.append(f"| {nome} | {num(100 * sum(abs(f(x) - x['perda']) for x in rel) / len(rel))} |")

    ch = Chirps()
    o += ["", "## 6. Distância entre a lavra e a estação (CHIRPS, milho)", "", "A mesma fonte nos dois sítios, para isolar o efeito da distância. O satélite suaviza a chuva: a diferença real tende a ser maior.", "",
          "| Distância | Pares lavra-campanha | Nível diferente | Estação paga, lavra não | Lavra pagaria, estação não | Diferença média do índice (pontos) |", "|---|--:|--:|--:|--:|--:|"]
    for a, b in ((3, 7), (8, 12), (13, 17), (17, 20), (25, 35), (45, 55)):
        n = dif = so_est = so_lav = 0
        soma = 0.0
        for e in est:
            l0, k0 = ch.celula(e["lat"], e["lon"])
            _, ref = indices(ch.milho(l0, k0))
            for l in range(max(0, l0 - 12), min(ch.c["linhas"], l0 + 13)):
                for k in range(max(0, k0 - 12), min(ch.c["colunas"], k0 + 13)):
                    d = math.hypot((l - l0) * 5.56, (k - k0) * 5.56 * math.cos(math.radians(e["lat"])))
                    if not a <= d < b:
                        continue
                    t = ch.milho(l, k)
                    if not any(v is not None for an, v in t.items() if an in NORMAL):
                        continue          # célula no mar
                    _, lav = indices(t)
                    for an in ref.keys() & lav.keys():
                        i = ref[an]
                        p, q = nivel(i), nivel(lav[an])
                        n += 1
                        dif += p[1] != q[1]
                        so_est += p[0] > 0 and q[0] == 0
                        so_lav += p[0] == 0 and q[0] > 0
                        soma += abs(i - lav[an])
        o.append(f"| {a} a {b} km | {n} | {pct(dif, n)} | {pct(so_est, n)} | {pct(so_lav, n)} | {num(soma / n)} |")

    A, B = (next(e for e in est if e["nome"] == n) for n in ("Cela_Bambuca", "Cela_EEAC"))
    ia, ib = ({x["ano"]: x for x in mi if x["estacao"] == e["nome"]} for e in (A, B))
    com = sorted(set(ia) & set(ib))
    difs = [abs(ia[a]["indice"] - ib[a]["indice"]) for a in com]
    o += ["", "## 7. Duas estações medidas, lado a lado", "",
          f"Cela-Bambuca e Cela-EEAC, a {num(km(A['lat'], A['lon'], B['lat'], B['lon']))} km: {len(com)} campanhas comuns; nível diferente em {sum(ia[a]['nivel'] != ib[a]['nivel'] for a in com)}; "
          f"diferença média do índice {num(sum(difs) / len(difs))} pontos, máxima {num(max(difs))}; {sum(d >= 10 for d in difs)} campanhas com 10 pontos ou mais (iriam ao Operador).", "",
          "| Campanha | Bambuca: índice | Nível | EEAC: índice | Nível |", "|---|--:|---|--:|---|"]
    o += [f"| {ia[a]['campanha']} | {num(ia[a]['indice'])} | {ia[a]['nivel']} | {num(ib[a]['indice'])} | {ib[a]['nivel']} |" for a in com if ia[a]["nivel"] != ib[a]["nivel"]]

    def lista(titulo, xs):
        r = ["", titulo, "", "| Estação | Campanha | Índice | Nível | Paga | Perda estimada |", "|---|---|--:|---|--:|--:|"]
        return r + [f"| {x['estacao']} | {x['campanha']} | {num(x['indice'])} | {x['nivel']} | {100 * x['pago']:.0f} % | {100 * x['perda']:.0f} % |" for x in xs]
    so = [x for x in mi if not x["nivel"].startswith("Excesso")]
    o += ["", "## 8. Casos reais de chuva (milho)"]
    o += lista("**Pagou e houve perda**", sorted((x for x in so if x["pago"] and x["perda"] >= PERDA_MIN), key=lambda x: -x["perda"])[:5])
    o += lista("**Pagou sem perda relevante**", sorted((x for x in so if x["pago"] and x["perda"] < PERDA_MIN), key=lambda x: x["perda"])[:5])
    o += lista("**Perda relevante sem pagamento**", sorted((x for x in so if not x["pago"] and x["perda"] >= PERDA_MIN), key=lambda x: -x["perda"])[:5])

    SAIDA.mkdir(exist_ok=True)
    (SAIDA / "risco-base-resultados.md").write_text("\n".join(o) + "\n", encoding="utf-8")
    with (SAIDA / "risco-base-campanhas.csv").open("w", encoding="utf-8", newline="") as f:
        w = csv.writer(f)
        w.writerow(["estacao", "cultura", "campanha", "normal_mm", "indice_pct", "nivel", "pago_pct", "perda_estimada_pct", "dias_secos_seguidos"])
        w.writerows([x["estacao"], x["cultura"], x["campanha"], round(x["normal"], 1), round(x["indice"], 1), x["nivel"], round(100 * x["pago"]), round(100 * x["perda"], 1), x["cdd"]] for x in tudo)
    print("\n".join(o))


if __name__ == "__main__":
    main()
