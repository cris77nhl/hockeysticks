namespace HockeySticksBackend.Models
{
    public class HockeyStick
    {
        public int Id { get; set; }
        public string Brand { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public decimal Price { get; set; }
        // Adding common hockey stick properties, will adjust if CSV differs
        public int Flex { get; set; }
        public string Curve { get; set; } = string.Empty;
        public string Hand { get; set; } = string.Empty; // Left/Right
        public string Kickpoint { get; set; } = string.Empty; // Low, Mid, Hybrid
        public string Category { get; set; } = string.Empty; // Senior, Intermediate, Junior, Youth
    }
}
