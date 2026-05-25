using FluentAssertions;
using Xunit;
using Zeno.Services;

namespace Zeno.Tests.Unit;

public class PlannerStateServiceTests
{
    [Fact]
    public void RemoveTaskAndDetachLinks_RemovesLinkedCalendarEvent()
    {
        var service = new PlannerStateService();
        var workspaceId = "w1";
        var data = service.GetWorkspaceData(workspaceId);
        data.Todos.Clear();
        data.Events.Clear();

        var task = new Zeno.Models.TodoTaskItem { Id = "t1", Text = "Подготовить защиту" };
        data.Todos.Add(task);

        var evt = service.ScheduleTaskToCalendar(workspaceId, "t1", DateTime.Today, isAllDay: true, startTime: null, endTime: null);

        evt.Should().NotBeNull();
        data.Events.Should().HaveCount(1);

        service.RemoveTaskAndDetachLinks(workspaceId, "t1");

        data.Todos.Should().BeEmpty();
        data.Events.Should().BeEmpty();
    }
}
