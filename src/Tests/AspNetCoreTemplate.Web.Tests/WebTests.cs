namespace AspNetCoreTemplate.Web.Tests
{
    using System.Net;
    using System.Threading.Tasks;

    using Microsoft.AspNetCore.Mvc.Testing;

    using Xunit;

    public class WebTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly WebApplicationFactory<Program> server;

        public WebTests(WebApplicationFactory<Program> server)
        {
            this.server = server;
        }

        [Fact]
        public async Task IndexPageShouldReturnStatusCode200WithTitle()
        {
            var client = this.server.CreateClient();
            var response = await client.GetAsync("/", TestContext.Current.CancellationToken);
            response.EnsureSuccessStatusCode();
            var responseContent = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
            Assert.Contains("<title>", responseContent);
        }

        [Fact]
        public async Task AccountManagePageRequiresAuthorization()
        {
            var client = this.server.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
            var response = await client.GetAsync("Identity/Account/Manage", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        }

        [Fact]
        public async Task MissingPageShouldReturnStatusCode404WithNotFoundPage()
        {
            var client = this.server.CreateClient();
            var response = await client.GetAsync("this-page-does-not-exist", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            var responseContent = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
            Assert.Contains("<title>Page not found", responseContent);
        }

        [Fact]
        public async Task TempDataMessageShouldReachTheNextPageBeforeCookieConsent()
        {
            // The external login callback stores the provider error in TempData and redirects to the login page,
            // which shows it. The client sends no consent cookie, as before the cookie consent banner is accepted.
            var client = this.server.CreateClient();
            var response = await client.GetAsync(
                "Identity/Account/ExternalLogin?handler=Callback&remoteError=AccessDenied",
                TestContext.Current.CancellationToken);
            response.EnsureSuccessStatusCode();
            var responseContent = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
            Assert.Contains("Error from external provider: AccessDenied", responseContent);
        }

        [Fact]
        public async Task ErrorPageShouldAcceptPostRequestsWithoutAntiforgeryToken()
        {
            // The exception handler re-executes a failed request on this page with its original method.
            var client = this.server.CreateClient();
            var response = await client.PostAsync("Home/Error", content: null, TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        [Fact]
        public async Task CookieConsentShouldBeRememberedWithoutHttps()
        {
            // Browsers reject SameSite=None cookies on plain HTTP, and the banner would be back on the next page.
            var client = this.server.CreateClient();
            var responseContent = await client.GetStringAsync("/", TestContext.Current.CancellationToken);
            Assert.Contains("data-cookie-string=", responseContent);
            Assert.DoesNotContain("samesite=none", responseContent);
        }
    }
}
