"""Testes das funções puras de risco_base.py: python3 -m unittest -v tools/test_risco_base.py"""
import sys
import unittest
from datetime import date, timedelta
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import risco_base as rb


def chuva(mm):
    return {date(2000, 10, 1) + timedelta(i): mm for i in range(250)}


class RiscoBase(unittest.TestCase):
    def test_limites_da_tabela_A5(self):
        for i, esperado in ((75, 0), (74.9, .25), (60, .25), (59.9, .5), (45, .5), (44.9, 1), (140, 0), (140.1, .25), (160, .25), (180, .5), (180.1, 1)):
            self.assertEqual(rb.nivel(i)[0], esperado, i)

    def test_periodos_da_aplicacao(self):
        # início + 10 dias de sementeira + ciclo, como em ParametrosActuariaisSeed
        for c in rb.CULTURAS.values():
            self.assertEqual(date(2001, *c["fim"]), date(2000, 11, 1) + timedelta(10 + sum(c["dias"])))

    def test_perda_extremos(self):
        c = rb.CULTURAS["Milho"]
        self.assertEqual(rb.perda(chuva(20.0), 2000, c, 650, 100), 0)
        self.assertGreater(rb.perda(chuva(0.0), 2000, c, 650, 100), 0.9)

    def test_ano_com_falhas_nao_conta_como_zero(self):
        s = chuva(5.0)
        for i in range(20):
            del s[date(2001, 1, 1) + timedelta(i)]
        self.assertIsNone(rb.acumulado(s, 2000, (3, 31)))

    def test_matriz(self):
        x = lambda n, p, l: dict(nivel=n, pago=p, perda=l)
        m, excesso = rb.matriz([x("Seca ligeira", .25, .5), x("Seca ligeira", .25, 0), x("Sem evento", 0, .5), x("Sem evento", 0, 0), x("Excesso ligeiro", .25, 0)])
        self.assertEqual((m, excesso), (dict(certo=1, indevido=1, falha=1, nada=1), 1))


if __name__ == "__main__":
    unittest.main()
