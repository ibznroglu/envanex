using DevExtreme.AspNet.Data;
using DevExtreme.AspNet.Data.Helpers;
using Envanex.Domain.Common;
using Envanex.Web.DataSource;
using Shouldly;

namespace Envanex.IntegrationTests.Api;

/// <summary>
/// The guard alone, on load options that are read from a query string as the endpoint reads them. That the
/// loader answers whatever the guard lets through is <see cref="ProductsDatasourceTests"/>' business.
/// </summary>
public sealed class DataSourceGuardTests
{
    private static readonly HashSet<string> Fields = ["Code", "Name", "IsActive"];
    private static readonly HashSet<string> GroupFields = ["Name", "IsActive"];

    private readonly DataSourceGuard _guard = new(Fields, GroupFields, defaultSortSelector: "Code", defaultTake: 20, maxTake: 100);

    // The tiebreaker goes into a request that has passed the allowlist, so nothing checks it after this.
    [Theory]
    [InlineData("RowVersion")]
    [InlineData(" ")]
    public void Constructor_WithADefaultSortSelectorThatIsNotAllowed_ShouldThrow(string selector)
        => Should.Throw<ArgumentException>(() => new DataSourceGuard(Fields, GroupFields, selector, defaultTake: 20, maxTake: 100));

    [Theory]
    [InlineData(null, null, 0, 20)]
    [InlineData("0", "0", 0, 20)]
    [InlineData("10000", "100", 10_000, 100)]
    public void Page_WithinTheBounds_ShouldBeAllowed(string? skip, string? take, int expectedSkip, int expectedTake)
    {
        var options = Allowed(("skip", skip), ("take", take));

        options.Skip.ShouldBe(expectedSkip);
        options.Take.ShouldBe(expectedTake);
    }

    [Theory]
    [InlineData("-1", "20", "DataSource.SkipNegative")]
    [InlineData("10001", "20", "DataSource.SkipExceedsMax")]
    [InlineData("0", "-1", "DataSource.TakeNegative")]
    [InlineData("0", "101", "DataSource.TakeExceedsMax")]
    public void Page_OutsideTheBounds_ShouldBeRefused(string skip, string take, string error)
        => Refusal(("skip", skip), ("take", take)).ShouldBe(error);

    // Without a last key that is unique the rows of a page are not settled, and with one that goes the other way
    // than the key before it no index can give the order.
    [Theory]
    [InlineData(null, "Code")]
    [InlineData("""[{"selector":"Name"}]""", "Name Code")]
    [InlineData("""[{"selector":"Name","desc":true}]""", "-Name -Code")]
    [InlineData("""[{"selector":"IsActive"},{"selector":"name","desc":true}]""", "IsActive -name -Code")]
    [InlineData("""[{"selector":"Name"},{"selector":"Code","desc":true}]""", "Name -Code")]
    [InlineData("""[{"selector":"code","desc":true}]""", "-code")]
    public void Sort_ShouldEndOnTheDefaultSelector(string? sort, string expected)
        => string.Join(' ', Allowed(("sort", sort)).Sort.Select(key => (key.Desc ? "-" : "") + key.Selector)).ShouldBe(expected);

    [Theory]
    [InlineData("""[{"selector":"RowVersion"}]""")]
    [InlineData("""[{"selector":"Name"},{"selector":"Name.Length"}]""")]
    [InlineData("""[{"selector":""}]""")]
    [InlineData("""[{"desc":true}]""")]
    [InlineData("[null]")]
    public void Sort_ByWhatIsNotAField_ShouldBeRefused(string sort)
        => Refusal(("sort", sort)).ShouldBe("DataSource.DisallowedSortField");

    [Theory]
    [InlineData("""[{"selector":"IsActive","isExpanded":false}]""")]
    [InlineData("""[{"selector":"isActive","isExpanded":false}]""")]
    [InlineData("""[{"selector":"Name","isExpanded":true},{"selector":"IsActive","isExpanded":false}]""")]
    public void Group_ThatComesAsItsKeyAndItsCount_ShouldBeAllowed(string group)
        => Allowed(("group", group)).Group.ShouldNotBeEmpty();

    [Theory]
    [InlineData("""[{"selector":"Code","isExpanded":false}]""", "DataSource.DisallowedGroupField")]
    [InlineData("""[{"isExpanded":false}]""", "DataSource.DisallowedGroupField")]
    [InlineData("[null]", "DataSource.DisallowedGroupField")]
    [InlineData("""[{"selector":"Name","groupInterval":10,"isExpanded":false}]""", "DataSource.GroupIntervalNotAllowed")]
    [InlineData("""[{"selector":"Name","isExpanded":true}]""", "DataSource.ExpandedGroupNotAllowed")]
    [InlineData("""[{"selector":"Name"}]""", "DataSource.ExpandedGroupNotAllowed")]
    public void Group_ThatTheEndpointDoesNotServe_ShouldBeRefused(string group, string error)
        => Refusal(("group", group)).ShouldBe(error);

