using MediSource.Client.Repositories.Models;

namespace MediSource.Client.AI;

public record RecommendationItem(ProductResponse Product, string Reason);

public class AiRecommendationState
{
    public string  Purpose  { get; set; } = "";
    public bool    HasAsked { get; set; }
    public bool    HasError { get; set; }
    public string? Summary  { get; set; }
    public List<RecommendationItem> Items { get; set; } = [];

    public void Clear()
    {
        Purpose  = "";
        HasAsked = false;
        HasError = false;
        Summary  = null;
        Items    = [];
    }
}
