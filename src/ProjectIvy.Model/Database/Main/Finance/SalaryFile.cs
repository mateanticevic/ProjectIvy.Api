using System.ComponentModel.DataAnnotations.Schema;

namespace ProjectIvy.Model.Database.Main.Finance;

[Table(nameof(SalaryFile), Schema = nameof(Finance))]
public class SalaryFile
{
    public Storage.File File { get; set; }

    public int FileId { get; set; }

    public Salary Salary { get; set; }

    public int SalaryId { get; set; }
}
