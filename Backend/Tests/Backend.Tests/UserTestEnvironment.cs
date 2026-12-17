using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using Backend.Models;
using Backend.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using Npgsql;

namespace Backend.Tests;

public class UserTestEnvironment : IAsyncLifetime
{
    private static readonly TimeSpan StartupTimeout = TimeSpan.FromSeconds(90);
    private readonly DirectoryInfo _workDirectory = Directory.CreateTempSubdirectory("users-e2e-");
    private readonly List<TestProcess> _processes = [];
    private Uri _gatewayAddress = null!;

    public Guid RoleId { get; } = Guid.NewGuid();
    internal const string JwtIssuer = "UserServiceServer";
    internal const string JwtAudience = "UserServiceAudience";
    internal string JwtSecret { get; } = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");

    protected virtual bool StartSubscriptions => false;
    protected virtual bool StartFacilities => false;
    protected virtual bool StartChat => false;
    protected virtual int GatewayRequestLimit => 1000;

    protected virtual Task ConfigureUserAsync(Dictionary<string, string> settings) => Task.CompletedTask;
    protected virtual Task ConfigureSubscriptionsAsync(Dictionary<string, string> settings) => Task.CompletedTask;

    public async Task InitializeAsync()
    {
        try
        {
            var dataDirectory = Path.Combine(_workDirectory.FullName, "postgres");
            var passwordFile = Path.Combine(_workDirectory.FullName, "postgres-password");
            var password = Guid.NewGuid().ToString("N");
            await File.WriteAllTextAsync(passwordFile, password);
            try
            {
                await using var initdb = StartPostgresTool("initdb",
                    ["-D", dataDirectory, "-U", "users_test", "--auth=scram-sha-256",
                        "--encoding=UTF8", "--locale=C", "--pwfile", passwordFile]);
                await initdb.WaitForSuccessAsync();
            }
            finally
            {
                File.Delete(passwordFile);
            }

            const string host = "127.0.0.1";
            var port = GetAvailablePort().ToString();
            var database = StartPostgresTool("postgres",
                ["-D", dataDirectory, "-h", host, "-p", port, "-c", "unix_socket_directories="],
                "database system is ready to accept connections");
            _processes.Add(database);
            await database.WaitForReadyAsync();

            Dictionary<string, string> DatabaseSettings(string databaseName) => new()
            {
                ["DB_HOST"] = host,
                ["DB_PORT"] = port,
                ["DB_NAME"] = databaseName,
                ["DB_USER"] = "users_test",
                ["DB_PASSWORD"] = password,
                ["JwtSettings__SecretKey"] = JwtSecret,
                ["JwtSettings__Issuer"] = JwtIssuer,
                ["JwtSettings__Audience"] = JwtAudience
            };
            var userSettings = DatabaseSettings("users_e2e");
            var facilityPort = "1";
            if (StartFacilities)
            {
                var mongoPort = await StartMongoAsync();
                var grpcPort = GetAvailablePort();
                var settings = DatabaseSettings("facilities_e2e");
                settings["MONGO_CONNECTION"] = $"mongodb://{host}:{mongoPort}/?serverSelectionTimeoutMS=5000";
                settings["Kestrel__Endpoints__Http__Url"] = $"http://{host}:0";
                settings["Kestrel__Endpoints__Http__Protocols"] = "Http1";
                var grpcAddress = $"http://{host}:{grpcPort}";
                settings["Kestrel__Endpoints__Grpc__Url"] = grpcAddress;
                settings["Kestrel__Endpoints__Grpc__Protocols"] = "Http2";
                var facilityAddress = await StartAppAsync("FacilityService", settings, grpcAddress);
                facilityPort = facilityAddress.Port.ToString();
                userSettings["FacilityGrpc"] = grpcAddress;
            }

            await ConfigureUserAsync(userSettings);
            var userServiceAddress = await StartAppAsync("UserService", userSettings);

            var connectionString = new NpgsqlConnectionStringBuilder
            {
                Host = host,
                Port = int.Parse(port),
                Database = "users_e2e",
                Username = "users_test",
                Password = password,
                Pooling = false
            };
            var options = new DbContextOptionsBuilder<Context>().UseNpgsql(connectionString.ConnectionString).Options;
            await using (var context = new Context(options))
            {
                context.Roles.Add(new Role { Id = RoleId, Name = "TestUser" });
                await context.SaveChangesAsync();
            }

            var subscriptionPort = "1";
            if (StartSubscriptions)
            {
                var subscriptionSettings = DatabaseSettings("subscriptions_e2e");
                await ConfigureSubscriptionsAsync(subscriptionSettings);
                var subscriptionAddress = await StartAppAsync("SubscriptionsService", subscriptionSettings);
                subscriptionPort = subscriptionAddress.Port.ToString();
            }

            var chatPort = "1";
            if (StartChat)
            {
                var mongoPort = await StartMongoAsync();
                var settings = DatabaseSettings("chat_e2e");
                settings["MONGO_CONNECTION"] = $"mongodb://{host}:{mongoPort}/?serverSelectionTimeoutMS=5000";
                var chatAddress = await StartAppAsync("ChatService", settings);
                chatPort = chatAddress.Port.ToString();

                connectionString.Database = "chat_e2e";
                await using var connection = new NpgsqlConnection(connectionString.ConnectionString);
                await connection.OpenAsync();
                await using var command = new NpgsqlCommand(
                    """INSERT INTO "MessagesStatuses" ("Id", "Name") VALUES (@id, @name)""", connection);
                command.Parameters.AddWithValue("id", Guid.Parse("35fbeb05-a68a-4b9e-9cf1-014e711e1ae4"));
                command.Parameters.AddWithValue("name", "Отправлено");
                await command.ExecuteNonQueryAsync();
            }

            _gatewayAddress = await StartAppAsync("Gateway", new Dictionary<string, string>
            {
                ["USERS_HOST"] = userServiceAddress.Host,
                ["USERS_PORT"] = userServiceAddress.Port.ToString(),
                ["CHAT_HOST"] = host,
                ["CHAT_PORT"] = chatPort,
                ["FACILITY_HOST"] = host,
                ["FACILITY_PORT"] = facilityPort,
                ["SUBSCRIPTION_HOST"] = host,
                ["SUBSCRIPTION_PORT"] = subscriptionPort,
                ["RateLimiter__PermitLimit"] = GatewayRequestLimit.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["JwtSettings__SecretKey"] = JwtSecret,
                ["JwtSettings__Issuer"] = JwtIssuer,
                ["JwtSettings__Audience"] = JwtAudience
            });
        }
        catch
        {
            await DisposeAsync();
            throw;
        }
    }

