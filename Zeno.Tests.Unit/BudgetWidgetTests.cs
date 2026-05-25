using FluentAssertions;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Zeno.Components.Widgets;
using Zeno.Services;

namespace Zeno.Tests.Unit;

public class BudgetWidgetTests : TestContext
{
    [Fact]
    public void BudgetWidget_RendersBalance()
    {
        Services.AddSingleton(new PlannerStateService());

        var cut = RenderComponent<BudgetWidget>(parameters => parameters
            .Add(p => p.WorkspaceId, "demo")
            .Add(p => p.DisplayMode, "normal"));

        cut.Markup.Should().Contain("Остаток месяца");
        cut.Markup.Should().Contain("₽");
    }
}
