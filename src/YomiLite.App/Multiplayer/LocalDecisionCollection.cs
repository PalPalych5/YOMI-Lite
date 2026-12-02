using System.Collections.Generic;
using System.Linq;

namespace YomiLite.App.Multiplayer;

// UI-thread state for an ordered set of participants supplied by a decision window.
// Confirmed choices never become part of the public presentation state.
internal sealed class LocalDecisionCollection<TPlayer, TChoice>(IEnumerable<TPlayer> requiredPlayers)
    where TPlayer : notnull
{
    private readonly TPlayer[] _players = requiredPlayers.Distinct().ToArray();
    private readonly Dictionary<TPlayer, TChoice> _submitted = new();
    private int _activeIndex;

    public bool IsComplete => _submitted.Count == _players.Length;
    public bool IsHandoff { get; private set; }
    public bool CanSubmit => !IsHandoff && !IsComplete;

    public TPlayer ActivePlayer => _players[_activeIndex];
    public TPlayer NextPlayer => _players[_activeIndex + 1];

    public bool TrySubmit(TPlayer player, TChoice choice)
    {
        if (!CanSubmit || !EqualityComparer<TPlayer>.Default.Equals(player, ActivePlayer))
        {
            return false;
        }

        _submitted.Add(player, choice);
        IsHandoff = !IsComplete;
        return true;
    }

    public bool AcceptHandoff()
    {
        if (!IsHandoff)
        {
            return false;
        }

        _activeIndex++;
        IsHandoff = false;
        return true;
    }
}
