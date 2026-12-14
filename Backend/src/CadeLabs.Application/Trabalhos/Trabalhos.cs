using System.Text.Json;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Trabalhos;

/// <summary>Progresso e cancelamento, do ponto de vista de quem executa.</summary>
public interface IProgressoTrabalho
{
    /// <summary>Grava percentagem e mensagem (noutra ligação, fora da transacção do executor).</summary>
    Task ReportarAsync(int percentagem, string mensagem, CancellationToken ct);
}

/// <summary>Executa um tipo de trabalho. Tem de ser idempotente: repetir não pode duplicar dados.</summary>
public interface IExecutorTrabalho
{
    TipoTrabalho Tipo { get; }
    /// <summary>Devolve o resultado (serializado para ResultadoJson). Excepções de validação não se repetem; as outras sim.</summary>
    Task<object?> ExecutarAsync(TrabalhoSegundoPlano trabalho, IProgressoTrabalho progresso, CancellationToken ct);
}

/// <summary>Estado do worker deste processo, para /health/ready.</summary>
public interface IEstadoWorker
{
    bool Activo { get; }
    DateTime? UltimoCicloUtc { get; }
    int EmCurso { get; }
}

public static class EsperaCrescente
{
    /// <summary>Espera antes da tentativa seguinte, depois de falhar a tentativa n (n ≥ 1): base × 2^(n−1), limitada ao máximo.</summary>
    public static TimeSpan Calcular(int tentativa, int baseSegundos, int maximoSegundos)
    {
        var n = Math.Clamp(tentativa, 1, 30);
        var segundos = Math.Min((double)baseSegundos * Math.Pow(2, n - 1), maximoSegundos);
        return TimeSpan.FromSeconds(Math.Max(segundos, 0));
    }
}

public static class EntradaTrabalho
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    public static string Serializar(object? valor) => JsonSerializer.Serialize(valor, Json);
    public static T Ler<T>(TrabalhoSegundoPlano t) => JsonSerializer.Deserialize<T>(t.EntradaJson, Json)
        ?? throw new InvalidOperationException($"Entrada do trabalho {t.Id} ilegível.");
}

/// <summary>Entrada do trabalho de importação em massa: o ficheiro já guardado (pelo hash), em quarentena.</summary>
public record EntradaImportacao(string HashFicheiro, string NomeFicheiro);

/// <summary>Entrada dos recálculos: tudo, ou só uma fonte e/ou um local.</summary>
public record EntradaRecalculo(Guid? FonteDadosId, Guid? LocalObservacaoId);

/// <summary>Entrada dos trabalhos de pacote (validar, aceitar).</summary>
public record EntradaPacote(Guid PacoteId);
