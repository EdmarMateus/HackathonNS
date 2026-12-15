#!/usr/bin/env python3
"""
verificar_segredos.py: procura segredos (chaves, tokens, palavras-passe, connection strings) no código e no histórico git.

As regras estão em tools/verificar_segredos.json (regra nova = nova entrada lá, nunca no código). Só biblioteca padrão.
Nunca escreve o segredo por inteiro: mostra os primeiros 4 caracteres e o comprimento.

Uso (na raiz do repositório):
  python3 tools/verificar_segredos.py                 # ficheiros seguidos pelo git (árvore de trabalho)
  python3 tools/verificar_segredos.py --historico     # também todas as versões de todos os commits (git log -p --all)
  python3 tools/verificar_segredos.py --json          # resultado em JSON

Para aceitar uma linha (exemplo de documentação, valor falso): acrescentar o comentário "verificar-segredos: ignorar".
Código de saída: 0 sem achados, 1 com achados, 2 erro de utilização.
"""
from __future__ import annotations

import argparse
import fnmatch
import json
import re
import subprocess
import sys
from dataclasses import asdict, dataclass
from pathlib import Path

CONFIG_POR_OMISSAO = Path(__file__).resolve().parent / "verificar_segredos.json"


@dataclass(frozen=True)
class Regra:
    codigo: str
    descricao: str
    padrao: re.Pattern
    grupo: int


@dataclass(frozen=True)
class Achado:
    codigo: str
    descricao: str
    ficheiro: str
    linha: int
    commit: str | None
    amostra: str


@dataclass(frozen=True)
class Config:
    regras: list[Regra]
    valores_ignorados: frozenset[str]
    valores_exemplo: tuple[str, ...]
    caminhos_ignorados: list[str]
    marcador: str


def carregar_config(caminho: Path) -> Config:
    dados = json.loads(caminho.read_text(encoding="utf-8"))
    regras = [Regra(r["codigo"], r["descricao"], re.compile(r["padrao"]), int(r.get("grupo", 0))) for r in dados["regras"]]
    return Config(regras, frozenset(v.lower() for v in dados.get("valores_ignorados", [])),
                  tuple(v.lower() for v in dados.get("valores_exemplo_contem", [])),
                  list(dados.get("caminhos_ignorados", [])), dados.get("marcador_ignorar_linha", "verificar-segredos: ignorar"))


def mascarar(valor: str) -> str:
    """Nunca o segredo inteiro: 4 primeiros caracteres e o comprimento."""
    return f"{valor[:4]}… ({len(valor)} caracteres)" if len(valor) > 4 else f"*** ({len(valor)} caracteres)"


def caminho_ignorado(caminho: str, padroes: list[str]) -> bool:
    c = caminho.replace("\\", "/")
    for p in padroes:
        if fnmatch.fnmatchcase(c, p):
            return True
        # "**/x/**" também apanha "x/..." na raiz
        if p.startswith("**/") and fnmatch.fnmatchcase(c, p[3:]):
            return True
    return False


def procurar_linha(texto: str, config: Config) -> list[tuple[Regra, str]]:
    if config.marcador in texto:
        return []
    achados = []
    for regra in config.regras:
        for m in regra.padrao.finditer(texto):
            valor = m.group(regra.grupo) if regra.grupo <= (m.re.groups or 0) else m.group(0)
            if valor is None or valor.lower() in config.valores_ignorados or any(e in valor.lower() for e in config.valores_exemplo):
                continue
            achados.append((regra, valor))
    return achados


def procurar_texto(texto: str, ficheiro: str, config: Config, commit: str | None = None) -> list[Achado]:
    resultado = []
    for n, linha in enumerate(texto.splitlines(), start=1):
        for regra, valor in procurar_linha(linha, config):
            resultado.append(Achado(regra.codigo, regra.descricao, ficheiro, n, commit, mascarar(valor)))
    return resultado


def git(*args: str, raiz: Path) -> str:
    return subprocess.run(["git", *args], cwd=raiz, check=True, capture_output=True, text=True, errors="replace").stdout


def arvore_de_trabalho(raiz: Path, config: Config) -> list[Achado]:
    achados = []
    for ficheiro in git("ls-files", "-z", raiz=raiz).split("\0"):
        if not ficheiro or caminho_ignorado(ficheiro, config.caminhos_ignorados):
            continue
        caminho = raiz / ficheiro
        try:
            dados = caminho.read_bytes()
        except OSError:
            continue
        if b"\0" in dados[:8000]:  # binário
            continue
        achados += procurar_texto(dados.decode("utf-8", errors="replace"), ficheiro, config)
    return achados


def historico(raiz: Path, config: Config) -> list[Achado]:
    """Linhas acrescentadas em todos os commits de todas as branches (o que foi apagado depois continua no histórico)."""
    saida = git("log", "--all", "-p", "--no-color", "--no-ext-diff", "--unified=0", "--format=commit %H", raiz=raiz)
    achados, vistos = [], set()
    commit, ficheiro, linha = None, None, 0
    for texto in saida.splitlines():
        if texto.startswith("commit "):
            commit = texto[7:19]
        elif texto.startswith("+++ "):
            ficheiro = texto[6:] if texto.startswith("+++ b/") else None
        elif texto.startswith("@@"):
            m = re.search(r"\+(\d+)", texto)
            linha = int(m.group(1)) if m else 0
        elif texto.startswith("+") and ficheiro and not caminho_ignorado(ficheiro, config.caminhos_ignorados):
            for regra, valor in procurar_linha(texto[1:], config):
                chave = (regra.codigo, ficheiro, valor)
                if chave not in vistos:  # o mesmo segredo em vários commits conta uma vez (o primeiro a aparecer no log)
                    vistos.add(chave)
                    achados.append(Achado(regra.codigo, regra.descricao, ficheiro, linha, commit, mascarar(valor)))
            linha += 1
    return achados


def main(argv: list[str] | None = None) -> int:
    p = argparse.ArgumentParser(description="Procura segredos no código e no histórico git.")
    p.add_argument("--historico", action="store_true", help="procurar também em todos os commits (git log -p --all)")
    p.add_argument("--json", action="store_true", help="escrever o resultado em JSON")
    p.add_argument("--config", type=Path, default=CONFIG_POR_OMISSAO)
    p.add_argument("--raiz", type=Path, default=None, help="raiz do repositório (por omissão: a do git)")
    a = p.parse_args(argv)

    try:
        raiz = a.raiz or Path(git("rev-parse", "--show-toplevel", raiz=Path.cwd()).strip())
        config = carregar_config(a.config)
        achados = arvore_de_trabalho(raiz, config)
        if a.historico:
            achados += historico(raiz, config)
    except (subprocess.CalledProcessError, FileNotFoundError, json.JSONDecodeError, re.error) as e:
        print(f"erro: {e}", file=sys.stderr)
        return 2

    if a.json:
        print(json.dumps([asdict(x) for x in achados], ensure_ascii=False, indent=2))
    elif not achados:
        print("Sem segredos encontrados" + (" (árvore de trabalho e histórico)." if a.historico else " (árvore de trabalho)."))
    else:
        for x in achados:
            onde = f"{x.ficheiro}:{x.linha}" + (f" (commit {x.commit})" if x.commit else "")
            print(f"{x.codigo:24} {onde}  {x.amostra}  [{x.descricao}]")
        print(f"\n{len(achados)} achado(s). Se for um falso positivo, acrescente 'verificar-segredos: ignorar' à linha.")
    return 1 if achados else 0


if __name__ == "__main__":
    sys.exit(main())