    public HttpClient CreateClient(out CookieContainer cookies)
    {
        cookies = new CookieContainer();
        return new HttpClient(new HttpClientHandler { CookieContainer = cookies, AllowAutoRedirect = false, UseProxy = false })
        {
            BaseAddress = _gatewayAddress,
            Timeout = TimeSpan.FromSeconds(15)
        };
    }

    public virtual async Task DisposeAsync()
    {
        foreach (var process in _processes.AsEnumerable().Reverse())
            await process.DisposeAsync();

        _processes.Clear();
        if (Directory.Exists(_workDirectory.FullName))
            _workDirectory.Delete(recursive: true);
    }

    private async Task<Uri> StartAppAsync(string name, Dictionary<string, string> environment, string? grpcAddress = null)
    {
        var metadata = typeof(UserTestEnvironment).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .ToDictionary(attribute => attribute.Key, attribute => attribute.Value!);
        var appDirectory = Path.Combine(metadata["BackendDirectory"], name, "bin", metadata["BuildConfiguration"], "net10.0");
        var assembly = Path.Combine(appDirectory, $"{name}.dll");
        if (!File.Exists(assembly))
            throw new FileNotFoundException($"Build {name} before running the integration tests.", assembly);

        const string readinessMessage = "Now listening on: ";
        environment.TryAdd("DOTNET_ENVIRONMENT", "Production");
        environment.TryAdd("ASPNETCORE_ENVIRONMENT", environment["DOTNET_ENVIRONMENT"]);
        environment["ASPNETCORE_HTTPS_PORT"] = "";
        environment["Logging__LogLevel__Microsoft.Hosting.Lifetime"] = "Information";
        environment["Logging__Console__FormatterName"] = "simple";
        var process = new TestProcess(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet",
            [assembly, "--urls", "http://127.0.0.1:0", "--contentRoot", appDirectory],
            _workDirectory.FullName, readinessMessage, environment, grpcAddress);
        _processes.Add(process);
        var line = await process.WaitForReadyAsync();
        return new Uri(line[(line.IndexOf(readinessMessage, StringComparison.Ordinal) + readinessMessage.Length)..].Trim());
    }

    private async Task<int> StartMongoAsync()
    {
        var dataDirectory = _workDirectory.CreateSubdirectory("mongo");
        var port = GetAvailablePort();
        var mongo = new TestProcess(FindMongoExecutable(),
            ["--dbpath", dataDirectory.FullName, "--bind_ip", "127.0.0.1", "--port", port.ToString()],
            _workDirectory.FullName, "Waiting for connections", []);
        _processes.Add(mongo);
        await mongo.WaitForReadyAsync();
        return port;
    }

    private static string FindMongoExecutable()
    {
        var executable = OperatingSystem.IsWindows() ? "mongod.exe" : "mongod";
        var binDirectory = Environment.GetEnvironmentVariable("TEST_MONGO_BIN");
        if (!string.IsNullOrWhiteSpace(binDirectory))
        {
            var path = Path.GetFullPath(Path.Combine(binDirectory, executable));
            if (File.Exists(path))
                return path;
            throw new FileNotFoundException($"TEST_MONGO_BIN must point to the directory containing {executable}.", path);
        }

        var pathDirectories = (Environment.GetEnvironmentVariable("PATH") ?? "")
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var directory in pathDirectories)
        {
            var candidate = Path.Combine(directory.Trim('"'), executable);
            if (Path.IsPathFullyQualified(candidate) && File.Exists(candidate))
                return candidate;
        }

