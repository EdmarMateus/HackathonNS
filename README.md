# CADE Labs · seguro paramétrico agrícola (Hackathon NOSSA Seguros, 3.ª edição)

Este repositório tem o código da fase de desenvolvimento do grupo CADE Labs: uma solução digital para um seguro paramétrico de colheitas (seca e excesso de chuva) em Angola.

## O que há aqui

| Pasta | Conteúdo |
|---|---|
| `Backend/` | API .NET 8 (DDD em 4 camadas, EF Core, PostgreSQL) e testes xUnit |
| `front/` | aplicação web |
| `docs/` | documentação: API, segurança, cobertura, decisões, roteiro da demonstração |
| `tools/` | scripts: `gerar-openapi.sh`, `demo.http`, extracção e verificação de dados |

## Arrancar a API localmente

```bash
cd Backend
dotnet run --project src/CadeLabs.Api   # http://localhost:5003, Swagger em /swagger em Development
```

Precisa de um PostgreSQL: `ConnectionStrings:Default` local (por `dotnet user-secrets`) ou `DATABASE_URL` (Render). Não há segredos no código.

## Testes

```bash
cd Backend
export DOTNET_ROOT=/usr/lib/dotnet PATH=/usr/lib/dotnet:$PATH   # .NET 8; não usar DOTNET_ROLL_FORWARD=Major
dotnet test
```

## Documentação

- `docs/API.md`: endpoints, com exemplos (as secções do fim listam o que mudou em cada entrega).
- `docs/openapi.json`: contrato gerado a partir do Swagger (`tools/gerar-openapi.sh`).
- `docs/front/guia-integracao.md`: autenticação, catálogos, ecrãs por perfil, erros e avisos.
- `docs/seguranca.md`: perfis, políticas e acessos por endpoint.
- `docs/cobertura.md`: cobertura por província e o que falta para vender.
- `docs/roteiro-demo.md` e `tools/demo.http`: a demonstração passo a passo.
- `docs/datasets-nossa.md`: dados entregues pela NOSSA e perguntas em aberto.
- `docs/PENDENCIAS.md` e `docs/FECHO.md`: o que ficou por fazer e as decisões do fecho.

## Implantação

O `render.yaml` define a base e duas APIs: dev (branch `dev`) e prod (branch `main`). As duas partilham a base e aplicam as migrações no arranque, por isso as migrações têm de ser só aditivas.
