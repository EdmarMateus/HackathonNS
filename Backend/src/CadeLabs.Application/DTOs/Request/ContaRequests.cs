using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

/// <summary>Registo público: cria sempre um Cliente e cria ou liga o Agricultor (email e NIF iguais, sem conta).</summary>
public record RegistarClienteRequest(string Email, string NomeCompleto, string PalavraPasse, string Nif, string? Telefone);

public record EntrarRequest(string Email, string PalavraPasse);

public record RenovarRequest(string RefreshToken);

/// <summary>Sem corpo revoga a sessão do access token; com refreshToken revoga essa sessão (serve com o access expirado).</summary>
public record SairRequest(string? RefreshToken);

public record AlterarPalavraPasseRequest(string PalavraPasseActual, string PalavraPasseNova);

/// <summary>Só o Gestor cria contas internas (Gestor, Operador, Inspector), com uma palavra-passe inicial.</summary>
public record CriarUtilizadorRequest(string Email, string NomeCompleto, PerfilUtilizador Perfil, string PalavraPasse);

public record MudarEstadoUtilizadorRequest(EstadoUtilizador Estado, string Motivo);
