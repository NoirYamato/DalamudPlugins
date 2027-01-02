using System;
using System.Runtime.InteropServices;
using AnoMech.Core.Native.Implementations;

namespace AnoMech.Tests;

public class ReturnPromptTests
{
    private ClientRevive client = null!;
    private ReturnPrompt prompt = null!;

    [SetUp]
    public void SetUp()
    {
        client = new ClientRevive();
        prompt = new ReturnPrompt(() => client.Address, client.ResetAndClose);
    }

    [TearDown]
    public void TearDown() => client.Dispose();

    [Test]
    public void LeftAloneTheClientAsksADeadPlayer()
    {
        LieDead(10);

        Assert.That(client.PromptUp);
    }

    [Test]
    public void ADeathInAStayIsNeverAsked()
    {
        prompt.Begin();

        LieDead(60);

        Assert.That(client.TimesAsked, Is.Zero);
    }

    [Test]
    public void NoDeathInAStayReturnsThePlayerByItself()
    {
        client.ReturnsByItself = true;
        prompt.Begin();

        LieDead(60);

        Assert.That(client.Returned, Is.False);
    }

    [Test]
    public void TheClientTurningItBackOnMidStayIsUndone()
    {
        prompt.Begin();
        LieDead(5);

        client.Held = 0;
        LieDead(60);

        Assert.That(client.TimesAsked, Is.Zero);
    }

    [Test]
    public void OneAlreadyUpIsClosed()
    {
        LieDead(10);

        prompt.Begin();
        LieDead(10);

        Assert.That(client.PromptUp, Is.False);
        Assert.That(client.TimesAsked, Is.EqualTo(1));
    }

    [Test]
    public void ARealDeathAfterTheStayIsAskedAgain()
    {
        prompt.Begin();
        LieDead(20);
        client.Dead = false;
        prompt.End();
        Play(5);
        Assert.That(client.TimesAsked, Is.Zero);

        LieDead(10);

        Assert.That(client.PromptUp);
    }

    [Test]
    public void EachStayHoldsIt()
    {
        for (var stay = 0; stay < 3; stay++)
        {
            prompt.Begin();
            LieDead(20);
            client.Dead = false;
            Play(1);
            prompt.End();
        }

        Assert.That(client.TimesAsked, Is.Zero);
        Assert.That(client.Held, Is.Zero);
    }

    [Test]
    public void OneTheClientHeldItselfIsLeftHeld()
    {
        client.Held = 1;

        prompt.Begin();
        prompt.End();

        Assert.That(client.Held, Is.EqualTo(1));
    }

    [Test]
    public void AStayBegunTwiceStillGivesItBack()
    {
        prompt.Begin();
        prompt.Begin();
        prompt.End();

        LieDead(10);

        Assert.That(client.PromptUp);
    }

    [Test]
    public void ADeathTheClientCountedMidStayIsForgottenAtItsEnd()
    {
        prompt.Begin();
        client.Dead = true;
        client.Held = 0;
        client.Update(5);
        client.Update(5);
        client.Held = 1;

        prompt.End();
        client.Update(0.1f);

        Assert.That(client.TimesAsked, Is.Zero);
    }

    [Test]
    public void AClientThatCantBeReadDoesntStopTheStart()
    {
        foreach (var find in new Func<nint>[] { () => throw new InvalidOperationException(), () => 0 })
        {
            prompt = new ReturnPrompt(find, client.ResetAndClose);

            Assert.DoesNotThrow(prompt.Begin);
            prompt.Tick();
            prompt.End();
        }

        Assert.That(client.Closes, Is.Zero);
    }

    [TestCase(0x10, 7)]
    [TestCase(0x2F, 9)]
    public void WhatDoesntReadAsReviveIsLeftAlone(int at, byte value)
    {
        client[at] = value;
        var before = client.Bytes;

        prompt.Begin();
        prompt.Tick();
        prompt.End();

        Assert.That(client.Bytes, Is.EqualTo(before));
        Assert.That(client.Closes, Is.Zero);
    }

    [Test]
    public void AClientWhoseCodeIsntKnownIsLeftAlone()
    {
        prompt = new ReturnPrompt(() => client.Address, null);
        var before = client.Bytes;

        prompt.Begin();
        prompt.Tick();
        prompt.End();

        Assert.That(client.Bytes, Is.EqualTo(before));
    }

    [Test]
    public void OutsideAStayNothingIsTouched()
    {
        prompt.Tick();
        prompt.End();

        Assert.That(client.Held, Is.Zero);
        Assert.That(client.Closes, Is.Zero);
    }

    private void LieDead(float seconds)
    {
        client.Dead = true;
        Play(seconds);
    }

    private void Play(float seconds)
    {
        const float frame = 1 / 60f;
        for (var t = 0f; t < seconds; t += frame)
        {
            prompt.Tick();
            client.Update(frame);
        }
    }

    // UIState's Revive in the client's memory, and its update as the client runs it each frame.
    private sealed unsafe class ClientRevive : IDisposable
    {
        private const int Size = 0x30;
        private const float AsksAfter = 3f;
        private readonly byte* at = (byte*)NativeMemory.AllocZeroed(Size);

        public nint Address => (nint)at;
        public bool Dead { get; set; }
        public bool ReturnsByItself { get; set; }
        public bool PromptUp { get; private set; }
        public bool Returned { get; private set; }
        public int TimesAsked { get; private set; }
        public int Closes { get; private set; }

        public ref byte this[int offset] => ref at[offset];
        public byte[] Bytes => new ReadOnlySpan<byte>(at, Size).ToArray();
        public ref byte Held => ref at[0x2F];
        private ref int State => ref *(int*)(at + 0x10);
        private ref float DeadFor => ref *(float*)(at + 0x14);

        public void Update(float seconds)
        {
            if (Held == 1 && State != 3)
            {
                DeadFor = 0;
                return;
            }
            switch (State)
            {
                case 0 when Dead:
                    (State, DeadFor) = (1, 0);
                    break;
                case 1 when Dead:
                    DeadFor += seconds;
                    if (DeadFor >= AsksAfter) State = 2;
                    break;
                case 2 when Dead && ReturnsByItself:
                    (Returned, State) = (true, 3);
                    break;
                case 2 when Dead:
                    if (!PromptUp) TimesAsked++;
                    PromptUp = true;
                    break;
                case 2:
                    State = 3;
                    break;
                default:
                    PromptUp = false;
                    if (!Dead) State = 0;
                    break;
            }
        }

        public void ResetAndClose(nint revive)
        {
            Assert.That(revive, Is.EqualTo(Address));
            Closes++;
            if (State == 3) return;
            State = 0;
            at[0x2C] = 0;
            PromptUp = false;
        }

        public void Dispose() => NativeMemory.Free(at);
    }
}
