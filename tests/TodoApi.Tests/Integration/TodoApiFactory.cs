using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace TodoApi.Tests.Integration;

/// <summary>
/// Sobe a API completa em memória (TestServer) apontando para um banco SQLite
/// temporário e exclusivo, apagado ao final.
/// </summary>
public sealed class TodoApiFactory : WebApplicationFactory<Program>
{
    public string DatabasePath { get; } =
        Path.Combine(Path.GetTempPath(), $"todo-tests-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:TodoDb", $"Data Source={DatabasePath};Pooling=False");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing && File.Exists(DatabasePath))
            File.Delete(DatabasePath);
    }
}
