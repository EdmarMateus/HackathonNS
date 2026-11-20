# Convenções do CadeLabs

- Nomeia em português todos os conceitos do domínio, incluindo entidades, enums, regras, interfaces de aplicação, serviços, DTOs e testes correspondentes. Consulta `docs/GLOSSARIO.md` antes de escolher um termo.
- Mantém em inglês os termos de infraestrutura e framework quando forem nomes estabelecidos de tecnologia, por exemplo `AppDbContext`, `DependencyInjection` e `CancellationToken`.
- Mantém as dependências por camada: Domain não referencia outros projectos; Application referencia Domain; Infrastructure referencia Application e Domain; Api compõe Application e Infrastructure.
- Não cria entidades, integrações ou resultados simulados fora do âmbito pedido. Regista conteúdo ainda não implementado como pendente, sem o apresentar como funcionalidade existente.
- Preserva compatibilidade de API e dados quando uma alteração estrutural não exigir uma mudança de contrato ou migração.
