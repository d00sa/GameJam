using UnityEngine;
using UnityEngine.InputSystem;

public sealed class ProfessorConsultation : MonoBehaviour
{
    [SerializeField] private ConsultationData data;
    [SerializeField] private ConsultationUI ui;
    [SerializeField] private ProfessorReaction reaction;

    private enum Phase { Intro, Question, Choosing, Response, Finished }
    private readonly AffectionSystem affection = new AffectionSystem();
    private Phase phase;
    private int question;
    private int line;
    private ConsultationData.Line[] lines;
    private int choiceFrame;

    private void OnEnable()
    {
        ui.Selected += Choose;
        affection.Changed += ui.ShowAffection;
        Restart();
    }

    private void OnDisable()
    {
        ui.Selected -= Choose;
        affection.Changed -= ui.ShowAffection;
    }

    public void Restart()
    {
        question = -1;
        choiceFrame = -1;
        affection.Reset();
        reaction.Show(ConsultationData.Pose.Normal);
        Begin(Phase.Intro, data.intro);
    }

    private void Begin(Phase next, ConsultationData.Line[] dialogue)
    {
        phase = next;
        lines = dialogue;
        line = 0;
        ui.ShowLine(lines[line]);
    }

    private void Update()
    {
        if (phase == Phase.Choosing || phase == Phase.Finished || Time.frameCount == choiceFrame)
            return;

        if (phase == Phase.Question && line == lines.Length - 1 && !ui.Typing)
        {
            phase = Phase.Choosing;
            ui.ShowChoices(data.questions[question].answers);
            return;
        }

        if (Keyboard.current?.fKey.wasPressedThisFrame != true &&
            Mouse.current?.leftButton.wasPressedThisFrame != true)
            return;

        if (ui.CompleteTyping())
            return;

        if (++line < lines.Length)
        {
            ui.ShowLine(lines[line]);
            return;
        }

        reaction.Show(ConsultationData.Pose.Normal);
        if (++question == data.questions.Length)
        {
            phase = Phase.Finished;
            ui.Finish();
            return;
        }

        Begin(Phase.Question, data.questions[question].prompt);
    }

    private void Choose(int index)
    {
        if (phase != Phase.Choosing)
            return;

        choiceFrame = Time.frameCount;
        var answer = data.questions[question].answers[index];
        affection.Apply(answer.points);
        reaction.Show(answer.pose);
        Begin(Phase.Response, answer.response);
    }
}
