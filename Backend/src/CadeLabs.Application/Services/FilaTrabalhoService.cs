using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Services;

public interface IFilaTrabalhoService
{
    Task<PaginaNumeradaResponse<ItemFilaResponse>> ListAsync(string? tipo, PrioridadeFila? prioridade, string? estado, Provincia? provincia,
        int? pagina, int? tamanho, CancellationToken ct);
    Task<ContagemFilaResponse> ContagemAsync(CancellationToken ct);
}

/// <summary>
/// Fila de trabalho (A3): junta o que espera por alguém da NOSSA — propostas aceites à espera de inspector, propostas prontas a emitir, pagamentos a autorizar ou em excepção,
/// casos por triar, eventos à espera de decisão do Operador, fontes de dados atrasadas e relatórios de campo por rever. Cada fonte é
/// lida com limite (<see cref="LimitePorFonte"/>); a prioridade segue <see cref="RegrasPaineis.PrioridadeFila"/>.
/// Ordem: prioridade (Alta primeiro), depois prazo (mais cedo primeiro), depois antiguidade.
/// </summary>
public class FilaTrabalhoService(
    IConsultasPaineis consultas,
    IClock clock,
    IDadosEstadoService? dados = null,
    OpcoesPaineis? opcoes = null) : IFilaTrabalhoService
{
    public const int LimitePorFonte = 200;
    public static readonly IReadOnlyList<string> Tipos = ["Proposta", "Pagamento", "Caso", "Evento", "Fonte", "Relatorio"];

    private sealed record Item(ItemFilaResponse Resposta, Provincia? Provincia);

    private async Task<List<Item>> ItensAsync(CancellationToken ct)
    {
        var hoje = clock.Hoje;
        var c = await consultas.CandidatosFilaAsync(LimitePorFonte, ct);
        var itens = new List<Item>();
        ItemFilaResponse Novo(string? referencia, string tipo, string ambito, string assunto, DateOnly? prazo, bool urgente, string estado,
            RotaRecursoResponse rota, DateTime criado)
        {
            var p = RegrasPaineis.PrioridadeFila(prazo, hoje, urgente);
            return new ItemFilaResponse(referencia, tipo, ambito, assunto, prazo, p, p.GetDescription(), estado, rota, criado);
        }

        foreach (var l in c.PropostasPorEmitir)
            itens.Add(new(Novo(l.Proposta.Referencia, "Proposta", l.Contexto.AgricultorNome,
                $"Emitir a apólice: prémio confirmado ({l.ProdutoNome})", l.Proposta.ExpiraEm, false, l.Proposta.Estado.ToString(),
                CarteiraService.Rota(nameof(Proposta), l.Proposta.Id), l.Proposta.CreatedAt), l.Contexto.Provincia));
        foreach (var l in c.PropostasPorVistoriar)
            itens.Add(new(Novo(l.Proposta.Referencia, "Proposta", l.Contexto.AgricultorNome,
                $"Enviar um inspector: proposta confirmada ({l.Contexto.FazendaNome} · {l.Contexto.ParcelaNome})", l.Proposta.ExpiraEm, true,
                l.Proposta.Estado.ToString(), CarteiraService.Rota(nameof(Proposta), l.Proposta.Id), l.Proposta.UpdatedAt ?? l.Proposta.CreatedAt),
                l.Contexto.Provincia));
        foreach (var l in c.PagamentosPendentes)
        {
            var excepcao = l.Pagamento.Estado == EstadoPagamentoIndemnizacao.Excepcao;
            itens.Add(new(Novo(l.Pagamento.Referencia, "Pagamento", l.Contexto.AgricultorNome,
                excepcao ? $"Pagamento em excepção: {l.Pagamento.MotivoExcepcao}" : $"Autorizar indemnização de {l.Pagamento.Valor.ToValor()} AOA",
                DateOnly.FromDateTime(l.Pagamento.CreatedAt).AddDays(RegrasPaineis.DiasPrazoPagamento), excepcao, l.Pagamento.Estado.ToString(),
                CarteiraService.Rota(nameof(PagamentoIndemnizacao), l.Pagamento.Id), l.Pagamento.CreatedAt), l.Contexto.Provincia));
        }
        foreach (var (caso, nome) in c.CasosPorTriar)
        {
            var prazo = caso.PrazoResposta is { } pr ? DateOnly.FromDateTime(pr)
                : DateOnly.FromDateTime(caso.CreatedAt).AddDays(RegrasPaineis.DiasPrazoCaso(caso.Prioridade));
            itens.Add(new(Novo(caso.Referencia ?? caso.Numero, "Caso", nome, $"Triar: {caso.Assunto}", prazo, caso.Prioridade == PrioridadeCaso.Alta,
                caso.Estado.ToString(), CarteiraService.Rota(nameof(Caso), caso.Id), caso.CreatedAt), null));
        }
        foreach (var l in c.EventosPorDecidir)
            itens.Add(new(Novo(l.Evento.Referencia, "Evento", l.Contexto.AgricultorNome,
                $"Decidir evento {l.Evento.Estado.GetDescription().ToLowerInvariant()} ({l.ApoliceReferencia ?? l.ApoliceNumero})",
                DateOnly.FromDateTime(l.Evento.CreatedAt).AddDays(RegrasPaineis.DiasPrazoPagamento), l.Evento.Limitrofe, l.Evento.Estado.ToString(),
                CarteiraService.Rota(nameof(EventoSinistro), l.Evento.Id), l.Evento.CreatedAt), l.Contexto.Provincia));
        foreach (var (m, parcela) in c.RelatoriosPorRever)
            itens.Add(new(Novo(m.Referencia, "Relatorio", parcela ?? "Missão de campo", m.PropostaId is null ? "Rever o relatório da missão de campo" : "Rever a vistoria da proposta",
                DateOnly.FromDateTime(m.UpdatedAt ?? m.CreatedAt).AddDays(RegrasPaineis.DiasPrazoRelatorio), false, "Enviado",
                m.PropostaId is { } prop ? CarteiraService.Rota(nameof(Proposta), prop) : CarteiraService.Rota(nameof(Missao), m.Id), m.UpdatedAt ?? m.CreatedAt), null));
        if (dados is not null)
            foreach (var f in (await dados.EstadoAsync(ct)).Fontes.Where(f => f.Activa && f.Frescura == "Atrasada"))
                itens.Add(new(Novo(f.Codigo, "Fonte", f.Nome, $"Fonte atrasada: {f.DiasSemDados} dias sem dados", hoje, true, "Atrasada",
                    CarteiraService.Rota(nameof(FonteDados), f.FonteDadosId), f.UltimaIngestao ?? clock.AgoraUtc), null));
        return itens;
    }

    public async Task<PaginaNumeradaResponse<ItemFilaResponse>> ListAsync(string? tipo, PrioridadeFila? prioridade, string? estado,
        Provincia? provincia, int? pagina, int? tamanho, CancellationToken ct)
    {
        if (tipo is not null && !Tipos.Contains(tipo, StringComparer.OrdinalIgnoreCase))
            throw new ValidacaoException("FILTRO_INVALIDO", "tipo", $"Tipo inválido: {string.Join(", ", Tipos)}.");
        var (pg, tm) = Paginacao.Normalizar(pagina, tamanho, opcoes?.TamanhoMaximoPagina ?? 100);
        var q = (await ItensAsync(ct)).AsEnumerable();
        if (tipo is not null) q = q.Where(i => string.Equals(i.Resposta.Tipo, tipo, StringComparison.OrdinalIgnoreCase));
        if (prioridade is { } p) q = q.Where(i => i.Resposta.Prioridade == p);
        if (!string.IsNullOrWhiteSpace(estado)) q = q.Where(i => string.Equals(i.Resposta.Estado, estado.Trim(), StringComparison.OrdinalIgnoreCase));
        if (provincia is { } prov) q = q.Where(i => i.Provincia == prov);
        var ordenados = q.Select(i => i.Resposta).OrderBy(i => i.Prioridade).ThenBy(i => i.Prazo ?? DateOnly.MaxValue).ThenBy(i => i.CriadoEm).ToList();
        return new(ordenados.Skip((pg - 1) * tm).Take(tm).ToList(), pg, tm, ordenados.Count);
    }

    public async Task<ContagemFilaResponse> ContagemAsync(CancellationToken ct)
    {
        var itens = (await ItensAsync(ct)).Select(i => i.Resposta).ToList();
        return new ContagemFilaResponse(itens.Count,
            Tipos.ToDictionary(t => t, t => itens.Count(i => i.Tipo == t)),
            Enum.GetValues<PrioridadeFila>().ToDictionary(p => p.ToString(), p => itens.Count(i => i.Prioridade == p)),
            itens.Count(i => i.Tipo is "Caso" or "Evento"), clock.AgoraUtc);
    }
}
