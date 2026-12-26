using System.Reflection;
using Envanex.Web.Authorization;
using Envanex.Web.Components.Pages;
using Envanex.Web.Components.Products;
using Envanex.Web.UseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Shouldly;

namespace Envanex.IntegrationTests.Blazor;

/// <summary>
/// What every component of the app keeps to, read from the assembly, so a component that is added later is
/// checked without a test of its own.
/// </summary>
public sealed class ComponentRulesTests
{
    private static readonly Type[] Components = typeof(ProductList).Assembly.GetTypes()
        .Where(type => typeof(IComponent).IsAssignableFrom(type) && !type.IsAbstract)
        .ToArray();

    private static readonly Type[] Pages = Components
        .Where(type => type.IsDefined(typeof(RouteAttribute)))
        .ToArray();

    // Signing in and out need a request to answer with a cookie, and the pages that say something went wrong
    // must not need a connection to say it. Every other page runs in the circuit.
    [Fact]
    public void Pages_OutsideTheCircuit_ShouldBeTheNamedOnes()
        => Pages.Where(IsStatic)
            .ShouldBe([typeof(Login), typeof(SignOut), typeof(NotFound), typeof(Error)], ignoreOrder: true);

    // Inside a circuit no endpoint answers, so the fallback policy does not stand behind a page that forgets its
    // own: AuthorizeRouteView would show that page to anyone.
    [Fact]
    public void Pages_InTheCircuit_ShouldAllNameAPolicy()
    {
        var inTheCircuit = Pages.Where(page => !IsStatic(page)).ToArray();

        inTheCircuit.ShouldNotBeEmpty("Control: no page of the circuit was found.");
        inTheCircuit.Where(page => page.GetCustomAttribute<AuthorizeAttribute>()?.Policy is not (EnvanexPolicies.CanRead or EnvanexPolicies.CanWrite))
            .ShouldBeEmpty();
        inTheCircuit.Where(page => page.IsDefined(typeof(AllowAnonymousAttribute))).ShouldBeEmpty();
    }

    // UseCaseInvoker is where a call is authorized and where its DbContext begins and ends. A component that is
    // handed a query handler, a repository or a service provider goes round both.
    [Fact]
    public void Components_InTheCircuit_ShouldReachAUseCaseOnlyThroughTheInvoker()
    {
        Type[] allowed = [typeof(NavigationManager), typeof(UseCaseInvoker), typeof(ProductListNavigation)];

        var injected = Components.Where(type => !IsStatic(type)).SelectMany(InjectedTypes).ToArray();

        injected.Select(pair => pair.Service).ShouldContain(typeof(UseCaseInvoker), "Control: the scan sees what is injected.");
        injected.Where(pair => !allowed.Contains(pair.Service))
            .Select(pair => $"{pair.Component.Name} is given {pair.Service.Name}")
            .ShouldBeEmpty();
        Components.Where(type => typeof(OwningComponentBase).IsAssignableFrom(type))
            .ShouldBeEmpty("It hands a component a whole dependency scope.");
    }

    private static bool IsStatic(Type component) => component.IsDefined(typeof(ExcludeFromInteractiveRoutingAttribute));

    // Only what the app's own code asks for: a Radzen component that is derived from here keeps its own.
    private static IEnumerable<(Type Component, Type Service)> InjectedTypes(Type component)
    {
        const BindingFlags all = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        var properties = component.GetProperties(all)
            .Where(property => property.DeclaringType?.Assembly == component.Assembly && property.IsDefined(typeof(InjectAttribute)))
            .Select(property => property.PropertyType);
        var parameters = component.GetConstructors().SelectMany(constructor => constructor.GetParameters()).Select(parameter => parameter.ParameterType);

        return properties.Concat(parameters).Select(service => (component, service));
    }
}
