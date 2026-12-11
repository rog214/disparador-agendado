namespace DisparadorAgendado.Api.Entities;

public sealed class SiteAgendado
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Url { get; set; } = string.Empty;
    public string ChaveCanonica { get; set; } = string.Empty;
    public bool Pausado { get; set; }
    public DateTimeOffset CriadoEm { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UltimoDisparoEm { get; set; }
    public string UltimoStatus { get; set; } = "pendente";
    public int? UltimaLatenciaMs { get; set; }
    public int? UltimoCodigoHttp { get; set; }
    public string? UltimoErro { get; set; }
    public int TotalDisparos { get; set; }
    public DateTimeOffset? ProximoDisparoEm { get; set; }
}
