using ItKuemmerer.MeetYourStreet.Core;

namespace ItKuemmerer.MeetYourStreet.Tests;

public class HeimatadresseTests
{
    [Fact]
    public void OhneHeimatadresse_VerweigertStart()
    {
        Assert.Throws<InvalidOperationException>(() => Heimatadresse.Pruefe(null));
        Assert.Throws<InvalidOperationException>(() => Heimatadresse.Pruefe(""));
    }

    [Fact]
    public void MitTestadresse_IstGueltig()
    {
        var uri = Heimatadresse.Pruefe("https://mys.test");
        Assert.Equal("mys.test", uri.Host);
    }
}
