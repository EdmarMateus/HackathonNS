"""Testes de verificar_calculo.py (só biblioteca padrão). Correr: python3 -m unittest -v tools/test_verificar_calculo.py"""
import sys
import unittest
from decimal import Decimal
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import verificar_calculo as vc  # noqa: E402

NIVEIS = [
    {"nivel": 1, "limitePctNormal": 70, "capitalPct": 25, "probabilidadePct": 8},
    {"nivel": 2, "limitePctNormal": 55, "capitalPct": 50, "probabilidadePct": 5},
    {"nivel": 3, "limitePctNormal": 40, "capitalPct": 100, "probabilidadePct": 2},
]


class VerificarCalculo(unittest.TestCase):
    def test_premio_aceitacao_18200(self):
        self.assertEqual(vc.premio_niveis({"capital": 200000, "carregamentoPct": 40, "niveis": NIVEIS}), Decimal("18200.00"))

    def test_evento_nivel2_100000(self):
        e = {"capital": 200000, "capitalJaComprometido": 0, "chuvaMm": 90, "normalMm": 180, "niveis": NIVEIS}
        self.assertEqual(vc.valor_evento(e), Decimal("100000.00"))

    def test_nunca_passa_o_capital_restante(self):
        e = {"capital": 200000, "capitalJaComprometido": 150000, "chuvaMm": 10, "normalMm": 180, "niveis": NIVEIS}
        self.assertEqual(vc.valor_evento(e), Decimal("50000.00"))


if __name__ == "__main__":
    unittest.main()
