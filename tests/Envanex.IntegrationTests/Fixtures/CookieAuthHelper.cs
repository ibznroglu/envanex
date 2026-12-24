using System.Net;
using System.Text.RegularExpressions;
using Envanex.Web.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Envanex.IntegrationTests.Fixtures;

/// <summary>
/// The one place a test signs in through the login form. Without it, "sign in through the form"
/// gets written a different way in every class that needs a cookie.
/// </summary>
internal static partial class CookieAuthHelper
{
    /// <summary>
    /// The hidden field <c>EditForm</c> renders on its own under static server rendering, recorded
    /// by PR 6b Spike A. One constant, not a string literal per test.
    /// </summary>
    public const string AntiforgeryFieldName = "__RequestVerificationToken";

    /// <summary>
    /// The field that names which form on the page a POST belongs to. Its value is the form's
    /// <c>FormName</c>.
    /// </summary>
    public const string FormHandlerFieldName = "_handler";

    /// <summary>
    /// The auth cookie's name: the framework's prefix followed by the scheme name, since the host
    /// does not rename it.
    /// </summary>
    public const string AuthCookieName = ".AspNetCore." + EnvanexAuthenticationSchemes.Cookie;

    public const string LoginPath = "/login";

    public const string LoginFormName = "login";

    public const string SignOutPath = "/sign-out";

    public const string SignOutFormName = "sign-out";

    /// <summary>
    /// What the framework's chunking cookie manager writes as the base cookie's value when the
    /// ticket is split over several cookies.
    /// </summary>
    private const string ChunkedCookiePrefix = "chunks-";

    /// <summary>
    /// A client that reports redirects instead of following them.
    /// </summary>
    /// <remarks>
    /// <c>AllowAutoRedirect = false</c> is the point: <c>CreateClient()</c> follows redirects by
    /// default, and every 302 assertion would otherwise see the followed response instead.
    /// <c>HandleCookies</c> stays at its default of <see langword="true"/>; the cookie container is
    /// what replays the auth cookie, which is why the test host runs with
    /// <c>Auth:Cookie:SecurePolicy = SameAsRequest</c>.
    /// </remarks>
    public static HttpClient CreateNonRedirectingClient(WebApplicationFactory<Program> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);

