using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

public sealed class Apolice
{
    private Apolice() { }

    public static Apolice Criar(Guid id, Guid simulacaoId, Guid agricultorId, Guid parcelaId, Guid campanhaId,
        Guid produtoId, string numero, EstadoApoliceEnum estado, DateOnly dataInicio, DateOnly dataFim,
        DateOnly janelaInicio, DateOnly janelaFim, decimal capitalAoa, decimal premioAoa,
        string regrasSnapshotJson, string hashDocumento, DateTimeOffset emitidaEm) => new()
        {
            Id = id,
            SimulacaoId = simulacaoId,
            AgricultorId = agricultorId,
            ParcelaId = parcelaId,
            CampanhaId = campanhaId,
            ProdutoId = produtoId,
            Numero = numero,
            Estado = estado,
            DataInicio = dataInicio,
            DataFim = dataFim,
            JanelaInicio = janelaInicio,
            JanelaFim = janelaFim,
            CapitalAoa = capitalAoa,
            PremioAoa = premioAoa,
            RegrasSnapshotJson = regrasSnapshotJson,
            HashDocumento = hashDocumento,
            EmitidaEm = emitidaEm
        };

    public Guid Id { get; internal set; }
    public Guid SimulacaoId { get; internal set; }
    public Guid AgricultorId { get; internal set; }
    public Guid ParcelaId { get; internal set; }
    public Guid CampanhaId { get; internal set; }
    public Guid ProdutoId { get; internal set; }
    public string Numero { get; internal set; } = null!;
    public EstadoApoliceEnum Estado { get; internal set; }
    public DateOnly DataInicio { get; internal set; }
    public DateOnly DataFim { get; internal set; }
    public DateOnly JanelaInicio { get; internal set; }
    public DateOnly JanelaFim { get; internal set; }
    public decimal CapitalAoa { get; internal set; }
    public decimal PremioAoa { get; internal set; }
    public string RegrasSnapshotJson { get; internal set; } = null!;
    public string HashDocumento { get; internal set; } = null!;
    public DateTimeOffset EmitidaEm { get; internal set; }
}
