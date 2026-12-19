from datetime import date
from decimal import Decimal

import pytest

import chirps_cog
import inamet_prep as p


def test_falta_nunca_e_zero_e_quarentena():
    d = date(2020, 1, 1)
    assert (p.classificar(d, "").mm, p.classificar(d, "").flag) == (None, p.FALTA)
    assert p.classificar(d, "-999").flag == p.FALTA
    assert (p.classificar(d, "0").mm, p.classificar(d, "0").flag) == (Decimal(0), p.OK)
    assert p.classificar(d, "300").flag == p.OK
    assert p.classificar(d, "300.1").flag == p.QUARENTENA
    assert p.classificar(d, "-0.5").flag == p.QUARENTENA
    assert p.classificar(d, "abc").flag == p.QUARENTENA


def test_dias_sem_linha_ficam_em_falta(tmp_path):
    f = tmp_path / "x.csv"
    f.write_text("Station Name,Lat.,Lon.,Land Id.,Alt.,Date,Precipitation,\nA,1,1,AGO,1,02/01/2020,5.1,\nA,1,1,AGO,1,2020-01-04,0.0,\n\n")
    s = p.normalizar(f, date(2020, 1, 1), date(2020, 1, 5))
    assert [x.flag for x in s] == [p.FALTA, p.OK, p.FALTA, p.OK, p.FALTA]
    assert s[1].mm == Decimal("5.1")
    assert p.maior_falha(s) == 1


def test_quarentena_nao_leva_valor_para_os_calculos():
    x = p.classificar(date(2020, 1, 1), "450")
    linha = next(p.linhas_inamet({"E": (None, [x])}, {"E": "h"}, {"E": "id"}))
    assert linha[3] is None and linha[4:6] == ("Suspeito", "Suspeita") and linha[7] == "450"


def test_versao_so_muda_com_os_ficheiros():
    assert p.versao_conjunto({"a": "1", "b": "2"}) == p.versao_conjunto({"b": "2", "a": "1"})
    assert p.versao_conjunto({"a": "1"}) != p.versao_conjunto({"a": "2"})
    assert len(p.versao_conjunto({"a": "1"})) <= 40


def test_bd_remota_recusada_por_omissao():
    p.verificar_destino("postgresql://u:p@127.0.0.1:5433/x", False)
    with pytest.raises(SystemExit):
        p.verificar_destino("postgresql://u:p@exemplo.render.com/x", False)


def test_chirps_diario_limita_os_dias():
    with pytest.raises(ValueError):
        chirps_cog.ler_dias_em_falta("E", 0, 0, [date(2020, 1, 1)] * (chirps_cog.MAX_DIAS + 1))


def test_chirps_nodata_e_none(tmp_path):
    rasterio = pytest.importorskip("rasterio")
    import numpy as np
    from rasterio.transform import from_origin
    f = tmp_path / "c.tif"
    with rasterio.open(f, "w", driver="GTiff", height=2, width=2, count=1, dtype="float32", nodata=-9999, crs="EPSG:4326",
                       transform=from_origin(13, -14, 0.05, 0.05)) as r:
        r.write(np.array([[1.5, -9999], [3, 4]], dtype="float32"), 1)
    lido = chirps_cog.ler_pixeis("x", [("a", -14.01, 13.01), ("b", -14.01, 13.06), ("fora", 10, 10)], lambda _: rasterio.open(f))
    assert lido == [("a", 1.5), ("b", None), ("fora", None)]
