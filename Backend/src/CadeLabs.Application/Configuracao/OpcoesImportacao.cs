namespace CadeLabs.Application.Configuracao;

/// <summary>
/// Importação de dados por ficheiro (secção "Importacao"). A NOSSA envia um ficheiro de cada vez (uma estação, uma província);
/// a entrada em massa (pacotes, importar-massa) fica desligada por omissão e fora do contrato público.
/// </summary>
public class OpcoesImportacao
{
    /// <summary>Liga os endpoints de entrada em massa (lotes/pacote, pacotes/{id}/resumo, pacotes/{id}/aceitar, observacoes/importar-massa).</summary>
    public bool EmMassaActiva { get; set; }
    /// <summary>Linhas de dados por ficheiro (sem o cabeçalho). Uma série diária de 35 anos tem cerca de 12 800.</summary>
    public int MaxLinhas { get; set; } = 50_000;
    /// <summary>Tamanho máximo do ficheiro, em MB.</summary>
    public int MaxTamanhoMb { get; set; } = 5;
    /// <summary>Horas durante as quais a prévia (lote Validado) pode ser aceite.</summary>
    public int ExpiracaoPreviaHoras { get; set; } = 24;

    public long MaxBytes => MaxTamanhoMb * 1024L * 1024L;
}
