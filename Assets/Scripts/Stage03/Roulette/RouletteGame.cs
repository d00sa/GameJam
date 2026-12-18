using System;
using System.Collections.Generic;

/// <summary>
/// The rules only (no screen), so they're easy to change and test.
/// Two sides take turns. A load is a shuffled row of live/blank rounds. On your turn you use items,
/// then aim the next round at the other side or at yourself. Live: the target loses life.
/// Blank aimed at yourself: you go again. Otherwise the turn passes.
/// </summary>
public sealed class RouletteGame
{
    public enum Side { Player = 0, Opponent = 1 }

    public struct Shot
    {
        public Side shooter;
        public Side target;
        public bool live;
        public int damage;
        public Side nextTurn;
        public bool nextSkipped; // the side whose turn it would be skipped it
    }

    public struct ItemUse
    {
        public bool used;
        public RouletteItem item;
        public bool? revealed; // what the next round was / is now (Peek, Eject, Invert)
        public int healed;
    }

    public RouletteSettings Settings { get; }
    public List<bool> Rounds { get; } = new List<bool>(); // true = live, [0] is next
    public int[] Lives { get; } = new int[2];
    public int[] MaxLives { get; } = new int[2];
    public List<int>[] Items { get; } = { new List<int>(), new List<int>() }; // indices into Settings.items
    public Side Turn { get; set; } = Side.Player;
    public bool DoubleDamage { get; private set; }
    public int LoadNumber { get; private set; }

    private readonly bool[] skipNext = new bool[2];
    private readonly bool?[] known = new bool?[2];
    // How many live ones each side *thinks* are left, from public info only
    // (the load count and every round shown so far). A secret flip doesn't change it.
    private readonly int[] believedLive = new int[2];
    private readonly Random rng;

    public RouletteGame(RouletteSettings settings, int? seed = null)
    {
        Settings = settings ?? new RouletteSettings();
        rng = seed.HasValue ? new Random(seed.Value) : new Random();
        MaxLives[0] = Lives[0] = Math.Max(1, Settings.playerLives);
        MaxLives[1] = Lives[1] = Math.Max(1, Settings.opponentLives);
    }

    public static Side Other(Side side) => side == Side.Player ? Side.Opponent : Side.Player;
    public bool IsOver => Lives[0] <= 0 || Lives[1] <= 0;
    public Side? Winner => Lives[1] <= 0 ? Side.Player : Lives[0] <= 0 ? Side.Opponent : (Side?)null;
    public int LiveLeft => Rounds.FindAll(r => r).Count;
    public int BlankLeft => Rounds.Count - LiveLeft;
    public bool WillSkip(Side side) => skipNext[(int)side];
    /// <summary>How many live ones <paramref name="side"/> thinks are left (may be wrong after a secret flip).</summary>
    public int BelievedLive(Side side) => Math.Min(believedLive[(int)side], Rounds.Count);

    /// <summary>What <paramref name="side"/> believes about the next round, if anything.</summary>
    public bool? Knows(Side side)
    {
        if (Rounds.Count == 0) return null;
        if (known[(int)side].HasValue) return known[(int)side];
        int live = BelievedLive(side);
        if (live == 0) return false;
        if (live == Rounds.Count) return true;
        return null;
    }

    private void SetBelief(int live)
    {
        believedLive[0] = believedLive[1] = live;
    }

    // Everyone saw this round come out.
    private void Reveal(bool live)
    {
        for (int s = 0; s < 2; s++)
        {
            if (live)
                believedLive[s] = Math.Max(0, believedLive[s] - 1);
            believedLive[s] = Math.Min(believedLive[s], Rounds.Count);
        }
    }

    /// <summary>New shuffled load plus items for both. Returns (live, blank).</summary>
    public (int live, int blank) Load()
    {
        LoadNumber++;
        int min = Math.Max(2, Settings.minRounds);
        int max = Math.Max(min, Settings.maxRounds);
        int count = rng.Next(min, max + 1);
        int live = Math.Max(1, Math.Min(count - 1, count / 2 + rng.Next(-1, 2)));
        Rounds.Clear();
        for (int i = 0; i < count; i++)
            Rounds.Add(i < live);
        for (int i = Rounds.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (Rounds[i], Rounds[j]) = (Rounds[j], Rounds[i]);
        }
        ForgetNext();
        SetBelief(live);

        if (Settings.items != null && Settings.items.Count > 0)
            for (int s = 0; s < 2; s++)
                for (int i = 0; i < Settings.itemsPerLoad && Items[s].Count < Settings.maxItems; i++)
                    Items[s].Add(rng.Next(Settings.items.Count));
        return (live, count - live);
    }

