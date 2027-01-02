using System.IO;
using MOTI.Core.Activity;
using MOTI.Core.Companion;

namespace MOTI.Desktop;

/// <summary>
/// The app decides when to speak; the AI helps decide what to say. Everything here has a scripted
/// fallback, and nothing is sent unless the user has said yes.
/// </summary>
public partial class MainWindow
{
    private bool _nudging;

    private bool AiReady => !_history.AiOff && _history.AiTold && File.Exists(InviteFile);

    /// <summary>Before anything is sent: one notice, and the code if he does not have it yet.</summary>
    private void WakeUp(Action then)
    {
        if (_history.AiOff) then();
        else if (!File.Exists(InviteFile))
            Talk("*sniffs* I need your invite code before I can think properly. Type it here.",
                code =>
                {
                    SaveCode(code);
                    WakeUp(then);
                },
                ("Later", then));
        else if (!_history.AiTold)
            Talk("*ears up* One thing first: what you tell me goes to Google's AI so I can think, and Google may keep it. Keep secrets out. You can switch this off in Settings.",
                null, ("Got it", () =>
                {
                    _history.AiTold = true;
                    SaveHistory();
                    then();
                }));
        else then();
    }

    /// <summary>Starts a goal, finding a first step together if it has none.</summary>
    private void Begin(Goal goal)
    {
        void Go()
        {
            EndTalk();
            StartGoal(goal);
        }
        if (goal.FirstStep.Length == 0 && AiReady) _ = SuggestSteps(goal, "", Go);
        else Go();
    }

    private string App(ActivitySample sample) => _history.AiApps ? $" (app in front: {sample.ProcessName})" : "";

    private async Task<(bool Ok, string Say, List<string> Steps, string Question)> Coaching(string prompt)
    {
        var (ok, answer) = await SendChat(prompt);
        if (!ok) return (false, answer, [], "");
        var (say, steps, question) = ChatReply.Coaching(answer);
        return (true, say, steps, question);
    }

    /// <summary>Shows that he is thinking, and reports whether the person is still waiting for him.</summary>
    private int Thinking(string skip, Action onSkip)
    {
        Talk("*tilts head* Let me think...", null, (skip, onSkip));
        return _turn;
    }

    /// <summary>Works out what was meant before anything is saved as a goal.</summary>
    private async Task Understand(string typed, string detail)
    {
        void SaveAsTyped() => AskStepMyself(KeepGoal(typed), "Saved. What's the first 10-minute step?", AskMore);

        var turn = Thinking("Just save it", SaveAsTyped);
        var (ok, answer) = await SendChat(
            $"You asked what I want to get done today. I answered: \"{typed}\"." +
            (detail.Length > 0 ? $" When you asked for more, I said: \"{detail}\". Do not ask anything else." : "") +
            " If that is something to do: first line GOAL| and a clean short title in your words, then one short reaction or question about it, then up to 3 STEP| lines." +
            " If you cannot tell what I mean, reply with only ASK| and one short question." +
            " If I am only chatting, just answer me, with no GOAL or STEP lines.");
        if (turn != _turn) return;
        if (!ok)
        {
            SaveAsTyped();
            return;
        }

        var (rest, title) = ChatReply.Goal(answer);
        var (words, _, facts) = ChatReply.Read(rest, DateTime.Now);
        Remember(facts);
        var (say, steps, question) = ChatReply.Coaching(words);

        if (title.Length > 0)
        {
            var goal = KeepGoal(title);
            if (steps.Count > 0) OfferSteps(goal, $"{say}\nSaved as \"{goal.Text}\". Tap a first step, or type yours.", steps, AskMore);
            else AskStepMyself(goal, $"{say}\nSaved as \"{goal.Text}\". What's the first step?", AskMore);
        }
        else if (question.Length > 0 && detail.Length == 0)
            Talk(question, more => _ = Understand(typed, more), ("Just save it", SaveAsTyped));
        else if (say.Length > 0)
            Talk(say, AddGoal, ("Not today", () => EndTalk()));
        else SaveAsTyped();
    }

    private List<string> Remember(List<string> facts)
    {
        var fresh = facts.Where(f => !_history.Facts.Contains(f)).ToList();
        if (fresh.Count == 0) return fresh;
        _history.Facts.AddRange(fresh);
        if (_history.Facts.Count > 30) _history.Facts.RemoveRange(0, _history.Facts.Count - 30);
        SaveHistory();
        return fresh;
    }

