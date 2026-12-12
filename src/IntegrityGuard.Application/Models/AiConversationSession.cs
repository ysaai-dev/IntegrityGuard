using IntegrityGuard.Application.Interfaces;

namespace IntegrityGuard.Application.Models;

/// <summary>Window-owned memory only. Never persists conversation text.</summary>
public sealed class AiConversationSession
{
    private readonly List<AiConversationTurn> _turns = [];
    public int Count => _turns.Count;
    public IReadOnlyList<AiConversationTurn> Snapshot() => _turns.ToArray();
    public void Clear() => _turns.Clear();
    public void Add(string question, string answer, string? topic = null, IReadOnlyList<string>? helpTopicIds = null)
    {
        if (string.IsNullOrWhiteSpace(question) || string.IsNullOrWhiteSpace(answer)) return;
        _turns.Add(new(question.Length > 1000 ? question[..1000] : question,
            answer.Length > 1000 ? answer[..1000] : answer, topic is { Length: > 500 } ? topic[..500] : topic,
            helpTopicIds?.Where(id => id.Length <= 32).Take(3).ToArray()));
        while (_turns.Count > 2 || _turns.Sum(t => t.Question.Length + t.Answer.Length + (t.Topic?.Length ?? 0)) > 3000)
            _turns.RemoveAt(0);
    }
}
