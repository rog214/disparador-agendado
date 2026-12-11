using Microsoft.EntityFrameworkCore;

namespace DisparadorAgendado.Api.Data;

public static class DatabaseInitializer
{
    public static void GarantirDiretorioSqlite(string stringConexao, string raizProjeto)
    {
        const string prefixo = "Data Source=";
        var indice = stringConexao.IndexOf(prefixo, StringComparison.OrdinalIgnoreCase);
        if (indice < 0)
        {
            return;
        }

        var caminhoBanco = stringConexao[(indice + prefixo.Length)..].Split(';')[0].Trim();
        if (string.IsNullOrWhiteSpace(caminhoBanco) ||
            caminhoBanco.Equals(":memory:", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var caminhoCompleto = Path.IsPathRooted(caminhoBanco)
            ? caminhoBanco
            : Path.Combine(raizProjeto, caminhoBanco);

        var diretorio = Path.GetDirectoryName(caminhoCompleto);
        if (!string.IsNullOrWhiteSpace(diretorio))
        {
            Directory.CreateDirectory(diretorio);
        }
    }

    public static void Inicializar(AppDbContext contexto)
    {
        contexto.Database.EnsureCreated();
        contexto.Database.ExecuteSqlRaw("""
            CREATE TABLE IF NOT EXISTS "ConfiguracoesSistema" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ConfiguracoesSistema" PRIMARY KEY,
                "IntervaloMinutos" INTEGER NOT NULL,
                "AtualizadoEm" TEXT NOT NULL
            );
            """);

        var conexao = contexto.Database.GetDbConnection();
        var emMemoria = conexao.DataSource.Equals(":memory:", StringComparison.OrdinalIgnoreCase) ||
                        conexao.ConnectionString.Contains(":memory:", StringComparison.OrdinalIgnoreCase);

        if (!emMemoria)
        {
            contexto.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");
            contexto.Database.ExecuteSqlRaw("PRAGMA busy_timeout=5000;");
        }
    }
}
