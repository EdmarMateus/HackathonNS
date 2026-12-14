"""Testes das funções puras de extrair_para_canonico.py (só biblioteca padrão; sem xlsx/NetCDF/GeoTIFF reais)."""
import json
import unittest
from datetime import date, datetime
from decimal import Decimal
from pathlib import Path

import extrair_para_canonico as e

AQUI = Path(__file__).resolve().parent
EXEMPLO = (AQUI / "extrair_para_canonico.exemplo.json").read_text(encoding="utf-8")


def cfg(**alteracoes):
    c = json.loads(EXEMPLO)
    c.update(alteracoes)
    return e.ler_config(json.dumps(c))


class ConverterValor(unittest.TestCase):
    def test_falta_nunca_e_zero(self):
        for bruto in (None, "", "  ", "NA", "-9999", -9999, -9999.0, "-99", float("nan")):
            self.assertIsNone(e.converter_valor(bruto, "mm", ["-9999", "-99", "NA"]), bruto)

    def test_zero_medido_e_zero(self):
        self.assertEqual(Decimal("0"), e.converter_valor("0", "mm", ["-9999"]))

    def test_polegadas_e_metros(self):
        self.assertEqual(Decimal("3.048"), e.converter_valor("0.12", "polegadas", []))
        self.assertEqual(Decimal("12.5"), e.converter_valor(0.0125, "m", []))

    def test_virgula_decimal(self):
        self.assertEqual(Decimal("12.5"), e.converter_valor("12,5", "mm", []))

    def test_negativo_sem_codigo_e_erro(self):
        with self.assertRaises(e.ErroExtracao) as c:
            e.converter_valor("-5", "mm", ["-9999"])
        self.assertEqual("VALOR_NEGATIVO", c.exception.codigo)

    def test_texto_desconhecido_e_erro(self):
        with self.assertRaises(e.ErroExtracao) as c:
            e.converter_valor("traço", "mm", ["-9999"])
        self.assertEqual("VALOR_ILEGIVEL", c.exception.codigo)


class Config(unittest.TestCase):
    def test_exemplo_e_valido(self):
        c = e.ler_config(EXEMPLO)
        self.assertEqual(("INAMET-EVENTO", "mm", 2), (c.fonte, c.unidade, len(c.pontos)))

    def test_acumulado_nao_e_aceite_aqui(self):
        with self.assertRaises(e.ErroExtracao) as c:
            cfg(unidade="acumulado_desde_00h")
        self.assertIn("mapeamento .NET", str(c.exception))

    def test_sem_pontos_e_erro(self):
        with self.assertRaises(e.ErroExtracao):
            cfg(pontos=[])


class Tabela(unittest.TestCase):
    CAB = ["Estação", "Data", "Chuva (mm)"]

    def test_linhas_e_csv_canonico(self):
        c = cfg()
        linhas = e.linhas_de_tabela(self.CAB, [
            ["LUB01", "01/11/2026", 4.0],
            ["LUB01", datetime(2026, 11, 2), "-9999"],
            ["HBO02", "01/11/2026", "12,5"],
            [None, None, None],
        ], c)
        self.assertEqual([("EVT-LUBANGO", date(2026, 11, 1), Decimal("4")), ("EVT-LUBANGO", date(2026, 11, 2), None),
                          ("EVT-HUAMBO", date(2026, 11, 1), Decimal("12.5"))], [(l.local.codigo, l.dia, l.mm) for l in linhas])
        texto = e.escrever_canonico(linhas, c, "a" * 64, ["teste"]).decode("utf-8").splitlines()
        self.assertEqual(",".join(e.COLUNAS), texto[0])
        self.assertEqual("# teste", texto[1])
        self.assertEqual("INAMET-EVENTO,entrega-2026-12,Estacao,EVT-HUAMBO,-12.7761,15.7392,,2026-11-01T00:00:00Z,2026-11-02T00:00:00Z,"
                         "Diaria,12.5,Preliminar," + "a" * 64, texto[2])
        self.assertTrue(texto[4].endswith(",Diaria,,EmFalta," + "a" * 64))

    def test_dia_repetido_com_valor_diferente_e_erro(self):
        with self.assertRaises(e.ErroExtracao) as c:
            e.linhas_de_tabela(self.CAB, [["LUB01", "01/11/2026", 4.0], ["LUB01", "01/11/2026", 5.0]], cfg())
        self.assertEqual("DIA_REPETIDO_COM_VALOR_DIFERENTE", c.exception.codigo)

    def test_estacao_sem_ponto_e_erro(self):
        with self.assertRaises(e.ErroExtracao) as c:
            e.linhas_de_tabela(self.CAB, [["XPTO", "01/11/2026", 1]], cfg())
        self.assertEqual("ESTACAO_EM_FALTA", c.exception.codigo)


class Grelha(unittest.TestCase):
    def test_indice_mais_proximo_eixo_decrescente(self):
        self.assertEqual(2, e.indice_mais_proximo([-4.0, -9.0, -14.9, -18.0], -14.9177))


if __name__ == "__main__":
    unittest.main()
