using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;

namespace Envanex.BrowserTests;

/// <summary>
/// A line between the browser and the site that a test can cut: every connection on it ends at once and without
/// a word, as when a phone leaves its network. After <see cref="Drop"/> the next one gets through again, and after
/// <see cref="Cut"/> none does until <see cref="Mend"/>.
/// </summary>
internal sealed class Line : IAsyncDisposable
{
    private readonly ConcurrentDictionary<TcpClient, byte> _ends = new();
    private readonly TcpListener _listener = new(IPAddress.Loopback, port: 0);
    private readonly Uri _site;
    private readonly Task _listening;
    private volatile bool _isCut;

    private Line(Uri site)
    {
        _site = site;
        _listener.Start();
        _listening = ListenAsync();
    }

    /// <summary>The site's address on this line.</summary>
    public string Address => $"http://{_listener.LocalEndpoint}/";

    public static Line To(string siteAddress) => new(new Uri(siteAddress));

    public void Drop()
    {
        foreach (var end in _ends.Keys)
        {
            end.Dispose();
        }
    }

    public void Cut()
    {
        _isCut = true;
        Drop();
    }

    public void Mend() => _isCut = false;

    public async ValueTask DisposeAsync()
    {
        _listener.Stop();
        Drop();
        await _listening;
    }

    private async Task ListenAsync()
    {
        while (true)
        {
            try
            {
                _ = CarryAsync(await _listener.AcceptTcpClientAsync());
            }
            catch (Exception exception) when (exception is SocketException or ObjectDisposedException)
            {
                return;
            }
        }
    }

    private async Task CarryAsync(TcpClient browser)
    {
        using var _ = browser;
        using var site = new TcpClient { NoDelay = true };
        browser.NoDelay = true;
        _ends.TryAdd(browser, 0);
        _ends.TryAdd(site, 0);

        try
        {
            if (_isCut)
            {
                return;
            }

            await site.ConnectAsync(_site.Host, _site.Port);

            // When one side has ended the other one has nobody to talk to.
            await Task.WhenAny(
                browser.GetStream().CopyToAsync(site.GetStream()),
                site.GetStream().CopyToAsync(browser.GetStream()));
        }
        catch (Exception exception) when (exception is IOException or SocketException or ObjectDisposedException or InvalidOperationException)
        {
            // Cut.
        }
        finally
        {
            _ends.TryRemove(browser, out byte _);
            _ends.TryRemove(site, out byte _);
        }
    }
}
