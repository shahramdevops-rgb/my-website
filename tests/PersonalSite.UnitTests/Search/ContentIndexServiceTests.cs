using Microsoft.Extensions.AI;
using Microsoft.FeatureManagement;
using PersonalSite.Application.Common.Abstractions;
using PersonalSite.Application.Features;
using PersonalSite.Application.Search;

namespace PersonalSite.UnitTests.Search;

public sealed class ContentIndexServiceTests
{
    private readonly ContentIndexJobs _jobs = new();
    private readonly IVariantFeatureManager _features = Substitute.For<IVariantFeatureManager>();

    [Fact]
    public async Task Rebuild_NoFeatureNeedsTheIndex_IsRefusedAndQueuesNothing()
    {
        var result = await Service().RebuildAsync(TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("content_index.disabled");
        _jobs.IsBusy.ShouldBeFalse();
    }

    [Theory]
    [InlineData(FeatureFlags.AiSemanticSearch)]
    [InlineData(FeatureFlags.AiChat)]
    public async Task Rebuild_OneFeatureNeedsTheIndex_QueuesTheJob(string flag)
    {
        _features.IsEnabledAsync(flag, Arg.Any<CancellationToken>()).Returns(true);

        var result = await Service().RebuildAsync(TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        _jobs.IsBusy.ShouldBeTrue();
    }

    private ContentIndexService Service() => new(
        Substitute.For<IAppDbContext>(), _jobs, _features, Substitute.For<IEmbeddingGenerator<string, Embedding<float>>>());
}
