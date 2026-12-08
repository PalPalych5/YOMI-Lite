using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace YomiLite.App.Multiplayer;

// Состояние UI-потока для упорядоченного набора участников из окна решений.
// Подтверждённые выборы никогда не попадают в публичное состояние представления.
internal sealed class LocalDecisionCollection<TPlayer, TChoice>(IEnumerable<TPlayer> requiredPlayers)
    where TPlayer : notnull
{
    private readonly TPlayer[] _players = requiredPlayers.Distinct().ToArray();
    private readonly Dictionary<TPlayer, TChoice> _submitted = new();
    private int _activeIndex;

    public bool IsComplete => _submitted.Count == _players.Length;
    public bool IsHandoff { get; private set; }
    public bool CanSubmit => !IsHandoff && !IsComplete;

    public bool TryGetActivePlayer([MaybeNullWhen(false)] out TPlayer player)
    {
        player = CanSubmit ? _players[_activeIndex] : default;
        return CanSubmit;
    }

    public bool TryGetNextPlayer([MaybeNullWhen(false)] out TPlayer player)
    {
        player = IsHandoff ? _players[_activeIndex + 1] : default;
        return IsHandoff;
    }

    public bool TryGetCompletedDecisions([NotNullWhen(true)] out IReadOnlyDictionary<TPlayer, TChoice>? decisions)
    {
        decisions = IsComplete
            ? new ReadOnlyDictionary<TPlayer, TChoice>(new Dictionary<TPlayer, TChoice>(_submitted))
            : null;
        return IsComplete;
    }

    public bool TrySubmit(TPlayer player, TChoice choice)
    {
        if (!TryGetActivePlayer(out var activePlayer) ||
            !EqualityComparer<TPlayer>.Default.Equals(player, activePlayer))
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
