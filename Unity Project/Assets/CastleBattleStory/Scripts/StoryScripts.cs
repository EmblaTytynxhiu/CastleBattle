using System.Collections;
using UnityEngine;

/// <summary>
/// Every Story cutscene, with the lines exactly as written for the story.
/// Characters: "blue" / "red" are the Kings (the game's art). Everyone else uses YOUR picture from
/// Assets/CastleBattleStory/Resources/Story/Characters/&lt;name&gt;.png (naruto, sasuke, akainu, luffy, valentine, johnny,
/// gyro, gogeta, broly, ichigo, cooler, frieza, aizen, griffith, guts). A missing picture shows a grey stand-in.
/// </summary>
public static class StoryScripts
{
    const float KingH = 360f, CharH = 330f;
    const float MountedH = 265f, MountedCrowdH = 220f;

    // ================================================================ line-ups

    /// <summary>The Blue King on the left with his friends, the Red King on the right with his crew.</summary>
    static void Lineup(StoryStage st, string bluePose, string[] blueFriends, string redPose, string[] redCrew)
    {
        st.HideAllActors();
        float h = blueFriends.Length + redCrew.Length > 7 ? 280f : CharH;
        if (bluePose != null) st.Actor("blue", bluePose, 0.09f, KingH);
        // friends stand side by side next to their King (never stretched far apart)
        float stepB = Mathf.Min(0.095f, 0.36f / Mathf.Max(1, blueFriends.Length));
        for (int i = 0; i < blueFriends.Length; i++)
            st.Actor(blueFriends[i], null, 0.19f + i * stepB, h);
        if (redPose != null) st.Actor("red", redPose, 0.91f, KingH);
        float stepR = Mathf.Min(0.095f, 0.33f / Mathf.Max(1, redCrew.Length));
        for (int i = 0; i < redCrew.Length; i++)
            st.Actor(redCrew[i], null, 0.81f - i * stepR, h);
    }

    /// <summary>A character at an exact spot (x = 0..1 across, raise = how far above the ground).</summary>
    static void At(StoryStage st, string id, float x, float h, float raise = 0f, bool visible = true, string art = null)
        => st.Actor(id, art, x, h, raise, visible);

    // ---- big line-ups (chapters 4-6): back row standing a little higher and smaller, front row in front

    const float BackRaise = 135f, BackH = 245f, FrontH = 290f;

    /// <summary>Blue King's crew in chapters 5-6: Ichigo alone on the far left, the King, then two rows.</summary>
    static void BlueCrewBig(StoryStage st, string pose, bool ichigoVisible, bool brolyHere = true)
    {
        At(st, "ichigo", 0.065f, 300f, 0f, ichigoVisible);
        At(st, "blue", 0.165f, 330f, 0f, true, pose);
        // back row
        At(st, "naruto", 0.215f, BackH, BackRaise);
        At(st, "luffy", 0.285f, BackH, BackRaise);
        At(st, "johnny", 0.39f, MountedCrowdH, BackRaise);
        // front row
        At(st, "gyro", 0.25f, MountedCrowdH);
        At(st, "gogeta", 0.345f, FrontH);
        if (brolyHere) At(st, "broly", 0.435f, 320f);
        foreach (var f in new[] { "gyro", "gogeta", "broly", "blue" }) st.Front(f);
    }

    /// <summary>The Red King's crew in chapter 5: two rows on the right, leaving the middle free.</summary>
    static void RedCrewBig(StoryStage st, string pose, bool coolerFriezaVisible)
    {
        At(st, "red", 0.94f, 330f, 0f, true, pose);
        At(st, "akainu", 0.875f, BackH, BackRaise);
        At(st, "valentine", 0.805f, BackH, BackRaise);
        At(st, "sasuke", 0.84f, FrontH);
        At(st, "cooler", 0.735f, 300f, 0f, coolerFriezaVisible);
        At(st, "frieza", 0.645f, 280f, 0f, coolerFriezaVisible);
        foreach (var f in new[] { "sasuke", "cooler", "frieza", "red" }) st.Front(f);
    }

