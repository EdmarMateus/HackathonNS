using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Interfaces;

/// <summary>Criação de casos e de entradas na linha do tempo (usado pelo motor, pelas indemnizações e pelo serviço de casos).</summary>
public interface ICasoRegisto
{
    Task<Caso> AbrirAsync(Guid agricultorId, Guid? apoliceId, TipoCaso tipo, PrioridadeCaso prioridade, OrigemCaso origem,
        string assunto, string descricao, string autor, PerfilActor perfil, CancellationToken ct);

    /// <summary>Abre um caso automático se ainda não houver um aberto do mesmo tipo para a apólice. Devolve null se já existia.</summary>
    Task<Caso?> AbrirAutomaticoAsync(Apolice apolice, TipoCaso tipo, PrioridadeCaso prioridade, string assunto, string descricao, CancellationToken ct);

    Task AdicionarEventoAsync(Caso caso, string autor, PerfilActor perfil, TipoEventoCaso tipo, string texto, bool visivelAgricultor, CancellationToken ct);

    /// <summary>Acrescenta uma entrada de sistema a todos os casos abertos da apólice (opcionalmente só de um tipo) e muda-lhes o estado.</summary>
    Task AnotarCasosDaApoliceAsync(Guid apoliceId, TipoCaso? tipo, string texto, bool visivelAgricultor, EstadoCaso? novoEstado, CancellationToken ct);

    /// <summary>
    /// Junta um alerta do GGPEN como evidência aos casos abertos da apólice e sobe a prioridade Normal/Baixa → Alta
    /// (guarda o motivo em <c>MotivoPrioridade</c>). Nunca toca em valores nem decisões.
    /// </summary>
    Task<int> JuntarEvidenciaGgpenAsync(Guid apoliceId, string texto, string motivoPrioridade, CancellationToken ct);
}
