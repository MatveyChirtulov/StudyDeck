namespace StudyDeck.Domain;

/// <summary>Черновик карточки до решения пользователя на экране ревью.</summary>
public class CardCandidate
{
    public string Question { get; set; } = string.Empty;

    public string Answer { get; set; } = string.Empty;
}
