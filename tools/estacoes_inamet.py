"""As 13 estações do piloto (data/INAMET/<Província>/<Ficheiro>.csv). Coordenadas e altitude lêem-se da 1.ª linha de cada CSV."""
from __future__ import annotations

import csv
import os
from dataclasses import dataclass
from pathlib import Path

RAIZ = Path(__file__).resolve().parent.parent
DATA_DIR = Path(os.environ.get("DATA_DIR") or RAIZ / "data")

PROVINCIAS = {"Huila": "Huila", "Cuanza-Sul": "CuanzaSul", "Icolo-e-Bengo": "IcoloEBengo"}  # pasta → enum Provincia
# Ficheiro → (código, nome, município do CatalogoMunicipios). "VS" = estação virtual (série estimada, não medida).
ESTACOES = {
    "CaculoVS": ("INAMET-CALULO-VS", "INAMET Calulo (virtual)", "Calulo"),
    "Cela_Bambuca": ("INAMET-CELA-BAMBUCA", "INAMET Cela Bambuca", "Cela"),
    "Cela_EEAC": ("INAMET-CELA-EEAC", "INAMET Cela EEAC", "Cela"),
    "Gabela": ("INAMET-GABELA", "INAMET Gabela", "Gabela"),
    "MussendeVS": ("INAMET-MUSSENDE-VS", "INAMET Mussende (virtual)", "Mussende"),
    "CacondaVS": ("INAMET-CACONDA-VS", "INAMET Caconda (virtual)", "Caconda"),
    "ChipindoVS": ("INAMET-CHIPINDO-VS", "INAMET Chipindo (virtual)", "Chipindo"),
    "DongoVS": ("INAMET-DONGO-VS", "INAMET Dongo (virtual)", "Dongo"),
    "LibongueVS": ("INAMET-LIBONGUE-VS", "INAMET Libongue (virtual)", "Libongue"),
    "Mapunda": ("INAMET-MAPUNDA", "INAMET Mapunda", "Mapunda"),
    "QuipindoVS": ("INAMET-QUIPINDO-VS", "INAMET Quipindo (virtual)", "Quipindo"),
    "Quiminha": ("INAMET-QUIMINHA", "INAMET Quiminha", "Quiminha"),
    "Zango": ("INAMET-ZANGO", "INAMET Zango", "Zango"),
}


@dataclass(frozen=True)
class Estacao:
    codigo: str
    nome: str
    provincia: str
    municipio: str
    lat: float
    lon: float
    altitude: float
    virtual: bool
    ficheiro: Path


def ler_estacoes(data_dir: Path = DATA_DIR) -> list[Estacao]:
    estacoes = []
    for caminho in sorted((data_dir / "INAMET").glob("*/*.csv")):
        if caminho.stem not in ESTACOES or caminho.parent.name not in PROVINCIAS:
            raise SystemExit(f"ERRO: {caminho} não está na lista de estações do piloto (tools/estacoes_inamet.py).")
        with caminho.open(encoding="utf-8-sig", newline="") as f:
            linha = next(csv.DictReader(f))
        codigo, nome, municipio = ESTACOES[caminho.stem]
        estacoes.append(Estacao(codigo, nome, PROVINCIAS[caminho.parent.name], municipio, float(linha["Lat."]), float(linha["Lon."]),
                                float(linha["Alt."]), "virtual" in linha["Station Name"].lower(), caminho))
    return estacoes
