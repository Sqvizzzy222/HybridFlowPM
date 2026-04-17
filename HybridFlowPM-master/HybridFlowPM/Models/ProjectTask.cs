namespace HybridFlowPM.Models;

public class ProjectTask
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Status { get; set; } = "To Do"; // "To Do", "In Progress", "Done"

    public int PhaseId { get; set; } // Привязка к Waterfall-этапу
    public int? SprintId { get; set; }
}