    /// <summary>Tests / scripted moments: set the rounds yourself.</summary>
    public void SetRounds(params bool[] rounds)
    {
        Rounds.Clear();
        Rounds.AddRange(rounds);
        ForgetNext();
        SetBelief(LiveLeft);
    }

    public Shot Fire(Side target)
    {
        if (Rounds.Count == 0)
            throw new InvalidOperationException("Nothing loaded.");
        Side shooter = Turn;
        bool live = Rounds[0];
        Rounds.RemoveAt(0);
        ForgetNext();
        Reveal(live);

        int damage = live ? (DoubleDamage ? 2 : 1) : 0;
        DoubleDamage = false;
        Lives[(int)target] = Math.Max(0, Lives[(int)target] - damage);

        var shot = new Shot { shooter = shooter, target = target, live = live, damage = damage };
        Side next = !live && target == shooter ? shooter : Other(shooter);
        if (next != shooter && skipNext[(int)next])
        {
            skipNext[(int)next] = false;
            shot.nextSkipped = true;
            next = shooter;
        }
        shot.nextTurn = next;
        Turn = next;
        return shot;
    }

    public bool CanUse(Side user, int slot)
    {
        if (slot < 0 || slot >= Items[(int)user].Count || Rounds.Count == 0)
            return false;
        var item = Settings.items[Items[(int)user][slot]];
        switch (item.effect)
        {
            case RouletteItemEffect.Heal: return Lives[(int)user] < MaxLives[(int)user];
            case RouletteItemEffect.SkipTurn: return !skipNext[(int)Other(user)];
            case RouletteItemEffect.DoubleDamage: return !DoubleDamage;
            default: return true;
        }
    }

    public ItemUse UseItem(Side user, int slot)
    {
        if (!CanUse(user, slot))
            return new ItemUse();
        var item = Settings.items[Items[(int)user][slot]];
        Items[(int)user].RemoveAt(slot);
        var use = new ItemUse { used = true, item = item };
        switch (item.effect)
        {
            case RouletteItemEffect.Peek:
                known[(int)user] = Rounds[0];
                use.revealed = Rounds[0];
                break;
            case RouletteItemEffect.Heal:
                Lives[(int)user]++;
                use.healed = 1;
                break;
            case RouletteItemEffect.Eject:
                use.revealed = Rounds[0];
                Rounds.RemoveAt(0);
                ForgetNext();
                Reveal(use.revealed == true);
                break;
            case RouletteItemEffect.SkipTurn:
                skipNext[(int)Other(user)] = true;
                break;
            case RouletteItemEffect.DoubleDamage:
                DoubleDamage = true;
                break;
            case RouletteItemEffect.Invert:
                Rounds[0] = !Rounds[0];
                for (int s = 0; s < 2; s++)
                {
                    if (!known[s].HasValue)
                        continue; // didn't know what it was, so can't know what it is now
                    known[s] = Rounds[0];
                    believedLive[s] = Math.Max(0, Math.Min(Rounds.Count, believedLive[s] + (Rounds[0] ? 1 : -1)));
                }
                break;
        }
        return use;
    }

    /// <summary>The opponent's next move: an item slot to use, or (slot -1) where to aim.</summary>
    public (int slot, Side target) Think(Side me)
    {
        bool? next = Knows(me);
        var mine = Items[(int)me];
        int Find(RouletteItemEffect e)
        {
            for (int i = 0; i < mine.Count; i++)
                if (Settings.items[mine[i]].effect == e && CanUse(me, i))
                    return i;
            return -1;
        }

        int slot;
        if ((slot = Find(RouletteItemEffect.Heal)) >= 0) return (slot, me);
        if (next == null && (slot = Find(RouletteItemEffect.Peek)) >= 0) return (slot, me);
        if (next == false && (slot = Find(RouletteItemEffect.Invert)) >= 0) return (slot, me);
        if (next == true && (slot = Find(RouletteItemEffect.DoubleDamage)) >= 0) return (slot, me);
        if (next == true && (slot = Find(RouletteItemEffect.SkipTurn)) >= 0) return (slot, me);
        int live = BelievedLive(me);
        if (next == null && Rounds.Count > 1 && live * 2 == Rounds.Count && (slot = Find(RouletteItemEffect.Eject)) >= 0)
            return (slot, me);

        if (next == true) return (-1, Other(me));
        if (next == false) return (-1, me);
        return (-1, live * 2 >= Rounds.Count ? Other(me) : me);
    }

    private void ForgetNext()
    {
        known[0] = known[1] = null;
    }
}
