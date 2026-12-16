using StudyDeck.Domain;

namespace StudyDeck.Services;

/// <summary>Черновики текущего импорта. В базу не попадают, пока их не примут.</summary>
public class ImportSession
{
    public int DeckId { get; private set; }

    public bool ModelUsed { get; private set; }

    public bool ModelRequested { get; private set; }

    public List<CardCandidate> Drafts { get; } = [];

    public void Set(int deckId, IReadOnlyList<CardCandidate> drafts, bool modelUsed, bool modelRequested)
    {
        DeckId = deckId;
        ModelUsed = modelUsed;
        ModelRequested = modelRequested;
        Drafts.Clear();
        Drafts.AddRange(drafts);
    }
}
