using System.Text.RegularExpressions;

namespace DisparadorAgendado.Api.Services;

public sealed record ResultadoNormalizacaoUrl(
    bool Valido,
    string? Url = null,
    string? ChaveCanonica = null,
    string? Erro = null);

public static partial class NormalizadorUrl
{
    [GeneratedRegex(@"^[a-zA-Z][a-zA-Z0-9+.-]*:(?!\d+(?:[/?#]|$))", RegexOptions.CultureInvariant)]
    private static partial Regex RegexEsquemaExplicito();

    public static string GerarChaveCanonica(Uri uri)
    {
        var dominio = uri.Host.ToLowerInvariant();
        if (dominio.StartsWith("www.", StringComparison.Ordinal))
        {
            dominio = dominio[4..];
        }

        var porta = uri.IsDefaultPort ? string.Empty : $":{uri.Port}";
        var caminho = uri.AbsolutePath.TrimEnd('/');
        return $"{dominio}{porta}{caminho}{uri.Query}";
    }

    public static ResultadoNormalizacaoUrl NormalizarEValidar(string? valorBruto)
    {
        var texto = (valorBruto ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(texto))
        {
            return new ResultadoNormalizacaoUrl(false, Erro: "Informe a URL do site que deseja agendar.");
        }

        var comProtocolo = RegexEsquemaExplicito().IsMatch(texto)
            ? texto
            : $"https://{texto}";

        if (!Uri.TryCreate(comProtocolo, UriKind.Absolute, out var uri))
        {
            return new ResultadoNormalizacaoUrl(
                false,
                Erro: "Endereço inválido. Use um formato como https://seu-projeto.com");
        }

        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            return new ResultadoNormalizacaoUrl(false, Erro: "Apenas endereços HTTP ou HTTPS são suportados.");
        }

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            return new ResultadoNormalizacaoUrl(
                false,
                Erro: "Endereço inválido. Use um formato como https://seu-projeto.com");
        }

        if (string.IsNullOrWhiteSpace(uri.Host) ||
            !uri.Host.Contains('.') ||
            uri.Host.StartsWith('.') ||
            uri.Host.EndsWith('.'))
        {
            return new ResultadoNormalizacaoUrl(
                false,
                Erro: "Informe um domínio completo, como https://seu-projeto.com");
        }

        return new ResultadoNormalizacaoUrl(
            true,
            Url: uri.AbsoluteUri,
            ChaveCanonica: GerarChaveCanonica(uri));
    }
}
