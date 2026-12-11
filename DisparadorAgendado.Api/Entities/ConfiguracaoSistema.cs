namespace DisparadorAgendado.Api.Entities;

public sealed class ConfiguracaoSistema
{
    public const int IdPadrao = 1;

    public int Id { get; set; } = IdPadrao;
    public int IntervaloMinutos { get; set; } = 25;
    public DateTimeOffset AtualizadoEm { get; set; } = DateTimeOffset.UtcNow;
}
