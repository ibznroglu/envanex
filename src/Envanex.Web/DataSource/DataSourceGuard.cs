using System.Collections;
using System.Collections.Frozen;
using DevExtreme.AspNet.Data;
using Envanex.Domain.Common;

namespace Envanex.Web.DataSource;

/// <summary>
/// Stands between a client's load options and <see cref="DataSourceLoader"/>. It lets through what the endpoint
/// allows and refuses everything else with an error, which the endpoint answers with 400 (ADR 0006).
/// </summary>
/// <remarks>
/// The loader throws on what it cannot read, and the client would get a 500 for a mistake of its own. So the
/// guard refuses what it does not know, and not only what it knows to be wrong.
/// </remarks>
public sealed class DataSourceGuard
{
    private const string And = "and";
    private const string Or = "or";

    private static readonly Error UnreadableFilter =
        new("DataSource.UnreadableFilter", "The filter has a form that the endpoint cannot read.");

    private readonly FrozenSet<string> _allowedFields;
    private readonly FrozenSet<string> _allowedGroupFields;
    private readonly string _defaultSortSelector;
    private readonly int _defaultTake;
    private readonly int _maxTake;
    private readonly int _maxSkip;

    public DataSourceGuard(
        IReadOnlySet<string> allowedFields,
        IReadOnlySet<string> allowedGroupFields,
        string defaultSortSelector,
        int defaultTake,
        int maxTake,
        int maxSkip = 10_000)
    {
        ArgumentNullException.ThrowIfNull(allowedFields);
        ArgumentNullException.ThrowIfNull(allowedGroupFields);
        ArgumentException.ThrowIfNullOrWhiteSpace(defaultSortSelector);

        // The answers name a field in camelCase, and a grid asks for the name that it was given. The loader
        // finds the field by either name.
        _allowedFields = allowedFields.ToFrozenSet(StringComparer.OrdinalIgnoreCase);
        _allowedGroupFields = allowedGroupFields.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

        if (!_allowedFields.Contains(defaultSortSelector))
        {
            throw new ArgumentException(
                $"The default sort selector '{defaultSortSelector}' must be one of the allowed fields.",
                nameof(defaultSortSelector));
        }

        _defaultSortSelector = defaultSortSelector;
        _defaultTake = defaultTake;
        _maxTake = maxTake;
        _maxSkip = maxSkip;
    }

    public Result<DataSourceLoadOptionsBase> ValidateAndApply(DataSourceLoadOptionsBase options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.Take < 0)
        {
            return Result.Failure<DataSourceLoadOptionsBase>(
                new Error("DataSource.TakeNegative", "Take cannot be negative."));
        }

        if (options.Take > _maxTake)
        {
            return Result.Failure<DataSourceLoadOptionsBase>(
                new Error("DataSource.TakeExceedsMax", $"Take cannot exceed {_maxTake}."));
        }

        if (options.Skip < 0)
        {
            return Result.Failure<DataSourceLoadOptionsBase>(
                new Error("DataSource.SkipNegative", "Skip cannot be negative."));
        }

        if (options.Skip > _maxSkip)
        {
            return Result.Failure<DataSourceLoadOptionsBase>(
                new Error("DataSource.SkipExceedsMax", $"Skip cannot exceed {_maxSkip}."));
        }

        if (options.Sort is { Length: > 0 })
        {
            foreach (var sort in options.Sort)
            {
                if (sort?.Selector is not { } selector || !_allowedFields.Contains(selector))
                {
                    return Result.Failure<DataSourceLoadOptionsBase>(
                        new Error("DataSource.DisallowedSortField", $"Sorting by '{sort?.Selector}' is not allowed."));
                }
            }
        }

        if (options.Group is { Length: > 0 })
        {
            foreach (var group in options.Group)
            {
                if (group?.Selector is not { } selector || !_allowedGroupFields.Contains(selector))
                {
                    return Result.Failure<DataSourceLoadOptionsBase>(
                        new Error("DataSource.DisallowedGroupField", $"Grouping by '{group?.Selector}' is not allowed."));
                }

                // An interval is for dates and numbers, and no field that can be grouped by is one.
                if (!string.IsNullOrEmpty(group.GroupInterval))
                {
                    return Result.Failure<DataSourceLoadOptionsBase>(
                        new Error("DataSource.GroupIntervalNotAllowed", "GroupInterval is not allowed."));
                }
            }

            // To fill an expanded group the loader reads every row that the filter leaves, and Take then
            // counts groups and not rows. A group that is not expanded comes with its number of rows.
            if (options.Group[^1].GetIsExpanded())
            {
                return Result.Failure<DataSourceLoadOptionsBase>(
                    new Error("DataSource.ExpandedGroupNotAllowed", "The last group must have isExpanded set to false."));
            }
        }

        if (options.Filter is { Count: > 0 })
        {
            var error = CheckFilter(options.Filter);
            if (error is not null)
            {
                return Result.Failure<DataSourceLoadOptionsBase>(error);
            }
        }

        if (options.RequireGroupCount)
        {
            return Result.Failure<DataSourceLoadOptionsBase>(
                new Error("DataSource.RequireGroupCountNotAllowed", "RequireGroupCount is not allowed."));
        }

        if (options.GroupSummary is { Length: > 0 })
        {
            return Result.Failure<DataSourceLoadOptionsBase>(
                new Error("DataSource.GroupSummaryNotAllowed", "GroupSummary is not allowed."));
        }