        return factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
    }

    /// <summary>
    /// GETs <paramref name="pagePath"/> and returns the antiforgery token its form carries. The
    /// matching antiforgery cookie lands in <paramref name="client"/>'s cookie container.
    /// </summary>
    public static async Task<string> ReadAntiforgeryTokenAsync(HttpClient client, string pagePath)
    {
        ArgumentNullException.ThrowIfNull(client);

        using var response = await client.GetAsync(pagePath);

        if (response.StatusCode != HttpStatusCode.OK)
        {
            throw new InvalidOperationException(
                $"GET {pagePath} answered {(int)response.StatusCode}, so there is no form to read a token from.");
        }

        var body = await response.Content.ReadAsStringAsync();
        var match = AntiforgeryField().Match(body);

        if (!match.Success)
        {
            throw new InvalidOperationException($"GET {pagePath} rendered no '{AntiforgeryFieldName}' field.");
        }

        return match.Groups["token"].Value;
    }

    /// <summary>
    /// POSTs a statically rendered form. <paramref name="antiforgeryToken"/> is left out of the
    /// body when it is <see langword="null"/>, which is how a test proves antiforgery is enforced.
    /// </summary>
    public static Task<HttpResponseMessage> PostFormAsync(
        HttpClient client,
        string path,
        string formName,
        string? antiforgeryToken,
        IEnumerable<KeyValuePair<string, string>>? fields = null)
    {
        ArgumentNullException.ThrowIfNull(client);

        var form = new List<KeyValuePair<string, string>> { new(FormHandlerFieldName, formName) };

        if (antiforgeryToken is not null)
        {
            form.Add(new(AntiforgeryFieldName, antiforgeryToken));
        }

        if (fields is not null)
        {
            form.AddRange(fields);
        }

        return PostAsync(client, path, form);
    }

    /// <summary>
    /// POSTs the login form with the given credentials, carrying the given antiforgery token.
    /// </summary>
    public static Task<HttpResponseMessage> PostLoginFormAsync(
        HttpClient client,
        string? antiforgeryToken,
        string email,
        string password)
        => PostFormAsync(
            client,
            LoginPath,
            LoginFormName,
            antiforgeryToken,
            [new("Input.Email", email), new("Input.Password", password)]);

    /// <summary>
    /// GET <c>/login</c>, read the hidden field, POST the form, and return the same client holding
    /// the auth cookie. The user must exist already: this signs in, it does not create.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The form did not answer a redirect carrying the auth cookie, so the returned client would be
    /// anonymous and the calling test would fail later for a reason far from the cause.
    /// </exception>
    public static async Task<HttpClient> SignInAsync(
        WebApplicationFactory<Program> factory, string email, string password)
    {
        var client = CreateNonRedirectingClient(factory);

        try
        {
            var token = await ReadAntiforgeryTokenAsync(client, LoginPath);

            using var response = await PostLoginFormAsync(client, token, email, password);

            if (response.StatusCode != HttpStatusCode.Found || !SetsAuthCookie(response))
            {
                throw new InvalidOperationException(
                    $"Signing in as '{email}' through the login form answered {(int)response.StatusCode} "
                    + "without setting the auth cookie.");
            }

            return client;
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    /// <summary>
    /// GET <c>/login</c>, read the hidden field, POST the form, and return the auth cookie's value
    /// the form set. The client that signed in is disposed: a test replays the value through
    /// <see cref="CreateClientWithAuthCookie"/>. The user must exist already.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The form did not answer a redirect carrying the auth cookie.
    /// </exception>
    public static async Task<string> SignInForAuthCookieAsync(
        WebApplicationFactory<Program> factory, string email, string password)
    {
        using var client = CreateNonRedirectingClient(factory);

        var token = await ReadAntiforgeryTokenAsync(client, LoginPath);

        using var response = await PostLoginFormAsync(client, token, email, password);

        if (response.StatusCode != HttpStatusCode.Found || !SetsAuthCookie(response))
        {
            throw new InvalidOperationException(
                $"Signing in as '{email}' through the login form answered {(int)response.StatusCode} "
                + "without setting the auth cookie.");
        }

        return GetAuthCookieValue(response);
    }

    /// <summary>
    /// A client with no cookie container that follows no redirect, and sends
    /// <paramref name="authCookieValue"/> as the auth cookie on every request. A renewing or
    /// clearing <c>Set-Cookie</c> on a response changes nothing it sends next.
    /// </summary>
    public static HttpClient CreateClientWithAuthCookie(WebApplicationFactory<Program> factory, string authCookieValue)
    {
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentException.ThrowIfNullOrEmpty(authCookieValue);

        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = false,
        });

        client.DefaultRequestHeaders.Add("Cookie", $"{AuthCookieName}={authCookieValue}");

        return client;
    }

    /// <summary>
    /// The value of the auth cookie the response sets, exactly as the <c>Set-Cookie</c> header
    /// carries it, which is the form a <c>Cookie</c> request header sends back.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The response sets no auth cookie, sets it more than once, clears it, or sets it chunked.
    /// </exception>
    public static string GetAuthCookieValue(HttpResponseMessage response)
    {
        ArgumentNullException.ThrowIfNull(response);

        var headers = GetAuthCookieHeaders(response);

        if (headers.Count != 1)
        {
            throw new InvalidOperationException(
                $"The {(int)response.StatusCode} response sets the auth cookie {headers.Count} times; exactly one was expected.");
        }

        var header = headers[0];
        var valueStart = AuthCookieName.Length + 1;
        var valueEnd = header.IndexOf(';', valueStart);
        var value = valueEnd < 0 ? header[valueStart..] : header[valueStart..valueEnd];

        if (value.Length == 0)
        {
            throw new InvalidOperationException($"The {(int)response.StatusCode} response clears the auth cookie instead of setting it.");
        }

        if (Uri.UnescapeDataString(value).StartsWith(ChunkedCookiePrefix, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The auth cookie is chunked; replaying a chunked cookie is not supported here.");
        }

        return value;
    }

    /// <summary>
    /// The path a redirect points at, whether the <c>Location</c> header is absolute or relative.
    /// </summary>
    public static string GetRedirectPath(HttpResponseMessage response)
    {
        ArgumentNullException.ThrowIfNull(response);

        var location = response.Headers.Location
            ?? throw new InvalidOperationException($"The {(int)response.StatusCode} response carries no Location header.");

        return location.IsAbsoluteUri
            ? location.AbsolutePath
            : new Uri(new Uri("http://localhost"), location).AbsolutePath;
    }

    /// <summary>
    /// Every <c>Set-Cookie</c> header on the response that writes the auth cookie.
    /// </summary>
    public static IReadOnlyList<string> GetAuthCookieHeaders(HttpResponseMessage response)
    {
        ArgumentNullException.ThrowIfNull(response);

        return response.Headers.TryGetValues("Set-Cookie", out var values)
            ? values.Where(value => value.StartsWith(AuthCookieName + "=", StringComparison.Ordinal)).ToList()
            : [];
    }

    /// <summary>
    /// The ticket inside the auth cookie the response sets, unprotected with the cookie scheme's own
    /// <c>TicketDataFormat</c> on <paramref name="factory"/>'s host.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The response sets no auth cookie, sets it more than once, clears it, or sets it chunked; or
    /// the value does not unprotect on this host.
    /// </exception>
    public static AuthenticationTicket ReadAuthTicket(WebApplicationFactory<Program> factory, HttpResponseMessage response)
    {
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentNullException.ThrowIfNull(response);

        var headers = GetAuthCookieHeaders(response);

        if (headers.Count != 1)
        {
            throw new InvalidOperationException(
                $"The {(int)response.StatusCode} response sets the auth cookie {headers.Count} times; exactly one was expected.");
        }

        var header = headers[0];
        var valueStart = AuthCookieName.Length + 1;
        var valueEnd = header.IndexOf(';', valueStart);
        var value = Uri.UnescapeDataString(valueEnd < 0 ? header[valueStart..] : header[valueStart..valueEnd]);

        if (value.Length == 0)
        {
            throw new InvalidOperationException($"The {(int)response.StatusCode} response clears the auth cookie instead of setting it.");
        }

        if (value.StartsWith(ChunkedCookiePrefix, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"The auth cookie is chunked ({value}); reading a chunked ticket is not supported here.");
        }

        var options = factory.Services
            .GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(EnvanexAuthenticationSchemes.Cookie);

        return options.TicketDataFormat.Unprotect(value)
            ?? throw new InvalidOperationException("The auth cookie does not unprotect with this host's ticket format.");
    }

    private static bool SetsAuthCookie(HttpResponseMessage response) => GetAuthCookieHeaders(response).Count > 0;

    private static async Task<HttpResponseMessage> PostAsync(
        HttpClient client,
        string path,
        List<KeyValuePair<string, string>> form)
    {
        using var content = new FormUrlEncodedContent(form);

        return await client.PostAsync(path, content);
    }

    [GeneratedRegex("name=\"" + AntiforgeryFieldName + "\" value=\"(?<token>[^\"]+)\"")]
    private static partial Regex AntiforgeryField();
}
