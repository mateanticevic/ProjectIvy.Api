using System.ComponentModel.DataAnnotations;

namespace ProjectIvy.Model.Binding.Salary;

public class SalaryFileBinding
{
    [Required]
    public string Name { get; set; }
}
