using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Microsoft.Playwright;

namespace ClinicaDental.E2ETests.Fixtures;

[CollectionDefinition(Name)]
public sealed class E2ECollectionDefinition : ICollectionFixture<E2EWebServerFixture>
{
    public const string Name = "E2EWebServer";
}

public sealed class E2EWebServerFixture : IAsyncLifetime
{
    private Process? _serverProcess;
    private IPlaywright? _playwright;
    private IBrowser? _browser;

    public string BaseUrl { get; private set; } = string.Empty;

    public string EvidenceDir { get; private set; } = string.Empty;

    public string DevSeedPassword { get; private set; } = "Clinica2026!";

    public IBrowser Browser =>
        _browser ?? throw new InvalidOperationException("El navegador Playwright no ha sido inicializado.");

    public async Task InitializeAsync()
    {
        string? envPassword = Environment.GetEnvironmentVariable("E2E_SEED_PASSWORD");
        if (!string.IsNullOrWhiteSpace(envPassword))
        {
            DevSeedPassword = envPassword;
        }

        string repoRoot = LocateRepoRoot();
        EvidenceDir = Path.Combine(repoRoot, "docs", "evidencias", "e2e");
        Directory.CreateDirectory(EvidenceDir);

        string webProjectDir = Path.Combine(repoRoot, "src", "ClinicaDental.Web");
        string webDllPath = ResolveWebDllPath(webProjectDir);

        int port = GetAvailablePort();
        BaseUrl = $"http://127.0.0.1:{port}";

        StartWebServer(webProjectDir, webDllPath, BaseUrl);
        await WaitForServerReadyAsync(BaseUrl);

        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true
        });
    }

    public async Task DisposeAsync()
    {
        if (_browser is not null)
        {
            await _browser.CloseAsync();
            _browser = null;
        }

        _playwright?.Dispose();
        _playwright = null;

        if (_serverProcess is not null)
        {
            try
            {
                if (!_serverProcess.HasExited)
                {
                    _serverProcess.Kill(entireProcessTree: true);
                    await _serverProcess.WaitForExitAsync();
                }
            }
            catch (InvalidOperationException)
            {
                // El proceso ya finalizó antes del Kill.
            }
            finally
            {
                _serverProcess.Dispose();
                _serverProcess = null;
            }
        }
    }

    public Task<IBrowserContext> CreateContextAsync(int width = 1440, int height = 900)
    {
        return Browser.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = BaseUrl,
            ViewportSize = new ViewportSize { Width = width, Height = height },
            Locale = "es-BO",
            IgnoreHTTPSErrors = true
        });
    }

    public async Task LoginAsync(IPage page, string email, string? password = null)
    {
        ArgumentNullException.ThrowIfNull(page);

        await page.GotoAsync("/auth/login", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        await page.FillAsync("#login-email", email);
        await page.FillAsync("#login-password", password ?? DevSeedPassword);

        await page.ClickAsync("[data-testid='login-submit']");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    public async Task SaveScreenshotAsync(IPage page, string fileName, bool fullPage = true)
    {
        ArgumentNullException.ThrowIfNull(page);

        string safeName = Path.GetFileName(fileName);
        if (string.IsNullOrWhiteSpace(safeName))
        {
            throw new ArgumentException("El nombre de captura no puede estar vacío.", nameof(fileName));
        }

        string targetPath = Path.Combine(EvidenceDir, safeName);
        await page.ScreenshotAsync(new PageScreenshotOptions
        {
            Path = targetPath,
            FullPage = fullPage
        });
    }

    private void StartWebServer(string webProjectDir, string webDllPath, string baseUrl)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "dotnet",
            WorkingDirectory = webProjectDir,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        startInfo.ArgumentList.Add(webDllPath);
        startInfo.ArgumentList.Add("--urls");
        startInfo.ArgumentList.Add(baseUrl);
        startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        startInfo.Environment["ASPNETCORE_CONTENTROOT"] = webProjectDir;
        startInfo.Environment["Security__AutoUpdateSeedPasswords"] = "false";

        _serverProcess = Process.Start(startInfo)
            ?? throw new InvalidOperationException("No se pudo iniciar el servidor Kestrel de ClinicaDental.Web.");

        _serverProcess.BeginOutputReadLine();
        _serverProcess.BeginErrorReadLine();
    }

    private async Task WaitForServerReadyAsync(string baseUrl)
    {
        using var httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(5)
        };

        DateTimeOffset deadline = DateTimeOffset.UtcNow.AddSeconds(30);
        Exception? lastError = null;

        while (DateTimeOffset.UtcNow < deadline)
        {
            if (_serverProcess is not null && _serverProcess.HasExited)
            {
                throw new InvalidOperationException(
                    $"El servidor Kestrel terminó prematuramente con código {_serverProcess.ExitCode}.");
            }

            try
            {
                using HttpResponseMessage response = await httpClient.GetAsync(baseUrl);
                if ((int)response.StatusCode < 500)
                {
                    return;
                }
            }
            catch (HttpRequestException ex)
            {
                lastError = ex;
            }
            catch (TaskCanceledException ex)
            {
                lastError = ex;
            }

            await Task.Delay(300);
        }

        throw new TimeoutException(
            $"El servidor ClinicaDental.Web en {baseUrl} no respondió en 30 segundos.",
            lastError);
    }

    private static string LocateRepoRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "ClinicaDental.sln")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException("No se encontró la raíz del repositorio (ClinicaDental.sln).");
    }

    private static string ResolveWebDllPath(string webProjectDir)
    {
        string configuration = AppContext.BaseDirectory.Contains(
            $"{Path.DirectorySeparatorChar}Release{Path.DirectorySeparatorChar}",
            StringComparison.OrdinalIgnoreCase)
            ? "Release"
            : "Debug";

        string primary = Path.Combine(webProjectDir, "bin", configuration, "net10.0", "ClinicaDental.Web.dll");
        if (File.Exists(primary))
        {
            return primary;
        }

        string fallbackConfig = string.Equals(configuration, "Release", StringComparison.Ordinal) ? "Debug" : "Release";
        string fallback = Path.Combine(webProjectDir, "bin", fallbackConfig, "net10.0", "ClinicaDental.Web.dll");
        if (File.Exists(fallback))
        {
            return fallback;
        }

        throw new FileNotFoundException($"No se encontró ClinicaDental.Web.dll compilado en {primary}.");
    }

    private static int GetAvailablePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }
}
