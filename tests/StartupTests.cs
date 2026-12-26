using System;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Hosting;
using openrmf_scoring_api;
using Xunit;

namespace tests
{
    public class StartupTests
    {
        [Fact]
        public async Task SwaggerEndpoints_ServeDocumentAndUi()
        {
            var originalAuthority = Environment.GetEnvironmentVariable("JWTAUTHORITY");
            IHost host;
            try
            {
                Environment.SetEnvironmentVariable("JWTAUTHORITY", "https://example.test/realms/openrmf");
                host = new HostBuilder()
                    .ConfigureWebHost(webHost => webHost
                        .UseTestServer()
                        .UseSetting(WebHostDefaults.ApplicationKey, typeof(Startup).Assembly.FullName)
                        .UseStartup<Startup>())
                    .Start();
            }
            finally
            {
                Environment.SetEnvironmentVariable("JWTAUTHORITY", originalAuthority);
            }

            using (host)
            using (var client = host.GetTestClient())
            {
                var cancellationToken = TestContext.Current.CancellationToken;
                client.BaseAddress = new Uri("https://localhost");
                var response = await client.GetAsync("/swagger/v1/swagger.json", cancellationToken);
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);

                using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
                var root = document.RootElement;
                Assert.StartsWith("3.0.", root.GetProperty("openapi").GetString());
                Assert.Equal("OpenRMF Scoring API", root.GetProperty("info").GetProperty("title").GetString());
                Assert.Equal("v1", root.GetProperty("info").GetProperty("version").GetString());
                Assert.True(root.GetProperty("paths").GetProperty("/healthz").TryGetProperty("get", out _));
                Assert.True(root.GetProperty("paths").GetProperty("/artifact/{id}").TryGetProperty("get", out _));

                var uiResponse = await client.GetAsync("/swagger/index.html", cancellationToken);
                Assert.Equal(HttpStatusCode.OK, uiResponse.StatusCode);
                Assert.Contains("swagger-ui", await uiResponse.Content.ReadAsStringAsync(cancellationToken));

                var initializerResponse = await client.GetAsync("/swagger/index.js", cancellationToken);
                Assert.Equal(HttpStatusCode.OK, initializerResponse.StatusCode);
                Assert.Contains("/swagger/v1/swagger.json", await initializerResponse.Content.ReadAsStringAsync(cancellationToken));
            }
        }
    }
}
