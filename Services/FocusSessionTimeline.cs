using Zeno.Models;

namespace Zeno.Services;

public static class FocusSessionTimeline
{
    public static DateTime GetRecordedAt(FocusSessionItem session)
        => session.CompletedAt ?? session.StartedAt;
}
