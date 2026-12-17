"""Testes das funções puras de extrair_chuva.py (só biblioteca padrão; sem rede). Correr: python3 -m unittest -v tools/test_extrair_chuva.py"""
import json
import sys
import tempfile
import unittest
from datetime import date, datetime, timedelta, timezone
from decimal import Decimal
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import extrair_chuva as ec  # noqa: E402

UTC = timezone.utc


def serie_acumulada(dia_inicio: date, chuva_horaria_m: list[float]) -> dict:
    """Constrói a série tal como o ERA5-Land a publica: acumulada desde as 00 UTC, o passo das 00 UTC fecha o dia anterior."""
    horas, acc = {}, 0.0
    t0 = datetime(dia_inicio.year, dia_inicio.month, dia_inicio.day, tzinfo=UTC)
    for k, h in enumerate(chuva_horaria_m, start=1):
        t = t0 + timedelta(hours=k)
        if t.hour == 1:
            acc = 0.0
        acc += h
        horas[t] = acc
    return horas


class Celula(unittest.TestCase):
    def test_igual_ao_backend(self):
        # FonteChuva.Celula(-14.9177, 13.4925, 0.05) → "CHIRPS:-14.925:13.475" (código usado nos testes do backend)
        self.assertEqual(ec.celula(-14.9177, 13.4925, 0.05, "CHIRPS:"), "CHIRPS:-14.925:13.475")


class Pentadas(unittest.TestCase):
    def test_seis_por_mes_e_ultima_ate_ao_fim(self):
        p = ec.pentadas(date(2024, 2, 1), date(2024, 2, 29))
        self.assertEqual(len(p), 6)
        self.assertEqual((p[0][3], p[0][4]), (date(2024, 2, 1), date(2024, 2, 5)))
        self.assertEqual((p[5][3], p[5][4]), (date(2024, 2, 26), date(2024, 2, 29)))

    def test_so_pentadas_inteiras(self):
        p = ec.pentadas(date(2024, 1, 3), date(2024, 1, 20))
        self.assertEqual([x[2] for x in p], [2, 3, 4])

    def test_ano_inteiro(self):
        self.assertEqual(len(ec.pentadas(date(1981, 1, 1), date(1981, 12, 31))), 72)


class ValorValido(unittest.TestCase):
    def test_codigo_de_falta_e_negativo_sao_em_falta(self):
        self.assertIsNone(ec.valor_valido(-9999.0, [-9999.0], 0.0))
        self.assertIsNone(ec.valor_valido(-0.5, [-9999.0], 0.0))
        self.assertIsNone(ec.valor_valido(float("nan"), [-9999.0], 0.0))

    def test_zero_e_zero(self):
        self.assertEqual(ec.valor_valido(0.0, [-9999.0], 0.0), 0.0)


class FormatarMm(unittest.TestCase):
    def test_metade_para_cima_so_no_fim(self):
        self.assertEqual(ec.formatar_mm(Decimal("12.34565"), 4), "12.3457")
        self.assertEqual(ec.formatar_mm(Decimal("0.00005"), 4), "0.0001")

    def test_em_falta_e_celula_vazia(self):
        self.assertEqual(ec.formatar_mm(None, 4), "")

    def test_float32_sem_ruido(self):
        self.assertEqual(ec.para_decimal(12.80296), Decimal("12.80296"))


