namespace MunPath.Services.Recommendation;

public static class ProgramMatchLabels
{
    public static string ForRank(int rank) => rank switch
    {
        1 => "Closest alignment",
        2 => "Strong alternative",
        3 => "Worth exploring",
        _ => $"Rank {rank}"
    };
}
