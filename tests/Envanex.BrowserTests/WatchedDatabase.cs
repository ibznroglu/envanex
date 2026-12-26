using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Envanex.BrowserTests;

/// <summary>Counts the questions that a site asks its products' database, and lets a test make them fail or wait.</summary>
internal sealed class WatchedDatabase : DbCommandInterceptor
{
    private int _questions;
    private volatile Func<CancellationToken, Task>? _beforeTheAnswer;

    public int Questions => Volatile.Read(ref _questions);

    /// <summary>Until the answer is disposed of, every question fails as it does when the database cannot be reached.</summary>
    public IDisposable GoDown() => Until(_ => throw new Unreachable());

    /// <summary>Until the answer is disposed of, every question ends in an exception that nobody expects.</summary>
    public IDisposable HaveABug() => Until(_ => throw new InvalidOperationException("A bug, made by a test."));

    /// <summary>Until the answer is disposed of, every question is answered later than a page takes to show.</summary>
    public IDisposable AnswerLate() => Until(token => Task.Delay(TimeSpan.FromMilliseconds(400), token));

    public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _questions);

        if (_beforeTheAnswer is { } happens)
        {
            await happens(cancellationToken);
        }

        return await base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }

    private Spell Until(Func<CancellationToken, Task> happens)
    {
        _beforeTheAnswer = happens;

        return new Spell(this);
    }

    private sealed class Unreachable : DbException;

    private sealed class Spell(WatchedDatabase database) : IDisposable
    {
        public void Dispose() => database._beforeTheAnswer = null;
    }
}
