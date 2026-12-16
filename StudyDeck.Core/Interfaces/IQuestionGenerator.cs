using StudyDeck.Domain;

namespace StudyDeck.Interfaces;

public interface IQuestionGenerator
{
    IReadOnlyList<CardCandidate> Generate(string text);
}