        if (options.TotalSummary is { Length: > 0 })
        {
            return Result.Failure<DataSourceLoadOptionsBase>(
                new Error("DataSource.TotalSummaryNotAllowed", "TotalSummary is not allowed."));
        }

        if (options.Select is { Length: > 0 })
        {
            return Result.Failure<DataSourceLoadOptionsBase>(
                new Error("DataSource.SelectNotAllowed", "Select is not allowed."));
        }

        // Apply default take when not specified.
        // Take == 0 means the client did not provide a value; apply the default
        // to prevent unbounded queries.
        if (options.Take == 0)
        {
            options.Take = _defaultTake;
        }

        // Give every request a deterministic total ordering.
        // The risk is not the absence of an ordering but its non-uniqueness: OFFSET/FETCH over
        // an ORDER BY whose key repeats leaves rows with equal keys in an undefined relative
        // order, so SQL Server may repeat a row on one page and skip it on the next. Most
        // allowlisted fields are non-unique, so a sort the client did supply is not enough on
        // its own. The default selector maps to a uniquely indexed column, so appending it
        // makes the ordering total. The client's own sort keys stay primary and are never
        // overridden or reordered; when the client supplied none, the tiebreaker is the whole
        // ordering.
        options.Sort = AppendTiebreaker(options.Sort);

        return Result.Success(options);
    }

    /// <summary>
    /// Returns the client's sort keys with the default selector appended as a final tiebreaker,
    /// or just the tiebreaker when the client supplied no sort at all. A client list that already
    /// sorts on the default selector is returned unchanged: it is already total.
    /// </summary>
    /// <remarks>
    /// Appending the default selector cannot bypass the sort allowlist — the constructor rejects
    /// a default selector that is not in <see cref="_allowedFields"/>.
    /// </remarks>
    private SortingInfo[] AppendTiebreaker(SortingInfo[]? sort)
    {
        if (sort is null or { Length: 0 })
        {
            return [new SortingInfo { Selector = _defaultSortSelector, Desc = false }];
        }

        foreach (var entry in sort)
        {
            if (string.Equals(entry.Selector, _defaultSortSelector, StringComparison.OrdinalIgnoreCase))
            {
                return sort;
            }
        }

        // It goes the way of the key before it, so an order turned round is the same index read from its
        // other end. With the two in opposite ways the database would have to sort the table.
        return [.. sort, new SortingInfo { Selector = _defaultSortSelector, Desc = sort[^1].Desc }];
    }

    /// <summary>
    /// Walks a DevExtreme filter and returns the first thing in it that is not allowed, or null.
    /// </summary>
    /// <remarks>
    /// The forms that the loader reads:
    /// - Condition: ["field", "value"] for equality, or ["field", "operation", "value"]
    /// - Negation: ["!", filter]
    /// - Group: [filter, "and" or "or", filter, ...], with one and the same word throughout
    /// </remarks>
    private Error? CheckFilter(IList filter)
    {
        if (filter.Count == 0)
        {
            return UnreadableFilter;
        }

        if (filter[0] is IList)
        {
            return CheckFilterGroup(filter);
        }

        if (filter.Count == 2 && filter[0] is "!" && filter[1] is IList negated)
        {
            return CheckFilter(negated);
        }

        if (filter[0] is not string field || filter.Count is not (2 or 3))
        {
            return UnreadableFilter;
        }

        if (!_allowedFields.Contains(field))
        {
            return new Error("DataSource.DisallowedFilterField", $"Filtering by '{field}' is not allowed.");
        }

        var operation = filter.Count == 2 ? "=" : filter[1];

        return IsReadableComparison(operation, filter[^1]) ? null : UnreadableFilter;
    }

    private static bool IsReadableComparison(object? operation, object? value)
    {
        return operation switch
        {
            // In small letters only, as a grid writes them: the loader lowers the word by the host's culture, and
            // on a Turkish host "CONTAINS" becomes one that it does not know. It turns a number into text by the
            // same culture, and a null into the empty text, which every row contains.
            "contains" or "notcontains" or "startswith" or "endswith" => value is string,

            // A list or an object is no value of a field.
            "=" or "<>" or ">" or ">=" or "<" or "<=" => value is null or IConvertible,

            _ => false,
        };
    }

    private Error? CheckFilterGroup(IList group)
    {
        string? groupWord = null;
        string? word = null;

        for (var index = 0; index < group.Count; index++)
        {
            if (group[index] is not IList filter)
            {
                // One word between two filters. The loader takes every word without "and" or "&" in it for an "or".
                if (word is not null || group[index] is not string text || !IsLogicalOperator(text))
                {
                    return UnreadableFilter;
                }

                word = text;
                continue;
            }

            if (index > 0)
            {
                // Without a word the loader reads "and", and it throws on a group that has both.
                word ??= And;

                if (groupWord is not null && !string.Equals(word, groupWord, StringComparison.OrdinalIgnoreCase))
                {
                    return UnreadableFilter;
                }

                groupWord = word;
                word = null;
            }

            if (CheckFilter(filter) is { } error)
            {
                return error;
            }
        }

        return word is null ? null : UnreadableFilter;
    }

    private static bool IsLogicalOperator(string value)
    {
        return string.Equals(value, And, StringComparison.OrdinalIgnoreCase)
            || string.Equals(value, Or, StringComparison.OrdinalIgnoreCase);
    }
}
