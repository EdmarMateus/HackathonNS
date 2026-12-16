#!/usr/bin/env python3
"""Recalcula em Python (Decimal) o valor de um evento de sinistro e o prémio por níveis, e compara ao cêntimo com o backend.

Uso:
  python3 tools/verificar_calculo.py evento.json            # JSON com "entradas" (EntradasJson do evento) e "valorCalculado"
  python3 tools/verificar_calculo.py --premio premio.json   # {"capital", "carregamentoPct", "niveis": [...], "premio"}

Só biblioteca padrão. Sai com código 0 se tudo bater, 1 se houver diferença.
A regra é a mesma do SinistroCalculator/PremioNiveisCalculator: pior nível atingido (chuva <= limite % da normal) paga
% do capital, nunca acima do capital restante; arredondamento metade para cima só no fim (AOA 2 casas).
"""
import json
import sys
from decimal import ROUND_HALF_UP, Decimal

CENTIMO = Decimal("0.01")


def d(x) -> Decimal:
    return Decimal(str(x))


def aoa(v: Decimal) -> Decimal:
    return v.quantize(CENTIMO, rounding=ROUND_HALF_UP)


def nivel_atingido(niveis, chuva: Decimal, normal: Decimal):
    if normal <= 0:
        return None
    pct = chuva / normal * 100
    atingidos = [n for n in niveis if pct <= d(n["limitePctNormal"])]
    return max(atingidos, key=lambda n: int(n["nivel"])) if atingidos else None


def valor_evento(e: dict) -> Decimal:
    capital = d(e["capital"])
    restante = max(Decimal(0), capital - d(e.get("capitalJaComprometido", 0)))
    n = nivel_atingido(e["niveis"], d(e["chuvaMm"]), d(e["normalMm"]))
    bruto = Decimal(0) if n is None else d(n["capitalPct"]) / 100 * capital
    return aoa(min(bruto, restante))


def premio_niveis(p: dict) -> Decimal:
    capital = d(p["capital"])
    perda = sum((d(n["probabilidadePct"]) / 100 * d(n["capitalPct"]) / 100 * capital for n in p["niveis"]), Decimal(0))
    return aoa(perda * (1 + d(p["carregamentoPct"]) / 100))


def main(argv) -> int:
    if len(argv) < 2:
        print(__doc__)
        return 2
    premio = argv[1] == "--premio"
    with open(argv[2] if premio else argv[1], encoding="utf-8") as f:
        dados = json.load(f)
    if premio:
        calculado, esperado = premio_niveis(dados), aoa(d(dados["premio"]))
    else:
        entradas = dados.get("entradas", dados)
        calculado, esperado = valor_evento(entradas), aoa(d(dados["valorCalculado"]))
    igual = calculado == esperado
    print(f"backend={esperado} python={calculado} {'IGUAL' if igual else 'DIFERENTE'}")
    return 0 if igual else 1


if __name__ == "__main__":
    sys.exit(main(sys.argv))
