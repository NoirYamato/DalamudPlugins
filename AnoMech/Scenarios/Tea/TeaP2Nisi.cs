using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaP2Constants;

namespace AnoMech.Scenarios.Tea;

// Blue, orange, purple and green.
public enum TeaP2NisiColour { Alpha, Beta, Gamma, Delta }

// One copy of a Nisi: `To` took `Colour` from `From` at `At`, on the run's clock.
public sealed record TeaP2NisiPass(SimCharacter From, SimCharacter To, TeaP2NisiColour Colour, float At);

// The Final Decree Nisi: who carries which colour, and until when. Kept here, since a status that runs out is gone
// before anything can see it go. Each tick a carrier's colour copies to every other living player within
// P2Geometry.NisiContact of it, centre to centre, that lacks it, a carrier of another colour included, read off the
// table as it stood as the tick began: a colour received passes on at the next tick. A player that would carry two
// colours dies at once, of Final Sentence, and keeps what it had. A touch between two of one colour does nothing: a
// Nisi is never refreshed. A colour nobody carries any more kills nobody here. Verdict's Final Judgments are kept here
// too, for Gavel to read.
// UNVERIFIED: that a player with none touching carriers of two colours at once dies alone, its givers keeping theirs;
// and that a colour can be taken again the moment its own runs out, a holder still touching a carrier of it taking a
// fresh one in that tick (any immunity after a run-out is under 3.4 s).
public sealed class TeaP2Nisi(SimWorld world)
{
    internal const string TookASecondNisi =
        "Took a second colour of Final Decree Nisi: a touch hands each player's Nisi to whoever lacks it, and a player who would carry two colours dies";
    internal const string NotHeldAsJudged =
        "A player did not carry the Final Decree Nisi its Final Judgment names as Gavel ended: every living player must, or Final Sentence kills everyone";

    private readonly Dictionary<SimCharacter, (TeaP2NisiColour Colour, float Until)> held = [];
    private readonly List<TeaP2NisiPass> passes = [];
    private readonly Dictionary<SimCharacter, TeaP2NisiColour> judged = [];

    // The touches that made a death last tick, so that godmode hears of one touch once, and again only after the two
    // have parted and met again.
    private HashSet<(SimCharacter Member, SimCharacter Giver)> fatalTouches = [];

    public TeaP2NisiColour? Held(SimCharacter member) => held.TryGetValue(member, out var nisi) ? nisi.Colour : null;

    public float SecondsLeft(SimCharacter member)
        => held.TryGetValue(member, out var nisi) ? MathF.Max(0f, nisi.Until - world.Events.Elapsed) : 0f;

    // The living who carry `colour`, in seat order.
    public IReadOnlyList<SimCharacter> Holders(TeaP2NisiColour colour)
        => world.Party.ActiveMembers().Where(member => Held(member) == colour).ToList();

    // Every copy so far, in the order they were made.
    public IReadOnlyList<TeaP2NisiPass> Passes => passes;

    // A touch between the two now would copy a colour or hand one of them a second.
    public bool MustNotMeet(SimCharacter a, SimCharacter b) => Held(a) != Held(b);

    // Judgment Nisi: each seat named takes its colour, but for one dead by then, whose colour is dealt to nobody.
    // UNVERIFIED: that the living keep the colours dealt them; the fight was seen giving them alpha, then beta.
    public void Land(IReadOnlyList<(PartyRole Seat, TeaP2NisiColour Colour)> first)
    {
        foreach (var (seat, colour) in first)
            if (world.Party.Get(seat) is { } member && member.IsAlive())
                Put(member, colour, P2Duration.Nisi);
    }

    // Where a later start finds a colour on `member`.
    public void Give(SimCharacter member, TeaP2NisiColour colour, float secondsLeft)
    {
        if (member.IsAlive()) Put(member, colour, secondsLeft);
    }

    // Verdict: each seat named takes its colour's Final Judgment and Penalty III, both with no timer. A seat dead by then
    // takes neither; its colour is kept all the same, and nothing reads it.
    public void Judge(IReadOnlyList<(PartyRole Seat, TeaP2NisiColour Colour)> judgments)
    {
        foreach (var (seat, colour) in judgments)
        {
            if (world.Party.Get(seat) is not { } member) continue;
            judged[member] = colour;
            if (!member.IsAlive()) continue;
            member.AddStatus(JudgmentStatusOf(colour));
            member.AddStatus(P2StatusId.FinalJudgmentPenaltyIII);
        }
    }

