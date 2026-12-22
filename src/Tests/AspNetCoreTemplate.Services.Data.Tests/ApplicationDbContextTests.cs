namespace AspNetCoreTemplate.Services.Data.Tests
{
    using System;
    using System.Threading.Tasks;

    using AspNetCoreTemplate.Data;
    using AspNetCoreTemplate.Data.Models;
    using AspNetCoreTemplate.Data.Repositories;

    using Microsoft.EntityFrameworkCore;

    using Xunit;

    public class ApplicationDbContextTests
    {
        [Fact]
        public async Task UpdateShouldKeepTheCreationDateOfAnEntityRebuiltFromAForm()
        {
            var options = GetOptions("UpdateTestDb");
            var setting = new Setting { Name = "Theme", Value = "Dark" };
            using (var dbContext = new ApplicationDbContext(options))
            {
                dbContext.Settings.Add(setting);
                await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
            }

            using (var repository = new EfDeletableEntityRepository<Setting>(new ApplicationDbContext(options)))
            {
                repository.Update(new Setting { Id = setting.Id, Name = "Theme", Value = "Light" });
                await repository.SaveChangesAsync();
            }

            using (var dbContext = new ApplicationDbContext(options))
            {
                var updatedSetting = await dbContext.Settings.SingleAsync(TestContext.Current.CancellationToken);
                Assert.Equal("Light", updatedSetting.Value);
                Assert.Equal(setting.CreatedOn, updatedSetting.CreatedOn);
                Assert.NotNull(updatedSetting.ModifiedOn);
            }
        }

        [Fact]
        public async Task AddShouldNotMarkAnEntityWithItsOwnCreationDateAsModified()
        {
            var createdOn = new DateTime(2020, 1, 2, 0, 0, 0, DateTimeKind.Utc);
            using var dbContext = new ApplicationDbContext(GetOptions("AddTestDb"));
            var importedSetting = new Setting { Name = "Theme", Value = "Dark", CreatedOn = createdOn };
            dbContext.Settings.Add(importedSetting);
            await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

            Assert.Equal(createdOn, importedSetting.CreatedOn);
            Assert.Null(importedSetting.ModifiedOn);
        }

        private static DbContextOptions<ApplicationDbContext> GetOptions(string databaseName) =>
            new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(databaseName).Options;
    }
}
