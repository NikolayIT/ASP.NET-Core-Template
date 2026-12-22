namespace AspNetCoreTemplate.Web.Tests
{
    using System;
    using System.Net;
    using System.Security.Claims;
    using System.Threading.Tasks;

    using AspNetCoreTemplate.Common;
    using AspNetCoreTemplate.Data.Models;

    using Microsoft.AspNetCore.Identity;
    using Microsoft.AspNetCore.Mvc.Testing;
    using Microsoft.Extensions.DependencyInjection;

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

        [Fact]
        public async Task UserShouldBeDeletedWithTheirRolesClaimsLoginsAndTokens()
        {
            var user = new ApplicationUser { UserName = $"{Guid.NewGuid()}@example.com" };
            using (var scope = this.server.Services.CreateScope())
            {
                var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
                await userManager.CreateAsync(user);
                await userManager.AddToRoleAsync(user, GlobalConstants.AdministratorRoleName);
                await userManager.AddClaimAsync(user, new Claim("type", "value"));
                await userManager.AddLoginAsync(user, new UserLoginInfo("provider", user.Id, "Provider"));
                await userManager.ResetAuthenticatorKeyAsync(user);
            }

            // The new scope does not track the rows from above, as in the request of the "Delete personal data" page.
            using (var scope = this.server.Services.CreateScope())
            {
                var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
                var result = await userManager.DeleteAsync(await userManager.FindByIdAsync(user.Id));
                Assert.True(result.Succeeded);
            }
        }
    }
}
