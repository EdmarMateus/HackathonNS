"""Testes das funções puras de chirps_celulas.py e ggpen_prep.py (sem rede e sem ficheiros de dados)."""
import gzip
import json
import sys
import tempfile
import unittest
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
import chirps_celulas as c  # noqa: E402

try:
    import ggpen_prep as g
except ImportError:
    g = None


class RasterFalso:
    nodata = -9999.0

    def __init__(self, nl, nc):
        self.a = np.full((nl, nc), 12.34)
        self.a[0, 0], self.a[0, 1] = -9999.0, 0.0

    def __enter__(self):
        return self

    def __exit__(self, *_):
        return False

    def index(self, lon, lat):
        return 0, 0

    def read(self, banda, window):
        return self.a


class Chirps(unittest.TestCase):
    def test_falta_nunca_vira_zero(self):
        nl, nc = round((c.NORTE - c.SUL) / c.PASSO), round((c.LESTE - c.OESTE) / c.PASSO)
        a = c.ler_janela("x", abrir=lambda _: RasterFalso(nl, nc))
        self.assertEqual((a[0, 0], a[0, 1], a[1, 1]), (c.FALTA, 0, 123))

    def test_ficheiro_tem_cabecalho_e_a_versao_segue_os_dados(self):
        with tempfile.TemporaryDirectory() as d:
            f = Path(d) / "x.gz"
            dados = np.arange(24, dtype="<i2").reshape(2, 3, 4)
            v1 = c.gravar(dados, 1991, 1991, [], f)
            cab, corpo = gzip.decompress(f.read_bytes()).split(b"\n", 1)
            self.assertEqual((json.loads(cab)["linhas"], json.loads(cab)["colunas"]), (3, 4))
            self.assertTrue((np.frombuffer(corpo, "<i2").reshape(2, 3, 4) == dados).all())
            self.assertNotEqual(v1, c.gravar(dados + 1, 1991, 1991, [], f))


@unittest.skipIf(g is None, "precisa de shapely e pyproj")
class Ggpen(unittest.TestCase):
    def test_poligonos_ignora_linhas_e_vazios(self):
        from shapely.geometry import GeometryCollection, LineString, MultiPolygon, box
        mistura = GeometryCollection([LineString([(0, 0), (1, 1)]), MultiPolygon([box(0, 0, 1, 1), box(2, 2, 3, 3)])])
        self.assertEqual(len(g.poligonos(mistura)), 2)
        self.assertEqual(g.poligonos(GeometryCollection()), [])

    def test_classes_sem_maiusculas_nem_acentos(self):
        self.assertEqual(g.normalizar("  Muito  Boa "), g.normalizar("muito boa"))
        self.assertEqual(g.classes_aptas(["Muito Boa", "Boa", "Satisfatório", "Não satisfatório"]), {"muito boa", "boa"})
        self.assertEqual(g.classes_aptas(["Satisfatório", "Nao satisfatorio", None]), {"satisfatorio"})
        self.assertEqual(g.classes_aptas([None]), set())

    def test_mediana_dos_blocos_ignora_os_pixels_sem_dados(self):
        a = np.array([[0.1, 0.3, np.nan], [np.nan, 0.5, np.nan]], dtype="f4")
        r = g.mediana_blocos(a, 2)
        self.assertEqual(r.shape, (1, 2))
        self.assertAlmostEqual(float(r[0, 0]), 0.3, places=5)
        self.assertTrue(np.isnan(r[0, 1]))

    def test_utm_33s_cai_em_angola(self):
        from shapely.geometry import box
        p = g.para_wgs(box(500_000, 8_400_000, 501_000, 8_401_000)).centroid
        self.assertAlmostEqual(p.x, 15.0, places=1)
        self.assertTrue(-15 < p.y < -14)


if __name__ == "__main__":
    unittest.main()
