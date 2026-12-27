using FastAndFurious.Infrastructure.Saga;
using Microsoft.Extensions.Logging.Abstractions;

namespace FastAndFurious.Tests.Infrastructure;

[TestFixture]
[NonParallelizable]
public sealed class LocalSagaProcessorTests
{
    [Test]
    public async Task Process_CompletesPdfDianNotificationAndAudit()
    {
        var root = CreateRoot();
        var store = new FileSagaStore(root);
        var sut = new LocalSagaProcessor(store, NullLogger<LocalSagaProcessor>.Instance);
        var item = Sample(1000001);

        await sut.ProcessAsync(item, CancellationToken.None);

        var completed = await store.ListCompletedAsync(1000001, CancellationToken.None);
        Assert.That(completed.Select(s => s.Etapa), Is.EquivalentTo(new[]
        {
            SagaStages.Pdf, SagaStages.Dian, SagaStages.Notificacion, SagaStages.Auditoria
        }));
        Assert.That(File.Exists(Path.Combine(root, "pdfs", "1000001.pdf")), Is.True);
    }

    [Test]
    public async Task Process_Retry_DoesNotDuplicateCompletedStage()
    {
        var root = CreateRoot();
        var store = new FileSagaStore(root);
        var sut = new LocalSagaProcessor(store, NullLogger<LocalSagaProcessor>.Instance);
        var item = Sample(1000002);

        await sut.ProcessAsync(item, CancellationToken.None);
        var firstWrite = File.GetLastWriteTimeUtc(Path.Combine(root, "state", "1000002-pdf.json"));
        await Task.Delay(20);
        await sut.ProcessAsync(item, CancellationToken.None);
        var secondWrite = File.GetLastWriteTimeUtc(Path.Combine(root, "state", "1000002-pdf.json"));

        Assert.That(secondWrite, Is.EqualTo(firstWrite));
        Assert.That(Directory.GetFiles(Path.Combine(root, "pdfs")), Has.Length.EqualTo(1));
        var completed = await store.ListCompletedAsync(1000002, CancellationToken.None);
        Assert.That(completed, Has.Count.EqualTo(4));
    }

    [Test]
    public async Task Process_ForcedFailure_WritesDeadLetterAndSkipsLaterStages()
    {
        var previous = Environment.GetEnvironmentVariable("SAGA_FORCE_FAIL_STAGE");
        Environment.SetEnvironmentVariable("SAGA_FORCE_FAIL_STAGE", SagaStages.Dian);
        Environment.SetEnvironmentVariable("SAGA_MAX_ATTEMPTS", "2");
        try
        {
            var root = CreateRoot();
            var store = new FileSagaStore(root);
            var sut = new LocalSagaProcessor(store, NullLogger<LocalSagaProcessor>.Instance);

            await sut.ProcessAsync(Sample(1000003), CancellationToken.None);

            Assert.That(await store.HasCompletedAsync(1000003, SagaStages.Pdf, CancellationToken.None), Is.True);
            Assert.That(await store.HasCompletedAsync(1000003, SagaStages.Dian, CancellationToken.None), Is.False);
            Assert.That(await store.HasCompletedAsync(1000003, SagaStages.Notificacion, CancellationToken.None), Is.False);
            Assert.That(Directory.GetFiles(Path.Combine(root, "dlq"), "*1000003-dian.json"), Has.Length.EqualTo(1));
        }
        finally
        {
            Environment.SetEnvironmentVariable("SAGA_FORCE_FAIL_STAGE", previous);
            Environment.SetEnvironmentVariable("SAGA_MAX_ATTEMPTS", "3");
        }
    }

    private static SagaWorkItem Sample(long remesa) => new()
    {
        VentaId = Guid.NewGuid(),
        Remesa = remesa,
        SoldAtUtc = DateTime.UtcNow
    };

    private static string CreateRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "faf-saga-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return root;
    }
}
