using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

public class ParametroActuarialRepository(AppDbContext context) : IParametroActuarialRepository
{
    public Task<ParametroActuarial?> GetByCodigoAsync(string codigo, CancellationToken ct) =>
        context.ParametrosActuariais.FirstOrDefaultAsync(p => p.Codigo.ToUpper() == codigo.ToUpper(), ct);

    public async Task<IReadOnlyList<ParametroActuarial>> ListAsync(CancellationToken ct) =>
        await context.ParametrosActuariais.AsNoTracking().OrderBy(p => p.Codigo).ToListAsync(ct);

    public async Task AddAsync(ParametroActuarial parametro, CancellationToken ct) => await context.ParametrosActuariais.AddAsync(parametro, ct);

    public async Task<IReadOnlyList<ParametroActuarialVersao>> ListVersoesAsync(string codigo, CancellationToken ct) =>
        await context.ParametrosActuariaisVersoes.AsNoTracking().Where(v => v.Codigo.ToUpper() == codigo.ToUpper())
            .OrderByDescending(v => v.Versao).ToListAsync(ct);

    public Task<ParametroActuarialVersao?> GetVersaoAsync(string codigo, int versao, CancellationToken ct) =>
        context.ParametrosActuariaisVersoes.AsNoTracking().FirstOrDefaultAsync(v => v.Codigo.ToUpper() == codigo.ToUpper() && v.Versao == versao, ct);

    public async Task AddVersaoAsync(ParametroActuarialVersao versao, CancellationToken ct) => await context.ParametrosActuariaisVersoes.AddAsync(versao, ct);

    public async Task<IReadOnlyList<LigacaoParametro>> ListLigacoesAsync(TipoEntidadeParametro tipo, Guid entidadeId, CancellationToken ct) =>
        await context.LigacoesParametro.AsNoTracking().Where(l => l.EntidadeTipo == tipo && l.EntidadeId == entidadeId)
            .OrderBy(l => l.ParametroCodigo).ToListAsync(ct);

    public async Task AddLigacaoAsync(LigacaoParametro ligacao, CancellationToken ct) => await context.LigacoesParametro.AddAsync(ligacao, ct);
}

public class MargemErroFonteRepository(AppDbContext context) : IMargemErroFonteRepository
{
    public Task<MargemErroFonte?> GetByIdAsync(Guid id, CancellationToken ct) =>
        context.MargensErroFonte.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id, ct);

    public Task<MargemErroFonte?> GetUltimaAsync(Guid fonteDadosId, RegiaoClimatica regiao, CancellationToken ct) =>
        context.MargensErroFonte.AsNoTracking()
            .Where(m => m.FonteDadosId == fonteDadosId && m.Regiao == regiao)
            .OrderByDescending(m => m.CreatedAt).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<MargemErroFonte>> ListByFonteAsync(Guid fonteDadosId, CancellationToken ct) =>
        await context.MargensErroFonte.AsNoTracking().Where(m => m.FonteDadosId == fonteDadosId)
            .OrderByDescending(m => m.CreatedAt).ToListAsync(ct);

    public async Task AddAsync(MargemErroFonte margem, CancellationToken ct) => await context.MargensErroFonte.AddAsync(margem, ct);
}

public class CamadaGeograficaRepository(AppDbContext context) : ICamadaGeograficaRepository
{
    public Task<CamadaGeografica?> GetByIdAsync(Guid id, CancellationToken ct) =>
        context.CamadasGeograficas.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<CamadaGeografica?> GetByHashAsync(string hashSha256, CancellationToken ct) =>
        context.CamadasGeograficas.AsNoTracking().FirstOrDefaultAsync(c => c.HashSha256 == hashSha256, ct);

    public async Task<IReadOnlyList<CamadaGeografica>> ListAsync(CancellationToken ct) =>
        await context.CamadasGeograficas.AsNoTracking().OrderByDescending(c => c.RecebidoEm).ToListAsync(ct);

    public async Task AddAsync(CamadaGeografica camada, CancellationToken ct) => await context.CamadasGeograficas.AddAsync(camada, ct);
}