    static readonly string[] None = new string[0];

    /// <summary>Chapter 3 (after Johnny and Gyro arrive): Naruto with Luffy on top of him behind the Blue King.</summary>
    static void Ch3Blue(StoryStage st, string pose)
    {
        At(st, "naruto", 0.065f, CharH);
        At(st, "luffy", 0.065f, CharH, CharH * 0.72f);
        At(st, "blue", 0.17f, KingH, 0f, true, pose);
        At(st, "johnny", 0.29f, MountedH);
        At(st, "gyro", 0.43f, MountedH);
        st.Front("blue");
    }

    /// <summary>Chapter 4: the Blue crew on the left, Gogeta's landing spot, Broly's space, the Red crew on the right.</summary>
    static void Ch4Layout(StoryStage st, string bluePose, string redPose, bool brolyVisible)
    {
        st.HideAllActors();
        At(st, "naruto", 0.05f, 300f);
        At(st, "luffy", 0.05f, 300f, 300f * 0.72f);
        At(st, "blue", 0.15f, KingH, 0f, true, bluePose);
        At(st, "johnny", 0.255f, MountedCrowdH);
        At(st, "gyro", 0.37f, MountedCrowdH);
        At(st, "gogeta", 0.475f, 300f, 0f, false);
        At(st, "broly", 0.575f, 390f, 0f, brolyVisible);
        At(st, "valentine", 0.69f, 300f);
        At(st, "akainu", 0.77f, 300f);
        At(st, "sasuke", 0.85f, 300f);
        At(st, "red", 0.935f, KingH, 0f, true, redPose);
        st.Front("blue"); st.Front("red");
    }

    // ================================================================ PROLOGUE (plays in the main menu)

    public static IEnumerator Prologue(StoryStage st)
    {
        st.Open(false);
        st.SetDim(0f);

        // 1. the throne
        st.SetBackground("bg_throne_room");
        st.HideAllActors();
        st.Actor("blue", "king_blue_idle", 0.5f, 520f, 40f);
        yield return st.Wait(0.6f);
        yield return st.Say("blue", StoryLines.L("prologue_01", "What a wonderful day it is today, can't wait to go and play GTA 6!"));

        // 2. the phone
        st.Phone("ui_phone_notification");
        st.Sfx("question");
        yield return st.Buzz(0.6f);
        yield return st.Think("blue", StoryLines.L("prologue_02", "???"));

        // 3. the message
        st.Pose("blue", "king_blue_phone");
        yield return st.Say("blue", StoryLines.L("prologue_03", "What does the Red King want rn, that cunt."));
        st.Phone("ui_phone_message");
        yield return st.WaitClick();
        st.Phone(null);

        // 4. down the stairs
        yield return st.Cut(() =>
        {
            st.SetBackground("bg_stairs");
            st.Actor("blue", "king_blue_run", 0.12f, 300f, 560f);
        });
        yield return st.RunPath("blue", new[] { new Vector2(0.12f, 560f), new Vector2(0.45f, 300f), new Vector2(0.75f, 40f), new Vector2(1.1f, 0f) }, 1100f);

        // 5. the treasury
        yield return st.Cut(() =>
        {
            st.SetBackground("bg_treasury");
            st.Actor("blue", "king_blue_run", -0.1f, 420f);
        });
        yield return st.RunTo("blue", 0.32f, 0.9f);
        st.Pose("blue", "king_blue_idle");

        // 6. the note - the song starts
        StoryMusic.Play("intro_song", 0f);
        yield return st.Letter(StoryLines.L("prologue_04", "I stole your PS5 and I'm gonna be playing GTA 6 on it.\n\nThanks for the gift\n\nxoxo\nRed King"));

        // 7. the scream
        st.Pose("blue", "king_blue_scream");
        st.StartCoroutine(st.Shake(0.9f, 20f));
        yield return st.Shout("blue", StoryLines.L("prologue_05", "YOU WON'T GET AWAY WITH THIS, YOU SON OF A BITCH! I'M COMING FOR YOU!"), false, false);
        yield return st.WaitForNextButton();
    }

