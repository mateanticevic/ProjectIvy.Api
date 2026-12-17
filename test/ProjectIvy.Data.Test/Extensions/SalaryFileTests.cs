using Microsoft.EntityFrameworkCore;
using ProjectIvy.Data.DbContexts;
using ProjectIvy.Model.Database.Main.Finance;

namespace ProjectIvy.Data.Test.Extensions;

public class SalaryFileTests
{
    [Fact]
    public void SalaryViewReturnsLinkedFileMetadata()
    {
        var salary = new Salary
        {
            SalaryFiles = [new SalaryFile
            {
                File = new()
                {
                    ValueId = "payslip",
                    Name = "October.pdf",
                    SizeInBytes = 123,
                    FileType = new() { MimeType = "application/pdf" }
                }
            }]
        };

        var file = Assert.Single(new Model.View.Salary.Salary(salary).Files);
        Assert.Equal("payslip", file.Id);
        Assert.Equal("October.pdf", file.Name);
        Assert.Equal(123, file.Size);
        Assert.Equal("application/pdf", file.Type.MimeType);
    }

    [Fact]
    public void SalaryViewWithoutLinksReturnsEmptyFiles()
    {
        Assert.Empty(new Model.View.Salary.Salary(new Salary()).Files);
    }

    [Fact]
    public void SalaryFileMapsOnlyTheTwoForeignKeysAsItsPrimaryKey()
    {
        using var db = new MainContext("Server=localhost;Database=ModelOnly;Integrated Security=true");
        var entity = db.Model.FindEntityType(typeof(SalaryFile))!;

        Assert.Equal("Finance", entity.GetSchema());
        Assert.Equal("SalaryFile", entity.GetTableName());
        Assert.Equal(2, entity.GetProperties().Count());
        Assert.Equal(new[] { "SalaryId", "FileId" },
            entity.FindPrimaryKey()!.Properties.Select(property => property.GetColumnName()));
        Assert.Contains(entity.GetForeignKeys(), key =>
            key.Properties.Single().Name == nameof(SalaryFile.SalaryId)
            && key.PrincipalEntityType.ClrType == typeof(Salary));
        Assert.Contains(entity.GetForeignKeys(), key =>
            key.Properties.Single().Name == nameof(SalaryFile.FileId)
            && key.PrincipalEntityType.ClrType == typeof(Model.Database.Main.Storage.File));
    }
}