        if (OperatingSystem.IsWindows())
        {
            using var service = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\MongoDB");
            var command = (service?.GetValue("ImagePath") as string)?.TrimStart();
            var executableEnd = command?.IndexOf(executable, StringComparison.OrdinalIgnoreCase) ?? -1;
            if (executableEnd >= 0)
            {
                var path = command![..(executableEnd + executable.Length)].Trim('"');
                if (Path.IsPathFullyQualified(path) && File.Exists(path))
                    return path;
            }
        }

        throw new FileNotFoundException($"Could not find {executable}. Add MongoDB's bin directory to PATH or set TEST_MONGO_BIN.");
    }

    protected static int GetAvailablePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            return ((IPEndPoint)listener.LocalEndpoint).Port;
        }
        finally
        {
            listener.Stop();
        }
    }

    protected async Task RunCommandAsync(string executable, params string[] arguments)
    {
        await using var command = new TestProcess(executable, arguments, _workDirectory.FullName, null, []);
        await command.WaitForSuccessAsync();
    }

    private TestProcess StartPostgresTool(string command, string[] arguments, string? readinessMessage = null)
    {
        var binDirectory = Environment.GetEnvironmentVariable("TEST_POSTGRES_BIN");
        var executable = OperatingSystem.IsWindows() ? $"{command}.exe" : command;
        if (!string.IsNullOrWhiteSpace(binDirectory))
            executable = Path.Combine(binDirectory, executable);

        return new TestProcess(executable, arguments, _workDirectory.FullName, readinessMessage,
            new Dictionary<string, string> { ["LC_ALL"] = "C" });
    }

    private sealed class TestProcess : IAsyncDisposable
    {
        private readonly Process _process;
        private readonly string _name;
        private readonly ConcurrentQueue<string> _output = new();
        private readonly TaskCompletionSource<string> _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TestProcess(string executable, string[] arguments, string workingDirectory,
            string? readinessMessage, Dictionary<string, string> environment, string? ignoredAddress = null)
        {
            _name = Path.GetFileName(executable);
            var startInfo = new ProcessStartInfo(executable)
            {
                WorkingDirectory = workingDirectory,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            foreach (var argument in arguments)
                startInfo.ArgumentList.Add(argument);
            foreach (var (key, value) in environment)
                startInfo.Environment[key] = value;

            void ReadLine(object sender, DataReceivedEventArgs args)
            {
                if (args.Data is not { } line)
                    return;

                _output.Enqueue(line);
                if (_output.Count > 50)
                    _output.TryDequeue(out _);
                if (readinessMessage is not null && line.Contains(readinessMessage, StringComparison.Ordinal)
                    && (ignoredAddress is null || !line.TrimEnd().EndsWith(ignoredAddress, StringComparison.Ordinal)))
                    _ready.TrySetResult(line);
            }

            _process = new Process { StartInfo = startInfo };
            _process.OutputDataReceived += ReadLine;
            _process.ErrorDataReceived += ReadLine;
            try
            {
                _process.Start();
            }
            catch (System.ComponentModel.Win32Exception error)
            {
                _process.Dispose();
                throw new InvalidOperationException(
                    $"Could not start {_name}. Check PATH, TEST_POSTGRES_BIN or TEST_MONGO_BIN.",
                    error);
            }
            _process.BeginOutputReadLine();
            _process.BeginErrorReadLine();
        }

        public async Task WaitForSuccessAsync()
        {
            await _process.WaitForExitAsync().WaitAsync(StartupTimeout);
            if (_process.ExitCode != 0)
                throw Failure($"exited with code {_process.ExitCode}");
        }

        public async Task<string> WaitForReadyAsync()
        {
            try
            {
                var completed = await Task.WhenAny(_ready.Task, _process.WaitForExitAsync()).WaitAsync(StartupTimeout);
                if (completed == _ready.Task && !_process.HasExited)
                    return await _ready.Task;
                throw Failure($"exited with code {_process.ExitCode} before becoming ready");
            }
            catch (TimeoutException)
            {
                throw Failure("timed out during startup");
            }
        }

        private InvalidOperationException Failure(string reason) =>
            new($"{_name} {reason}.{Environment.NewLine}{string.Join(Environment.NewLine, _output)}");

        public async ValueTask DisposeAsync()
        {
            using (_process)
            {
                if (!_process.HasExited)
                {
                    try
                    {
                        _process.Kill(entireProcessTree: true);
                    }
                    catch (InvalidOperationException) when (_process.HasExited)
                    {
                    }
                }

                await _process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(15));
            }
        }
    }
}
