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

    private bool AiReady => _history.AiCoach && File.Exists(InviteFile);

    private void OfferAi(Action then)
    {
        void Answer(bool yes)
        {
            _history.AiCoach = yes;
            _history.AiAsked = true;
            SaveHistory();
            then();
        }
        Talk("Want me to guide you? With AI I suggest steps and help when you're stuck, and your goals go to Google, which may keep them. Without it I only ask fixed questions.",
            null, ("Yes, guide me", () => Answer(true)), ("No, just ask me", () => Answer(false)));
    }

    /// <summary>Help with a goal that is already on the list, then start it.</summary>
    private void Guide(Goal goal)
    {
        void Begin()
        {
            EndTalk();
            StartGoal(goal);
        }
        if (AiReady) _ = SuggestSteps(goal, "", Begin);
        else if (File.Exists(InviteFile)) OfferAi(() => { if (AiReady) Guide(goal); else AskStepMyself(goal, "What's the first 10-minute step?", Begin); });
        else AskStepMyself(goal, "What's the first 10-minute step? (For AI help, open Chat and enter your invite code.)", Begin);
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
        Talk("Let me think...", null, (skip, onSkip));
        return _turn;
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
            OfferSteps(goal, say.Length > 0 ? say : "Where shall we start? Tap one or type your own.", steps, next);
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
        if (say.Length == 0) say = "Try one of these.";
        if (steps.Count > 0) OfferSteps(goal, say, steps, () => EndTalk($"Go: {goal.FirstStep}"));
        else Talk(say, more => _ = Unstick(goal, more), ("Got it", () => EndTalk("You've got this.")));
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
            Talk(say, null, ("Thanks", () => EndTalk("See you. Rest well.")));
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
