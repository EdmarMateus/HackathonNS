using System.Security.Cryptography;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Api.Seguranca;

/// <summary>
/// Contas iniciais, sem variáveis obrigatórias e sem nunca falhar o arranque:
/// - Gestor inicial (se ainda não houver nenhum): da configuração Autenticacao:GestorInicial; sem ela, em
///   Development/Testing gera uma palavra-passe aleatória e escreve-a uma só vez no log; em produção não cria ninguém.
/// - Utilizadores de demonstração (um por perfil) só com Autenticacao:Demo:Activo.
/// </summary>
public class SemeadorContas(IServiceScopeFactory scopes, OpcoesContas opcoes, IHostEnvironment ambiente, ILogger<SemeadorContas> logger)
    : IHostedService
{
    public const string EmailGestorDesenvolvimento = "gestor@cadelabs.local";
    public const string DominioDemo = "demo.cadelabs.local";
    public const string NifClienteDemo = "DEMOCLIENTE1";

    public async Task StartAsync(CancellationToken ct)
    {
        try
        {
            using var scope = scopes.CreateScope();
            var sp = scope.ServiceProvider;
            var utilizadores = sp.GetRequiredService<IUtilizadorRepository>();
            var desenvolvimento = ModoDemo.Permitido(ambiente);

            await GestorInicialAsync(utilizadores, desenvolvimento, ct);
            if (opcoes.Demo.Activo)
                await DemonstracaoAsync(utilizadores, sp.GetRequiredService<IAgricultorRepository>(), desenvolvimento, ct);
            await sp.GetRequiredService<IUnitOfWork>().SaveChangesAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Sem BD ou tabela por migrar: a API arranca na mesma.
            logger.LogError("Não foi possível criar as contas iniciais ({Tipo}).", ex.GetType().Name);
        }
    }

    private async Task GestorInicialAsync(IUtilizadorRepository utilizadores, bool desenvolvimento, CancellationToken ct)
    {
        if (await utilizadores.ExistePerfilAsync(PerfilUtilizador.Gestor, ct))
            return;
        var email = PoliticaPalavraPasse.NormalizarEmail(opcoes.GestorInicial.Email);
        var palavraPasse = opcoes.GestorInicial.PalavraPasse;
        if (email.Length > 0 && !string.IsNullOrEmpty(palavraPasse))
        {
            if (PoliticaPalavraPasse.Validar(palavraPasse, email, PerfilUtilizador.Gestor, opcoes).Count > 0)
            {
                logger.LogWarning("Autenticacao:GestorInicial ignorado: a palavra-passe não cumpre a política.");
                return;
            }
            await utilizadores.AddAsync(Novo(email, "Gestor inicial", PerfilUtilizador.Gestor, null, palavraPasse), ct);
            logger.LogInformation("Gestor inicial criado a partir da configuração ({Email}).", PoliticaPalavraPasse.MascararEmail(email));
            return;
        }
        if (!desenvolvimento)
        {
            logger.LogWarning("Sem Gestor e sem Autenticacao:GestorInicial: nenhuma conta criada. Configure Autenticacao__GestorInicial__Email e __PalavraPasse.");
            return;
        }
        var gerada = Gerar();
        await utilizadores.AddAsync(Novo(EmailGestorDesenvolvimento, "Gestor (desenvolvimento)", PerfilUtilizador.Gestor, null, gerada), ct);
        // Única excepção à regra de não registar palavras-passe: desenvolvimento, uma só vez, na criação.
        logger.LogWarning("Gestor de desenvolvimento criado: {Email} / {PalavraPasse} (mostrada só agora).", EmailGestorDesenvolvimento, gerada);
    }

    private async Task DemonstracaoAsync(IUtilizadorRepository utilizadores, IAgricultorRepository agricultores, bool desenvolvimento, CancellationToken ct)
    {
        var palavraPasse = opcoes.Demo.PalavraPasse;
        var gerada = false;
        if (string.IsNullOrEmpty(palavraPasse))
        {
            if (!desenvolvimento)
            {
                logger.LogWarning("Autenticacao:Demo activo sem Autenticacao:Demo:PalavraPasse: utilizadores de demonstração não criados.");
                return;
            }
            palavraPasse = Gerar();
            gerada = true;
        }

        var criados = new List<string>();
        foreach (var perfil in Enum.GetValues<PerfilUtilizador>())
        {
            var email = $"{perfil.ToString().ToLowerInvariant()}@{DominioDemo}";
            if (await utilizadores.GetByEmailAsync(email, ct) is not null)
                continue;
            if (PoliticaPalavraPasse.Validar(palavraPasse, email, perfil, opcoes).Count > 0)
            {
                logger.LogWarning("Autenticacao:Demo:PalavraPasse não cumpre a política: utilizadores de demonstração não criados.");
                return;
            }
            Guid? agricultorId = null;
            if (perfil == PerfilUtilizador.Cliente)
            {
                var agricultor = await agricultores.GetByEmailAsync(email, ct);
                if (agricultor is null)
                {
                    agricultor = new Agricultor { Nome = "Cliente de demonstração", Email = email, Nif = NifClienteDemo };
                    await agricultores.AddAsync(agricultor, ct);
                }
                agricultorId = agricultor.Id;
            }
            await utilizadores.AddAsync(Novo(email, $"{perfil} de demonstração", perfil, agricultorId, palavraPasse), ct);
            criados.Add(email);
        }
        if (criados.Count == 0)
            return;
        if (gerada)
            logger.LogWarning("Utilizadores de demonstração criados ({Emails}) com a palavra-passe {PalavraPasse} (mostrada só agora).",
                string.Join(", ", criados.Select(PoliticaPalavraPasse.MascararEmail)), palavraPasse);
        else
            logger.LogInformation("Utilizadores de demonstração criados: {Total}.", criados.Count);
    }

    private Utilizador Novo(string email, string nome, PerfilUtilizador perfil, Guid? agricultorId, string palavraPasse) => new()
    {
        Email = email,
        NomeCompleto = nome,
        Perfil = perfil,
        AgricultorId = agricultorId,
        Estado = EstadoUtilizador.Activo,
        PasswordHash = HashPalavraPasse.Gerar(palavraPasse, opcoes.IteracoesPbkdf2)
    };

    /// <summary>18 bytes aleatórios em base64url (24 caracteres).</summary>
    private static string Gerar() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(18)).Replace('+', '-').Replace('/', '_');

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
