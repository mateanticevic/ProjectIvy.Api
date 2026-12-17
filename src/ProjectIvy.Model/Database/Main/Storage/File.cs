using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProjectIvy.Model.Database.Main.Storage;

[Table(nameof(File), Schema = nameof(Storage))]
public class File : UserEntity, IHasName, IHasValueId
{
    public DateTime Created { get; set; }

    public ICollection<Finance.ExpenseFile> ExpenseFiles { get; set; }

    public FileType FileType { get; set; }

    public int FileTypeId { get; set; }

    [Key]
    public int Id { get; set; }

    public string Name { get; set; }

    public int ProviderId { get; set; }

    public int SizeInBytes { get; set; }

    public ICollection<Finance.SalaryFile> SalaryFiles { get; set; }

    public ICollection<Travel.Trip> Trips { get; set; }

    public string Uri { get; set; }

    public string ValueId { get; set; }
}
