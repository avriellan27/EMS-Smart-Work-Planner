namespace EM_SERVICES.web.Models
{
    public class TaskDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string Category { get; set; } = "";
        public double EffortHours { get; set; }
    }
}
