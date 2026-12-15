"""Testes de verificar_segredos.py (só biblioteca padrão). Correr: python3 -m unittest -v tools/test_verificar_segredos.py"""
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import verificar_segredos as vs  # noqa: E402

CONFIG = vs.carregar_config(vs.CONFIG_POR_OMISSAO)
# Valores falsos montados aos bocados, para este ficheiro não ter segredos inteiros.
JWT = "eyJ" + "hbGciOiJIUzI1NiJ9" + ".eyJ" + "zdWIiOiIxMjM0NTYifQ" + ".abcdefghijklmnop"
GH = "ghp_" + "a" * 36


def codigos(texto: str) -> list[str]:
    return [a.codigo for a in vs.procurar_texto(texto, "x.cs", CONFIG)]


class Regras(unittest.TestCase):
    def test_encontra_os_tipos_principais(self):
        self.assertIn("JWT", codigos(f"var t = \"{JWT}\";"))
        self.assertIn("GITHUB_TOKEN", codigos(GH))
        self.assertIn("CHAVE_PRIVADA", codigos("-----BEGIN " + "PRIVATE KEY-----"))
        self.assertIn("URL_COM_PALAVRA_PASSE", codigos("postgres://utilizador:" + "MuitoSecreta1" + "@host/db"))
        self.assertIn("CONNECTION_STRING", codigos("Host=h;Username=u;Password=" + "Segredo123;"))
        self.assertIn("SEGREDO_EM_CONFIGURACAO", codigos('"ChaveAssinatura": "' + "b" * 40 + '"'))

    def test_valores_falsos_e_variaveis_nao_contam(self):
        self.assertEqual([], codigos('"ConnectionStrings:Default", "Host=nao-usado;Database=nao-usado"'))
        self.assertEqual([], codigos('export ConnectionStrings__Default=\'<a tua ligação>\''))
        self.assertEqual([], codigos('"PalavraPasse": "${DEMO_PALAVRA_PASSE}"'))
        self.assertEqual([], codigos("Autenticacao__ChaveAssinatura"))
        self.assertEqual([], codigos("            Password = Uri.UnescapeDataString(credentials[1]),"))
        self.assertEqual([], codigos("Username=${POSTGRES_USER};Password=${POSTGRES_PASSWORD}"))
        self.assertEqual([], codigos("Username=cadelabs;Password=local-demo-change-me'"))
        self.assertEqual([], codigos('"senha":"mudar-esta-senha-123"'))

    def test_marcador_ignora_a_linha(self):
        self.assertEqual([], codigos(f"{GH}  // verificar-segredos: ignorar"))

    def test_nunca_mostra_o_segredo_inteiro(self):
        achado = vs.procurar_texto(GH, "x", CONFIG)[0]
        self.assertNotIn(GH, achado.amostra)
        self.assertTrue(achado.amostra.startswith("ghp_"))

    def test_caminhos_ignorados(self):
        self.assertTrue(vs.caminho_ignorado("front/node_modules/a/b.js", CONFIG.caminhos_ignorados))
        self.assertTrue(vs.caminho_ignorado("Backend/src/CadeLabs.Api/bin/Debug/x.json", CONFIG.caminhos_ignorados))
        self.assertTrue(vs.caminho_ignorado("Backend/tests/CadeLabs.Tests/ContasTests.cs", CONFIG.caminhos_ignorados))
        self.assertFalse(vs.caminho_ignorado("Backend/src/CadeLabs.Api/appsettings.json", CONFIG.caminhos_ignorados))


class Repositorio(unittest.TestCase):
    def test_historico_encontra_o_que_ja_foi_apagado(self):
        with tempfile.TemporaryDirectory() as d:
            raiz = Path(d)

            def git(*a):
                subprocess.run(["git", *a], cwd=raiz, check=True, capture_output=True)

            git("init", "-q")
            git("config", "user.email", "teste@exemplo.invalid")
            git("config", "user.name", "Teste")
            (raiz / "config.json").write_text('{ "Token": "' + GH + '" }\n', encoding="utf-8")
            git("add", ".")
            git("commit", "-qm", "com segredo")
            (raiz / "config.json").write_text('{ "Token": "" }\n', encoding="utf-8")
            git("commit", "-qam", "sem segredo")

            self.assertEqual([], vs.arvore_de_trabalho(raiz, CONFIG))
            historico = vs.historico(raiz, CONFIG)
            self.assertEqual({"GITHUB_TOKEN", "SEGREDO_EM_CONFIGURACAO"}, {a.codigo for a in historico})
            self.assertTrue(all(a.ficheiro == "config.json" and a.commit for a in historico))
            self.assertEqual(1, vs.main(["--raiz", str(raiz), "--historico"]))
            self.assertEqual(0, vs.main(["--raiz", str(raiz)]))


if __name__ == "__main__":
    unittest.main()
