namespace ProjectIvy.Model.View.Salary;

public class SalaryFile(Database.Main.Storage.File entity) : File.File(entity)
{
    public string Name { get; set; } = entity.Name;
}