    [Theory]
    [InlineData("""["Code","A"]""")]
    [InlineData("""["code","=",null]""")]
    [InlineData("""["Name","notcontains","a"]""")]
    [InlineData("""["!",["Code","=","A"]]""")]
    [InlineData("""[["Code","=","A"]]""")]
    [InlineData("""[["Code","=","A"],["Name","=","B"]]""")]
    [InlineData("""[["Code","=","A"],["Name","=","B"],"and",["IsActive",true]]""")]
    [InlineData("""[["Code","=","A"],"or",[["Name","=","B"],"AND",["!",["IsActive",true]]],"Or",["Name","C"]]""")]
    [InlineData("[]")]
    public void Filter_InAFormThatTheLoaderReads_ShouldBeAllowed(string filter)
        => Allowed(("filter", filter)).Filter.ShouldNotBeNull();

    [Theory]
    [InlineData("""["RowVersion","=","A"]""")]
    [InlineData("""["!",["RowVersion","=","A"]]""")]
    [InlineData("""["!","Code"]""")]
    [InlineData("""[["Code","=","A"],"or",[["Name","=","B"],"and",["RowVersion","=","C"]]]""")]
    public void Filter_ByWhatIsNotAField_ShouldBeRefused(string filter)
        => Refusal(("filter", filter)).ShouldBe("DataSource.DisallowedFilterField");

    // The loader throws on these, or it answers without a word about what it could not read. An operation has one
    // spelling, in small letters, because on a Turkish host the loader does not know "CONTAINS".
    [Theory]
    [InlineData("""["Code"]""")]
    [InlineData("""["Code","like","A"]""")]
    [InlineData("""["Code","CONTAINS","A"]""")]
    [InlineData("""["Name","NotContains","a"]""")]
    [InlineData("""["Code",null,"A"]""")]
    [InlineData("""["Code","contains",null]""")]
    [InlineData("""["Code","contains",1.5]""")]
    [InlineData("""["Code","=","A","B"]""")]
    [InlineData("""["Code","=",["A"]]""")]
    [InlineData("""["Code","=",{}]""")]
    [InlineData("""[null,"=","A"]""")]
    [InlineData("""[5,"=","A"]""")]
    [InlineData("""["!"]""")]
    [InlineData("[[]]")]
    [InlineData("""[["Code","=","A"],"and"]""")]
    [InlineData("""[["Code","=","A"],"xor",["Name","=","B"]]""")]
    [InlineData("""[["Code","=","A"],"and","or",["Name","=","B"]]""")]
    [InlineData("""[["Code","=","A"],"or",["Name","=","B"],"and",["Name","=","C"]]""")]
    [InlineData("""[["Code","=","A"],"or",["Name","=","B"],["Name","=","C"]]""")]
    public void Filter_InAnotherForm_ShouldBeRefused(string filter)
        => Refusal(("filter", filter)).ShouldBe("DataSource.UnreadableFilter");

    // All that a query string can bring to the guard. A version of the library that asks for one more option fails
    // here, before that option goes past the guard unseen.
    [Fact]
    public void EveryOptionThatTheLibraryReads_ShouldBeServedOrRefused()
    {
        string[] served = ["requireTotalCount", "isCountQuery", "skip", "take", "sort", "group", "filter"];
        string[] refused = ["requireGroupCount", "groupSummary", "totalSummary", "select"];

        var asked = new List<string>();
        DataSourceLoadOptionsParser.Parse(new DataSourceLoadOptionsBase(), name =>
        {
            asked.Add(name);
            return null;
        });

        asked.ShouldBe([.. served, .. refused], ignoreOrder: true);
    }

    [Theory]
    [InlineData("requireGroupCount", "true", "DataSource.RequireGroupCountNotAllowed")]
    [InlineData("groupSummary", """[{"selector":"Code","summaryType":"max"}]""", "DataSource.GroupSummaryNotAllowed")]
    [InlineData("totalSummary", """[{"selector":"Code","summaryType":"max"}]""", "DataSource.TotalSummaryNotAllowed")]
    [InlineData("totalSummary", """[{"selector":"RowVersion","summaryType":"max"}]""", "DataSource.TotalSummaryNotAllowed")]
    [InlineData("select", """["Code"]""", "DataSource.SelectNotAllowed")]
    [InlineData("select", """["RowVersion"]""", "DataSource.SelectNotAllowed")]
    public void Option_ThatTheEndpointDoesNotServe_ShouldBeRefused(string name, string value, string error)
        => Refusal((name, value)).ShouldBe(error);

    private DataSourceLoadOptionsBase Allowed(params (string Name, string? Value)[] query)
    {
        var result = Check(query);
        result.IsSuccess.ShouldBeTrue(result.IsFailure ? result.Error.Code : null);

        return result.Value;
    }

    private string Refusal(params (string Name, string? Value)[] query)
    {
        var result = Check(query);
        result.IsFailure.ShouldBeTrue();

        return result.Error.Code;
    }

    private Result<DataSourceLoadOptionsBase> Check((string Name, string? Value)[] query)
    {
        var options = new DataSourceLoadOptionsBase();
        DataSourceLoadOptionsParser.Parse(options, name => query.SingleOrDefault(part => part.Name == name).Value);

        return _guard.ValidateAndApply(options);
    }
}
