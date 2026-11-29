using System.Reflection;
using Xunit.Sdk;

[assembly: SLText.View.Tests.Composition.ShutdownTerminalsAfterTest]

namespace SLText.View.Tests.Composition;

/// <summary>
/// Cada terminal criado pelo grafo real deixa 2 leitores bloqueados no thread pool (o FakeShellProcess só
/// libera no Kill). Sem encerrá-los, a suíte acumula threads presas e acaba por esgotar o pool (travamento).
/// </summary>
[AttributeUsage(AttributeTargets.Assembly)]
public sealed class ShutdownTerminalsAfterTestAttribute : BeforeAfterTestAttribute
{
    public override void After(MethodInfo methodUnderTest)
    {
        TestApp[] apps;
        lock (TestApp.Created)
        {
            apps = TestApp.Created.ToArray();
            TestApp.Created.Clear();
        }
        foreach (var a in apps) a.App.Terminal.ShutdownAllTerminals();
    }
}
