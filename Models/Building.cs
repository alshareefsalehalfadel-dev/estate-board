namespace EstateBoard.Models;

public class Building
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int NumberOfLevels { get; set; } = 5;
    public int UnitsPerLevel { get; set; } = 3;
}