    // The colour `member` was judged, alive or dead; none before Verdict.
    public TeaP2NisiColour? Judgment(SimCharacter member) => judged.TryGetValue(member, out var colour) ? colour : null;

    // A living player that was judged and carries no Nisi of its Final Judgment's colour.
    public bool MissesItsJudgment(SimCharacter member) => member.IsAlive() && Judgment(member) is { } colour && Held(member) != colour;

    // Every Nisi, Final Judgment and Penalty III taken off, the table emptied.
    public void Clear()
    {
        foreach (var (member, nisi) in held)
            member.RemoveStatus(StatusOf(nisi.Colour));
        foreach (var (member, colour) in judged.Where(pair => pair.Key.IsAlive()))
        {
            member.RemoveStatus(JudgmentStatusOf(colour));
            member.RemoveStatus(P2StatusId.FinalJudgmentPenaltyIII);
        }
        held.Clear();
        judged.Clear();
        fatalTouches = [];
    }

    internal void Tick()
    {
        var now = world.Events.Elapsed;
        foreach (var (member, nisi) in held.ToList())
        {
            if (now < nisi.Until && member.IsAlive()) continue;
            held.Remove(member);
            if (member.IsAlive()) member.RemoveStatus(StatusOf(nisi.Colour));
        }

        var members = world.Party.ActiveMembers().ToList();
        var verdicts = new Verdicts();
        var touches = new HashSet<(SimCharacter, SimCharacter)>();
        var copies = new List<TeaP2NisiPass>();
        foreach (var member in members)
        {
            var caught = members
                .Where(giver => !ReferenceEquals(giver, member) && held.TryGetValue(giver, out var given) && given.Colour != Held(member)
                                && TeaParty.Apart(giver.Position, member.Position) <= P2Geometry.NisiContact)
                .Select(giver => (Colour: held[giver].Colour, Giver: giver))
                .ToList();
            if (caught.Count == 0) continue;
            if (Held(member) is null && caught.Select(caughtOne => caughtOne.Colour).Distinct().Count() == 1)
            {
                copies.Add(new TeaP2NisiPass(caught[0].Giver, member, caught[0].Colour, now));
                continue;
            }
            var fresh = false;
            foreach (var (_, giver) in caught)
                fresh |= touches.Add((member, giver)) && !fatalTouches.Contains((member, giver));
            if (fresh) verdicts.Kill(member, P2ActionId.FinalSentenceInstant, TookASecondNisi);
        }
        fatalTouches = touches;
        verdicts.Deal();
        foreach (var copy in copies.Where(copy => copy.To.IsAlive()))
        {
            Put(copy.To, copy.Colour, P2Duration.Nisi);
            passes.Add(copy);
        }
    }

    private void Put(SimCharacter member, TeaP2NisiColour colour, float seconds)
    {
        if (Held(member) is { } other && other != colour) member.RemoveStatus(StatusOf(other));
        member.AddStatus(StatusOf(colour), seconds);
        held[member] = (colour, world.Events.Elapsed + seconds);
    }

    public static ushort StatusOf(TeaP2NisiColour colour) => colour switch
    {
        TeaP2NisiColour.Alpha => P2StatusId.FinalDecreeNisiAlpha,
        TeaP2NisiColour.Beta => P2StatusId.FinalDecreeNisiBeta,
        TeaP2NisiColour.Gamma => P2StatusId.FinalDecreeNisiGamma,
        _ => P2StatusId.FinalDecreeNisiDelta,
    };

    public static ushort JudgmentStatusOf(TeaP2NisiColour colour) => colour switch
    {
        TeaP2NisiColour.Alpha => P2StatusId.FinalJudgmentDecreeNisiAlpha,
        TeaP2NisiColour.Beta => P2StatusId.FinalJudgmentDecreeNisiBeta,
        TeaP2NisiColour.Gamma => P2StatusId.FinalJudgmentDecreeNisiGamma,
        _ => P2StatusId.FinalJudgmentDecreeNisiDelta,
    };
}