class Desacumular(unittest.TestCase):
    def test_dia_e_o_passo_das_00_utc_seguinte(self):
        # 2 dias; dia 1: 1 mm às 03 UTC e 2 mm às 24 (00 UTC do dia 2); dia 2: 0,5 mm às 01 UTC.
        h1 = [0.0] * 24
        h1[2], h1[23] = 0.001, 0.002
        h2 = [0.0] * 24
        h2[0] = 0.0005
        horas = serie_acumulada(date(2024, 1, 1), h1 + h2)
        r = ec.desacumular_era5(horas, date(2024, 1, 1), date(2024, 1, 2), 0, Decimal(1000), 1e-5)
        self.assertEqual(r.diario_mm[date(2024, 1, 1)], Decimal("3.000"))
        self.assertEqual(r.diario_mm[date(2024, 1, 2)], Decimal("0.5000"))
        # Prova da regra: o total do dia 1 é o valor acumulado às 00 UTC do dia 2.
        self.assertAlmostEqual(horas[datetime(2024, 1, 2, tzinfo=UTC)] * 1000, 3.0)

    def test_inicio_do_dia_desviado(self):
        # Dia de observação a começar às 06 UTC: a chuva das 03 UTC do dia 2 conta no dia 1.
        h = [0.0] * 48
        h[26] = 0.004  # termina às 03 UTC do dia 2
        horas = serie_acumulada(date(2024, 1, 1), h + [0.0] * 24)
        r = ec.desacumular_era5(horas, date(2024, 1, 1), date(2024, 1, 2), 6, Decimal(1000), 1e-5)
        self.assertEqual(ec.formatar_mm(r.diario_mm[date(2024, 1, 1)], 4), "4.0000")
        self.assertEqual(ec.formatar_mm(r.diario_mm[date(2024, 1, 2)], 4), "0.0000")

    def test_hora_em_falta_deixa_o_dia_em_falta(self):
        horas = serie_acumulada(date(2024, 1, 1), [0.001] * 24)
        del horas[datetime(2024, 1, 1, 12, tzinfo=UTC)]
        r = ec.desacumular_era5(horas, date(2024, 1, 1), date(2024, 1, 1), 0, Decimal(1000), 1e-5)
        self.assertIsNone(r.diario_mm[date(2024, 1, 1)])

    def test_ruido_negativo_anulado_e_contado(self):
        horas = serie_acumulada(date(2024, 1, 1), [0.0] * 24)
        horas[datetime(2024, 1, 1, 5, tzinfo=UTC)] = -1e-7
        r = ec.desacumular_era5(horas, date(2024, 1, 1), date(2024, 1, 1), 0, Decimal(1000), 1e-5)
        self.assertEqual(r.negativos_anulados, 1)
        self.assertEqual(ec.formatar_mm(r.diario_mm[date(2024, 1, 1)], 4), "0.0000")

    def test_serie_nao_acumulada_e_recusada(self):
        # Valores horários já desacumulados: descem a meio do dia → não é a série acumulada esperada.
        horas = {datetime(2024, 1, 1, k, tzinfo=UTC): (0.003 if k == 3 else 0.0) for k in range(1, 24)}
        with self.assertRaises(ec.ErroExtracao) as e:
            ec.desacumular_era5(horas, date(2024, 1, 1), date(2024, 1, 1), 0, Decimal(1000), 1e-5)
        self.assertEqual(e.exception.codigo, "NAO_ACUMULADO")


class LerCsvEra5(unittest.TestCase):
    F = {"colunas_tempo": ["valid_time", "time"], "colunas_valor": ["tp"]}

    def test_le_csv_com_coordenadas(self):
        txt = "valid_time,tp,latitude,longitude\n2024-01-01 01:00:00,0.001,-14.9,13.5\n2024-01-01 02:00:00,0.002,-14.9,13.5\n"
        horas, grelha = ec._ler_csv_era5(txt.encode(), self.F)
        self.assertEqual(horas[datetime(2024, 1, 1, 2, tzinfo=UTC)], 0.002)
        self.assertEqual(grelha, (-14.9, 13.5))

    def test_colunas_desconhecidas(self):
        with self.assertRaises(ec.ErroExtracao):
            ec._ler_csv_era5(b"quando,chuva\n2024-01-01,1\n", self.F)


class EscreverCsv(unittest.TestCase):
    def test_cabecalho_primeiro_comentarios_depois_e_divisao(self):
        obs = [ec.Observacao("CHIRPS", "CHIRPS:-14.925:13.475", date(2024, 1, 1), date(2024, 1, 5),
                             Decimal("12.80296") if i % 2 else None, "v3.0-final") for i in range(5)]
        partes = ec.dividir(obs, 2)
        self.assertEqual([len(p) for p in partes], [2, 2, 1])
        with tempfile.TemporaryDirectory() as d:
            p = Path(d) / "x.csv"
            sha = ec.escrever_csv(p, ["fonte", "local", "inicio", "fim", "mm", "versao"],
                                  ["licença dos dados: CC BY 4.0"], partes[0], 4)
            linhas = p.read_text(encoding="utf-8").splitlines()
            self.assertEqual(linhas[0], "fonte,local,inicio,fim,mm,versao")
            self.assertTrue(linhas[1].startswith("# licença dos dados: CC BY 4.0"))
            self.assertEqual(linhas[2], "CHIRPS,CHIRPS:-14.925:13.475,2024-01-01,2024-01-05,,v3.0-final")
            self.assertEqual(linhas[3], "CHIRPS,CHIRPS:-14.925:13.475,2024-01-01,2024-01-05,12.8030,v3.0-final")
            self.assertEqual(len(sha), 64)