    // ================================================================ before a fight

    public static IEnumerator Intro(StoryStage st, int chapter, int round)
    {
        st.Open(true);
        st.SetBackground(null);
        st.SetDim(0.55f);
        if (round == 2) { st.HideAllActors(); yield break; }       // round 2 starts with its banner

        switch (chapter)
        {
            case 1:
                StoryMusic.Ensure("intro_song", 0f);
                Lineup(st, "king_blue_point", None, "king_red_idle", None);
                yield return st.Wait(0.4f);
                yield return st.Say("blue", StoryLines.L("ch1_start_01", "I finally caught up to you, son of a bitch!"));
                st.Pose("red", "king_red_laugh");
                yield return st.Say("red", StoryLines.L("ch1_start_02", "Aww, you crying that I stole your PS5? Well, come and try to get it!"), true);
                break;

            case 2:
                Lineup(st, "king_blue_point", new[] { "naruto" }, "king_red_smug", new[] { "sasuke" });
                st.Actor("akainu", null, 0.62f, CharH, 0f, false);
                st.Actor("luffy", null, 0.36f, CharH, 0f, false);
                yield return st.Wait(0.4f);
                st.Pose("red", "king_red_laugh");
                yield return st.Say("red", StoryLines.L("ch2_start_01", "Still haven't given up, have you? Haha! Well, this time I got reinforcements again!"), true);
                yield return st.Flash(() => st.Show("akainu", true));
                yield return st.Say("akainu", StoryLines.L("ch2_start_02", "I won't let a bunch of criminals like you ruin the world!"), true);
                StoryMusic.Play("hype_song", 78f);
                yield return st.Questions("???", "blue", "naruto", "sasuke", "red", "akainu");
                yield return st.DropIn("luffy");
                yield return st.Say("luffy", StoryLines.L("ch2_start_03", "Shishishishi!"));
                yield return st.Say("luffy", StoryLines.L("ch2_start_04", "I won't let you hurt my friends again this time!"));
                break;

            case 3:
                Lineup(st, "king_blue_point", new[] { "naruto", "luffy" }, "king_red_smug", new[] { "sasuke", "akainu", "valentine" });
                st.Actor("johnny", null, 0.29f, MountedH, 0f, false);
                st.Actor("gyro", null, 0.43f, MountedH, 0f, false);
                yield return st.Wait(0.4f);
                yield return st.Say("blue", StoryLines.L("ch3_start_01", "You keep running, you bitch!"));
                st.Pose("red", "king_red_laugh");
                yield return st.Say("red", StoryLines.L("ch3_start_02", "I outdo you by numbers, you pathetic Blue King!"), true);
                st.Pose("red", "king_red_smug");
                StoryMusic.Play("walkin_song", 215f);
                // make room: Naruto steps behind the Blue King and Luffy jumps up on top of him
                st.StartCoroutine(st.RunTo("blue", 0.17f, 0.7f));
                yield return st.RunTo("naruto", 0.065f, 0.7f);
                yield return st.JumpTo("luffy", 0.065f, CharH * 0.72f, 0.55f);
                st.Front("blue");
                st.StartCoroutine(st.WalkIn("johnny", true, 2.2f));
                yield return st.WalkIn("gyro", true, 2.4f);
                yield return st.Say("gyro", StoryLines.L("ch3_start_03", "You won't get away this time, funny little bitch!"));
                yield return st.Questions("?", "red", "sasuke", "akainu", "valentine");
                break;

            case 4:
                Ch4Layout(st, "king_blue_point", "king_red_smug", false);
                yield return st.Wait(0.4f);
                yield return st.Say("red", StoryLines.L("ch4_start_01", "You don't seem to want to leave me alone. In love with me much?"), true);
                st.Pose("blue", "king_blue_scream");
                yield return st.Shout("blue", StoryLines.L("ch4_start_02", "SHUT THE FUCK UP AND GIVE ME MY PS5 BACK!"));
                st.Pose("blue", "king_blue_point");
                st.Pose("red", "king_red_laugh");
                yield return st.Say("red", StoryLines.L("ch4_start_03", "Awww, did I touch a nerve?"), true);
                yield return st.Say("red", StoryLines.L("ch4_start_04", "Well, this time I got someone with legendary status. Someone strong and amazing."), true);
                yield return st.Shout("red", StoryLines.L("ch4_start_05", "BEHOLD... BROLY!"), true);
                yield return st.DropIn("broly");
                yield return st.Shout("broly", StoryLines.L("ch4_start_broly", "I've been itching for a fight!"), true);
                st.Pose("blue", "king_blue_scream");
                yield return st.Questions("!", "blue", "naruto", "luffy", "johnny", "gyro");
                st.Pose("blue", "king_blue_point");
                yield return st.WaitAlways(3f);              // ... and then, after 3 seconds:
                StoryMusic.Play("gogeta_song", 7f);
                yield return st.Flash();
                yield return st.DropIn("gogeta");
                yield return st.Say("gogeta", StoryLines.L("ch4_start_06", "I've been waiting for a fine challenge to test my new form."));
                st.Pose("red", "king_red_smug");
                break;

            case 5:
                st.HideAllActors();
                BlueCrewBig(st, "king_blue_point", false);
                RedCrewBig(st, "king_red_smug", false);
                string[] team = { "blue", "naruto", "luffy", "johnny", "gyro", "gogeta", "broly" };
                foreach (var t in team) st.Show(t, false);
                yield return st.Wait(0.6f);
                yield return st.Teleport(team, null);
                yield return st.Wait(0.4f);
                yield return st.Say("blue", StoryLines.L("ch5_start_01", "For how long will you continue these games?"));
                yield return st.Say("blue", StoryLines.L("ch5_start_02", "For how long will you waste our time with your puny games, with your jokes?"));
                st.Pose("red", "king_red_laugh");
                yield return st.Say("red", StoryLines.L("ch5_start_03", "HAHA! And look at you, a man crying for a possession he lost."), true);
                st.Pose("red", "king_red_smug");
                yield return st.Say("red", StoryLines.L("ch5_start_04", "But whatever the case, this time I came prepared after the last incident."), true);
                yield return st.Shout("red", StoryLines.L("ch5_start_05", "BEHOLD! You might be familiar with them."), true);
                st.StartCoroutine(st.Poof("cooler"));
                yield return st.Wait(0.25f);
                yield return st.Poof("frieza");
                st.Front("cooler"); st.Front("frieza");
                yield return st.Say("frieza", StoryLines.L("ch5_start_06", "Well, if it isn't the little monkeys teamed up."), true);
                yield return st.Say("frieza", StoryLines.L("ch5_start_07", "Well, monkeys run in a pack, don't they? Hohohoho!"), true);
                yield return st.Say("blue", StoryLines.L("ch5_start_08", "Well, it seems you brought quite the team forward for this battle..."));
                yield return st.Say("blue", StoryLines.L("ch5_start_09", "But I'll have you know I also brought reinforcements of my own. Isn't that right, Ichigo?"));
                StoryMusic.Play("ichigo_song", 0f);
                yield return st.Flash();
                yield return st.DropIn("ichigo");
                yield return st.Wait(0.5f);
                break;

            case 6:
                st.HideAllActors();
                BlueCrewBig(st, "king_blue_point", true);
                st.Prop("tower", "ui_tower", new Vector2(0.83f, 0.03f), new Vector2(0.5f, 0f), 760f);
                st.Actor("red", "king_red_smug", 0.83f, 260f, 640f);
                yield return st.Wait(0.6f);
                yield return st.Say("blue", StoryLines.L("ch6_start_01", "Surrender now, Red King. There doesn't need to be any unnecessary fighting."));
                yield return st.Say("blue", StoryLines.L("ch6_start_02", "Just give me the PS5 and we'll be done with all this foolery."));
                st.Pose("red", "king_red_laugh");
                yield return st.Say("red", StoryLines.L("ch6_start_03", "You think I did all this just so I can give up? Just so I can give up on something I started?"), true);
                yield return st.Shout("red", StoryLines.L("ch6_start_04", "NO! I'll have the PS5! I'll have GTA 6, and I'll play it and 100% complete it!"), true);
                yield return st.Say("blue", StoryLines.L("ch6_start_05", "Your doom."));
                StoryMusic.Play("final_song", 240f);
                yield return st.Wait(0.8f);
                break;
        }
    }

