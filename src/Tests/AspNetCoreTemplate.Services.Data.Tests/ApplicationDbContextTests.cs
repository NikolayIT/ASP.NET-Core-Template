namespace AspNetCoreTemplate.Services.Data.Tests
{
    using System;
    using System.Threading.Tasks;

    using AspNetCoreTemplate.Data;
    using AspNetCoreTemplate.Data.Common.Models;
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

        [Fact]
        public async Task DeletedEntitiesShouldBeHiddenInAnInheritanceHierarchy()
        {
            using var dbContext = new InheritanceDbContext(GetOptions("InheritanceTestDb"));
            dbContext.Add(new Dog());
            dbContext.Add(new Dog { IsDeleted = true });
            await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

            Assert.Equal(1, await dbContext.Set<Animal>().CountAsync(TestContext.Current.CancellationToken));
            Assert.Equal(1, await dbContext.Set<Dog>().CountAsync(TestContext.Current.CancellationToken));
        }

        private static DbContextOptions<ApplicationDbContext> GetOptions(string databaseName) =>
            new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(databaseName).Options;

        private class InheritanceDbContext : ApplicationDbContext
        {
            public InheritanceDbContext(DbContextOptions<ApplicationDbContext> options)
                : base(options)
            {
            }

            public DbSet<Animal> Animals { get; set; }

            public DbSet<Dog> Dogs { get; set; }
        }

        private class Animal : BaseDeletableModel<int>
        {
        }

        private class Dog : Animal
        {
        }
    }
}
