using Microsoft.AspNetCore.Mvc;

namespace Envanex.IntegrationTests.Fixtures;

/// <summary>
/// A test-only endpoint that throws, so that a request reaches <c>UseExceptionHandler</c> and is
/// re-executed as <c>/Error</c>. Session hosts add this assembly as an application part; nothing in
/// <c>src/</c> knows it.
/// </summary>
/// <remarks>
/// Outside <c>/api</c> on purpose, so the scheme selector sends the request to the cookie scheme and
/// the cookie's session check runs on it. It carries no authorization metadata, so the fallback
/// policy lets only a signed-in caller reach the throw.
/// </remarks>
[Route("session-test/throw")]
public sealed class SessionTestThrowController : ControllerBase
{
    // An instance member, because MVC discovers no static action; the request's path in the message
    // is what keeps it one.
    [HttpGet]
    public IActionResult Throw()
        => throw new InvalidOperationException($"Thrown by the session test endpoint at {Request.Path}.");
}