    public static string FightBanner(int chapter, int round)
    {
        if (round == 2) return "ROUND 2 - FIGHT!";
        if (chapter == 2) return "FINAL BATTLE - FIGHT!";
        if (chapter == 6) return "FINAL BATTLE - FIGHT!";
        return "FIGHT!";
    }

    // ================================================================ after a won fight
    // Returns through 'goRound2' whether a second fight follows.

    public static IEnumerator Outro(StoryStage st, int chapter, int round)
    {
        st.Open(true);
        st.SetBackground(null);
        st.SetDim(0.55f);

        switch (chapter * 10 + round)
        {
            case 11:
                Lineup(st, "king_blue_laugh", None, "king_red_smug", None);
                st.Actor("sasuke", null, 0.78f, CharH, 0f, false);
                st.Actor("naruto", null, 0.22f, CharH, 0f, false);
                yield return st.Wait(0.3f);
                yield return st.Say("blue", StoryLines.L("ch1_fight1_end_01", "Hahaha, I finally got you, you prick! Now give me my PS5 back!"));
                yield return st.Say("red", StoryLines.L("ch1_fight1_end_02", "Not so fast there... I'm not alone!"), true);
                yield return st.Poof("sasuke");
                st.Pose("red", "king_red_laugh");
                yield return st.Say("red", StoryLines.L("ch1_fight1_end_03", "Try to get it now! Muahahaha!"), true);
                st.Pose("blue", "king_blue_idle");
                StoryMusic.Play("naruto_song", 0f);
                yield return st.Poof("naruto");
                yield return st.Say("naruto", StoryLines.L("ch1_fight1_end_04", "Sasuke, this isn't like you, dattebayo! Come back to the Hidden Leaf, leave the Red King!"));
                yield return st.Say("sasuke", StoryLines.L("ch1_fight1_end_05", "I have to do this, Naruto. I'm in my emo phase now."), true);
                break;

            case 12:
                Lineup(st, "king_blue_idle", new[] { "naruto" }, "king_red_smug", new[] { "sasuke" });
                yield return st.Wait(0.3f);
                yield return st.Say("sasuke", StoryLines.L("ch1_fight2_end_01", "This time it's your win, Naruto."), true);
                st.Sfx("poof");
                yield return st.RunOff("sasuke", "red");
                yield return st.Wait(0.3f);
                yield return Scream(st, StoryLines.L("ch1_fight2_end_02", "MY FUCKING PS5! NOOOOO!"));
                break;

            case 21:
                Lineup(st, "king_blue_point", new[] { "naruto", "luffy" }, "king_red_dizzy", new[] { "sasuke", "akainu" });
                st.Actor("valentine", null, 0.6f, CharH, 0f, false);
                yield return st.Wait(0.3f);
                yield return st.Say("blue", StoryLines.L("ch2_fight1_end_01", "This time there's nowhere to run!"));
                yield return st.Poof("valentine");
                st.Pose("red", "king_red_laugh");
                yield return st.Say("red", StoryLines.L("ch2_fight1_end_02", "Farewell again, crybaby!"), true);
                yield return st.RunOff("akainu", "sasuke", "red", "valentine");
                yield return st.Wait(0.4f);
                yield return Scream(st, StoryLines.L("ch2_fight1_end_03", "WTF IS THIS BULLSHIT?! HUH?! WHAT?! WHERE IN THE FUCK DID HE COME FROM?! OBSERVATION HAKI? LIGHT SPEED MY ASS!"));
                break;

            case 31:
                Lineup(st, null, None, "king_red_laugh", new[] { "sasuke", "akainu", "valentine" });
                Ch3Blue(st, "king_blue_idle");
                yield return st.Wait(0.3f);
                yield return st.Say("red", StoryLines.L("ch3_fight1_end_01", "You can never catch us! You need better wheels!"), true);
                yield return st.RunOff("akainu", "valentine", "sasuke", "red");
                yield return st.Wait(0.3f);
                yield return st.WaitForNextButton();
                break;

            case 41:
                Ch4Layout(st, "king_blue_point", "king_red_dizzy", true);
                st.Show("gogeta", true);
                yield return st.Wait(0.4f);
                yield return BrolyRage(st);
                st.Pose("red", "king_red_smug");
                yield return st.Shout("red", StoryLines.L("ch4_fight1_end_01", "Ouuu shi-- we gotta get the fuck out! Move, move! Fast, fast!"), true);
                yield return st.RunOff("akainu", "valentine", "sasuke", "red");
                yield return st.Wait(0.3f);
                // Broly stays: from now on he fights with the Blue King
                yield return st.RunTo("broly", 0.5f, 0.8f);
                yield return st.WaitForNextButton();
                break;

            case 51:
                StoryMusic.Stop(0.3f);
                st.HideAllActors();
                BlueCrewBig(st, "king_blue_point", true);
                RedCrewBig(st, "king_red_dizzy", true);
                st.Actor("aizen", null, 0.52f, 320f, 50f, false);       // floats in the free space in the middle
                yield return st.Wait(1.2f);
                StoryMusic.Play("aizen_song", 46f);
                yield return st.Flash(() => st.Show("aizen", true));
                st.Front("aizen");
                yield return st.Wait(0.5f);
                yield return st.Say("aizen", StoryLines.L("ch5_fight1_end_01", "Still haven't learned much, have you? I've always been one step ahead."), true);
                st.Pose("red", "king_red_smug");
                break;

            case 52:
                st.HideAllActors();
                BlueCrewBig(st, "king_blue_point", true);
                RedCrewBig(st, "king_red_dizzy", true);
                st.Actor("aizen", null, 0.52f, 320f, 50f);
                yield return st.Wait(0.4f);
                st.Pose("red", "king_red_smug");
                yield return st.Say("red", StoryLines.L("ch5_fight2_end_01", "This will be the last time I'll taste defeat."), true);
                yield return st.Shout("red", StoryLines.L("ch5_fight2_end_02", "Next time I'll be prepared to the utmost limit, so be prepared!"), true);
                yield return st.Teleport(null, new[] { "red", "akainu", "valentine", "sasuke", "cooler", "frieza", "aizen" });
                yield return st.Wait(0.5f);
                yield return st.WaitForNextButton();
                break;

            case 61:
                st.HideAllActors();
                BlueCrewBig(st, "king_blue_point", true);
                st.Prop("tower", "ui_tower", new Vector2(0.83f, 0.03f), new Vector2(0.5f, 0f), 760f);
                st.Prop("button", "ui_summon_button", new Vector2(0.62f, 0.03f), new Vector2(0.5f, 0f), 170f);
                st.Actor("red", "king_red_smug", 0.83f, 260f, 640f);
                st.Actor("griffith", null, 0.7f, 360f, 0f, false);
                yield return st.Wait(0.4f);
                yield return st.Shout("red", StoryLines.L("ch6_fight1_end_01", "No... NO! I'm not done yet! Time to play my last card!"), true);
                st.Pose("red", "king_red_laugh");
                st.Actor("red", "king_red_laugh", 0.83f, 260f, 0f);
                yield return st.RunTo("red", 0.67f, 0.6f);
                var b = st.Get("button");
                if (b != null)
                {
                    var s = b.rectTransform.localScale;
                    b.rectTransform.localScale = new Vector3(s.x * 1.1f, s.y * 0.7f, 1f);
                    yield return st.Wait(0.15f);
                    b.rectTransform.localScale = s;
                }
                StoryMode.Unlock("s_button");
                st.Sfx("summon_alarm");
                st.StartCoroutine(st.Shake(0.6f, 12f));
                yield return st.Wait(0.6f);
                StoryMusic.Play("griffith_song", 46f);
                st.Actor("red", "king_red_smug", 0.9f, 260f);
                yield return st.Flash(() => st.Show("griffith", true));
                yield return st.Wait(0.6f);
                yield return st.Say("griffith", StoryLines.L("ch6_fight1_end_02", "So you're the ones who stand in his way. Very well."), true);
                break;

            case 62:
                yield return Ending(st);
                break;
        }
    }

