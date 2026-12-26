namespace ItKuemmerer.MeetYourStreet.Core;

public static class Heimatadresse
{
    public static Uri Pruefe(string? heimatadresse)
    {
        if (string.IsNullOrWhiteSpace(heimatadresse))
        {
            throw new InvalidOperationException("MeetYourStreet:Heimatadresse fehlt. Der Dienst verweigert den Start (A5).");
        }

        if (!Uri.TryCreate(heimatadresse, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
            string.IsNullOrWhiteSpace(uri.Host))
        {
            throw new InvalidOperationException("MeetYourStreet:Heimatadresse muss eine absolute http- oder https-Adresse mit Rechnernamen sein.");
        }

        return uri;
    }
}
