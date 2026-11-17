using Serilog.Core;
using Serilog.Events;

namespace Application.Common.Configs;

public static class SerilogConfig
{
    public static readonly LoggingLevelSwitch LoggingLevelSwitch = new()
    {
        MinimumLevel = LogEventLevel.Information
    };
}