    static IEnumerator Scream(StoryStage st, string line)
    {
        st.Pose("blue", "king_blue_scream");
        st.StartCoroutine(st.Shake(1f, 20f));
        yield return st.Shout("blue", line, false, false);
        yield return st.WaitForNextButton();
    }

    static IEnumerator BrolyRage(StoryStage st)
    {
        st.Sfx("broly_rage");
        st.StartCoroutine(st.Shake(2f, 14f));
        var aura = st.Prop("aura", "fx_green_blast", new Vector2(0.56f, 0.03f), new Vector2(0.5f, 0.2f), 200f);
        var broly = st.Get("broly");
        if (broly != null) broly.transform.SetAsLastSibling();
        for (float t = 0; t < 1.6f; t += Time.unscaledDeltaTime)
        {
            float k = t / 1.6f;
            aura.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.6f, 2.6f, k) * (1f + Mathf.Sin(t * 30f) * 0.05f);
            aura.transform.Rotate(0, 0, 90f * Time.unscaledDeltaTime);
            yield return null;
        }
        // the collar breaks
        st.Sfx("collar_break");
        var snap = st.Prop("collar", "fx_collar_break", new Vector2(0.56f, 0.03f), new Vector2(0.5f, 0f), 300f, new Vector2(0f, 220f));
        snap.transform.SetAsLastSibling();
        yield return st.Flash();
        yield return st.Wait(0.8f);
        snap.gameObject.SetActive(false);
        aura.gameObject.SetActive(false);
    }

    // ================================================================ in the middle of the last fight

    public static IEnumerator GutsArrives(StoryStage st)
    {
        st.Open(true);
        st.SetDim(0.35f);
        st.HideAllActors();
        st.Actor("griffith", null, 0.78f, 360f);
        st.Actor("guts", null, 0.3f, 380f, 0f, false);
        yield return st.Wait(0.3f);
        yield return st.DropIn("guts");
        yield return st.Shout("guts", StoryLines.L("ch6_guts_01", "GRIFFITH!!!"));
        yield return st.Say("griffith", StoryLines.L("ch6_guts_02", "Guts..."), true);
        st.HideAllActors();
    }

    // ================================================================ THE END

    static IEnumerator Ending(StoryStage st)
    {
        st.HideAllActors();
        BlueCrewBig(st, "king_blue_point", true);
        At(st, "guts", 0.47f, 320f);
        st.Actor("red", "king_red_cry", 0.78f, KingH, 0f, false);
        yield return st.Flash(() => st.Show("red", true));
        StoryMusic.Stop(2f);
        yield return st.Wait(1f);
        yield return st.Say("red", StoryLines.L("ending_01", "I... I only wanted to play GTA 6..."), true);
        st.Pose("blue", "king_blue_idle");
        yield return st.Say("blue", StoryLines.L("ending_02", "You could've just asked. We could've played together."));
        yield return st.Say("red", StoryLines.L("ending_03", "...Really?"), true);
        yield return st.Say("blue", StoryLines.L("ending_04", "Really. Now come on, the controller's waiting."));

        // the couch - your own Kings (the game's King models) playing the PS5 together
        yield return st.Cut(() =>
        {
            st.HideAllActors();
            st.SetDim(0f);
            if (StoryUI.Art("ending_couch_back") != null)
            {
                st.SetBackground("ending_couch_back");
                st.Actor("couchBlue", "king_blue_idle", 0.38f, 640f, 188f);
                st.Actor("couchRed", "king_red_idle", 0.62f, 640f, 188f);
                var padB = st.Prop("padBlue", "prop_controller_white", new Vector2(0.38f, 0.03f), new Vector2(0.5f, 0f), 120f, new Vector2(0f, 398f));
                var padR = st.Prop("padRed", "prop_controller_black", new Vector2(0.62f, 0.03f), new Vector2(0.5f, 0f), 120f, new Vector2(0f, 398f));
                var front = st.Prop("couchFront", "ending_couch_front", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), 1080f);
                padB.transform.SetAsLastSibling();
                padR.transform.SetAsLastSibling();
                front.transform.SetAsLastSibling();
            }
            else st.SetBackground("ending_couch");
        }, 0.6f);
        st.Sfx("ending_jingle");
        yield return st.Wait(1.2f);
        yield return st.Title("THE END", "Thanks for playing Castle Battle!");
        yield return st.WaitClick();
        st.HideTitle();

        // after the credits
        if (!st.Has("couchRed")) { st.Point("couchRed", 0.66f, 0.62f); st.Point("couchBlue", 0.36f, 0.62f); }
        yield return st.Wait(0.6f);
        yield return st.Say("couchRed", StoryLines.L("ending_05", "...so who gets the controller next?"), true);
        yield return st.Say("couchBlue", StoryLines.L("ending_06", "Me. Obviously."));
        st.Pose("couchRed", "king_red_scream");
        yield return st.Shout("couchRed", StoryLines.L("ending_07", "WHAT?!"), true);
        StoryMode.Unlock("s_crybaby");
        yield return st.Title("THE END (for real this time)", "");
        yield return st.WaitForNextButton();
        st.HideTitle();
    }

    // ================================================================ specials per chapter
    // Every story fight has special attacks now (both fights of a chapter), for BOTH sides.

    /// <summary>Your crew's powers: Naruto, Luffy, Johnny + Gyro, Gogeta, Broly, Ichigo, then Guts.</summary>
    public static StorySpecial.Kind[] PlayerSpecials(int chapter, bool gutsHere)
    {
        var K = new System.Collections.Generic.List<StorySpecial.Kind>();
        if (chapter >= 1) K.Add(StorySpecial.Kind.Rasengan);           // Naruto
        if (chapter >= 2) K.Add(StorySpecial.Kind.GiantFist);          // Luffy
        if (chapter >= 3) K.Add(StorySpecial.Kind.SteelBall);          // Johnny + Gyro
        if (chapter >= 4) K.Add(StorySpecial.Kind.SoulPunisher);       // Gogeta
        if (chapter >= 5) { K.Add(StorySpecial.Kind.GreenBomb); K.Add(StorySpecial.Kind.CrescentSlash); }   // Broly, Ichigo
        if (chapter >= 6 && gutsHere) K.Add(StorySpecial.Kind.IronSword);
        return K.ToArray();
    }

    /// <summary>
    /// The Red King's crew: everyone on his side has a power, and he keeps every earlier one.
    /// Red King = Controller Bomb, Sasuke = Chidori, Akainu = Magma, Valentine = Dirty Deeds,
    /// Broly (chapter 4 only) = Power Bomb, Cooler = Supernova, Frieza = Death Disc, Aizen = Hado #90, Griffith = Feather Slash.
    /// </summary>
    public static StorySpecial.Kind[] EnemySpecials(int chapter, int round)
    {
        var K = new System.Collections.Generic.List<StorySpecial.Kind> { StorySpecial.Kind.ControllerBomb };
        if (chapter > 1 || round == 2) K.Add(StorySpecial.Kind.Chidori);
        if (chapter >= 2) K.Add(StorySpecial.Kind.Lava);
        if (chapter >= 3) K.Add(StorySpecial.Kind.DirtyDeeds);
        if (chapter == 4) K.Add(StorySpecial.Kind.GreenBomb);
        if (chapter >= 5) { K.Add(StorySpecial.Kind.Supernova); K.Add(StorySpecial.Kind.DeathDisc); }
        if ((chapter == 5 && round == 2) || chapter >= 6) K.Add(StorySpecial.Kind.PurpleBlast);
        if (chapter >= 6 && round == 2) K.Add(StorySpecial.Kind.FeatherSlash);
        return K.ToArray();
    }
}