class Configuracao(unittest.TestCase):
    def test_config_tem_licenca_e_pontos(self):
        cfg = json.loads((Path(__file__).resolve().parent / "extrair_chuva.json").read_text(encoding="utf-8"))
        for chave, f in cfg["fontes"].items():
            self.assertIn("CC BY 4.0", f["licenca"], chave)
            self.assertLessEqual(len(f.get("versao", f.get("versao_final", ""))), 40)
        self.assertEqual(sum(p["tipo"] == "regiao" for p in cfg["pontos"]), 7)
        self.assertEqual(sum(p["tipo"] == "teste" for p in cfg["pontos"]), 3)
        self.assertEqual(set(ec.EXTRACTORES), set(cfg["fontes"]))


class ChirpsOffline(unittest.TestCase):
    """Fecho dos dados (D6): CHIRPS offline com fixture sintética (sem GDAL nem rede)."""

    class _Raster:
        def __init__(self, valores):
            self.valores = valores
        def __enter__(self):
            return self
        def __exit__(self, *a):
            return False
        def sample(self, coords):
            return [[self.valores[i]] for i, _ in enumerate(coords)]

    def test_le_as_pentadas_da_pasta_e_falta_fica_sem_linha(self):
        cfg = json.loads((ec.AQUI / "extrair_chuva.json").read_text(encoding="utf-8"))
        f = cfg["fontes"]["chirps"]
        with tempfile.TemporaryDirectory() as d:
            pasta = Path(d)
            (pasta / "final").mkdir()
            (pasta / "final" / f["padrao_ficheiro"].format(ano=2025, mes=1, pentada=1)).write_bytes(b"tif sintetico 1")
            (pasta / f["padrao_ficheiro"].format(ano=2025, mes=1, pentada=2)).write_bytes(b"tif sintetico 2")
            pontos = ec.carregar_pontos(cfg, {"R1"}, [{"id": "EST-LUB", "tipo": "estacao", "nome": "Lubango", "lat": -14.92,
                                                       "lon": 13.49, "metodo": "estação"}])
            ctx = ec.Contexto(cfg, pontos, date(2025, 1, 1), date(2025, 1, 15), pasta, False, False, False, lambda m: None, pasta)
            valores = {"1": [12.5, -9999.0], "2": [0.0, 3.25]}
            abrir = lambda caminho: self._Raster(valores[caminho.rsplit(".", 2)[-2]])
            ex = ec.extrair_chirps_local(ctx, f, abrir)
        self.assertEqual(4, len(ex.observacoes))                 # 2 pêntadas × 2 pontos; a 3.ª não tem ficheiro
        self.assertEqual(Decimal("12.5"), ex.observacoes[0].mm)
        self.assertIsNone(ex.observacoes[1].mm)                  # -9999 = em falta, nunca zero
        self.assertEqual(Decimal("0"), ex.observacoes[2].mm)
        self.assertTrue(any("origemDados: real" in n for n in ex.notas))
        self.assertTrue(any("1 pêntadas sem ficheiro" in n for n in ex.notas))

    def test_pasta_inexistente_e_erro(self):
        cfg = json.loads((ec.AQUI / "extrair_chuva.json").read_text(encoding="utf-8"))
        ctx = ec.Contexto(cfg, ec.carregar_pontos(cfg, {"R1"}), date(2025, 1, 1), date(2025, 1, 5), Path("."), False, False, False,
                          lambda m: None, Path("/nao/existe"))
        with self.assertRaises(ec.ErroExtracao):
            ec.extrair_chirps_local(ctx, cfg["fontes"]["chirps"], lambda c: None)


if __name__ == "__main__":
    unittest.main()