    private async Task SuggestSteps(Goal goal, string detail, Action next)
    {
        var turn = Thinking("Skip", next);
        var (ok, say, steps, question) = await Coaching(detail.Length == 0
            ? $"My goal today: \"{goal.Text}\". Give 3 first steps, or ask one question if it is too vague."
            : $"My goal today: \"{goal.Text}\". More detail: {detail}. Give 3 first steps. Do not ask anything.");
        if (turn != _turn) return;

        if (ok && question.Length > 0 && detail.Length == 0)
            Talk(question, more => _ = SuggestSteps(goal, more, next), ("Skip", next));
        else if (ok && steps.Count > 0)
            OfferSteps(goal, say.Length > 0 ? say : "*sniffs around* Where shall we pounce first? Tap one, or tell me yours.", steps, next);
        else AskStepMyself(goal, (ok ? "" : say + " ") + "What's the first 10-minute step?", next);
    }

    private void OfferSteps(Goal goal, string words, List<string> steps, Action next)
    {
        void Pick(string step)
        {
            goal.FirstStep = step.Length > 100 ? step[..100] : step;
            SaveHistory();
            next();
        }
        var choices = steps.Select(step => (step, (Action)(() => Pick(step)))).Append(("Skip", next)).ToArray();
        Talk(words, Pick, choices);
    }

    private async Task Unstick(Goal goal, string why)
    {
        var turn = Thinking("Never mind", () => EndTalk());
        var (ok, say, steps, _) = await Coaching(
            $"I'm stuck on \"{goal.Text}\" because {why}. Give one short piece of advice and up to 3 tiny next steps.");
        if (turn != _turn) return;
        if (!ok)
        {
            EndTalk();
            StuckScript(goal);
            return;
        }
        if (say.Length == 0) say = "Try one of these little bites.";
        if (steps.Count > 0) OfferSteps(goal, say, steps, () => EndTalk($"Go: {goal.FirstStep}"));
        else Talk(say, more => _ = Unstick(goal, more), ("Got it", () => EndTalk("*tail up* You've got this.")));
    }

    private async Task CoachSays(Goal goal, string prompt, string fallback)
    {
        if (_nudging) return;
        _nudging = true;
        var words = fallback;
        if (AiReady)
        {
            var (ok, say, _, question) = await Coaching(prompt);
            if (ok && (say + question).Trim() is { Length: > 0 } fresh) words = fresh;
        }
        _nudging = false;
        // The moment may have passed while waiting.
        if (_goal != goal || goal.Done || _paused || _updating || CloudOpen) return;
        AskAbout(goal, words);
    }

    private async Task Reflect(string goals, double minutes, string apps)
    {
        var turn = _turn;
        var (ok, say, _, _) = await Coaching(
            $"Day review. Goals (✔ done, ○ open):\n{goals}\nProductive minutes: {minutes:0}. {apps}\n" +
            "In two sentences: what went well, and one thing to try tomorrow.");
        if (ok && say.Length > 0 && turn == _turn)
            Talk(say, null, ("Thanks", () => EndTalk("*curls up* Rest well. Same den tomorrow.")));
    }

    /// <summary>The chat noticed something to do; it is added only if the user taps it.</summary>
    private void OfferGoal(string text)
    {
        _cloud.Choices.Children.Clear();
        var open = PlannedToday ? _history.Goals : _history.Goals.Where(g => !g.Done).ToList();
        if (text.Length == 0 || _talking || open.Count >= 3 || open.Any(g => g.Text == text)) return;

        AddChoice($"Add to today: {text}", () =>
        {
            if (!PlannedToday) _history.Goals.RemoveAll(g => g.Done);
            if (_history.Goals.Count >= 3) return;
            var goal = new Goal { Text = text };
            _history.Goals.Add(goal);
            _history.GoalsDay = Today;
            SaveHistory();
            _cloud.Choices.Children.Clear();
            if (AiReady) _ = SuggestSteps(goal, "", AskMore);
            else AskStepMyself(goal, "Added. What's the first 10-minute step?", AskMore);
        });
    }
}
