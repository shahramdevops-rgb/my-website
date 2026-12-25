using Microsoft.AspNetCore.Http;
using PersonalSite.Api.Infrastructure;
using Serilog.Events;

namespace PersonalSite.IntegrationTests.Health;

public sealed class RequestLogLevelTests
{
    [Fact]
    public void For_VisitorHungUp_IsNoError()
    {
        var context = new DefaultHttpContext { RequestAborted = new CancellationToken(canceled: true) };

        RequestLogLevel.For(context, 1, new OperationCanceledException()).ShouldBe(LogEventLevel.Debug);
    }

    [Fact]
    public void For_CanceledWhileTheVisitorIsStillThere_IsAnError() =>
        RequestLogLevel.For(new DefaultHttpContext(), 1, new OperationCanceledException()).ShouldBe(LogEventLevel.Error);

    [Fact]
    public void For_FailureAfterTheVisitorHungUp_IsAnError()
    {
        var context = new DefaultHttpContext { RequestAborted = new CancellationToken(canceled: true) };

        RequestLogLevel.For(context, 1, new InvalidOperationException()).ShouldBe(LogEventLevel.Error);
    }

    [Theory]
    [InlineData(200, LogEventLevel.Information)]
    [InlineData(404, LogEventLevel.Information)]
    [InlineData(500, LogEventLevel.Error)]
    public void For_FinishedAnswer_GoesByItsStatus(int status, LogEventLevel expected)
    {
        var context = new DefaultHttpContext();
        context.Response.StatusCode = status;

        RequestLogLevel.For(context, 1, exception: null).ShouldBe(expected);
    }
}
