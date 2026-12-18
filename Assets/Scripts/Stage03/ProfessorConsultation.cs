using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum Stage03State { Consultation, RageDialogue, Chase, Caught, Escaping, Escaped }

[DefaultExecutionOrder(-50)]
public sealed class ProfessorConsultation : MonoBehaviour
{
    [SerializeField] private ConsultationData data;
    [SerializeField] private ConsultationUI ui;
    [SerializeField] private ProfessorReaction reaction;
    [SerializeField] private string chaseScene = "Stage03_2";

    public Stage03State State { get; private set; }

    private enum Phase { Intro, Question, Choosing, Response, Shake, Rage, Finished }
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
        if (State == Stage03State.Chase)
            return;
        State = Stage03State.Consultation;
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
        if (GameSession.GameplayBlocked || phase == Phase.Choosing || phase == Phase.Finished ||
            Time.frameCount == choiceFrame)
            return;

        if (phase == Phase.Question && line == lines.Length - 1 && !ui.Typing)
        {
            phase = Phase.Choosing;
            ui.ShowChoices(data.questions[question].answers);
            return;
        }

        if (phase == Phase.Shake)
        {
            if (!ui.Shaking)
                Begin(Phase.Rage, data.rageDialogue);
            return;
        }

        bool pressedF = Keyboard.current?.fKey.wasPressedThisFrame == true;
        if (!pressedF && Mouse.current?.leftButton.wasPressedThisFrame != true)
            return;

        if (ui.CompleteTyping())
            return;

        if (phase == Phase.Rage && line == lines.Length - 1)
        {
            if (!pressedF)
                return;
            State = Stage03State.Chase;
            phase = Phase.Finished;
            SceneManager.LoadSceneAsync(chaseScene);
            return;
        }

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
            GameSession.CompleteFinalStage();
            return;
        }

        Begin(Phase.Question, data.questions[question].prompt);
    }

    private void Choose(int index)
    {
        if (phase != Phase.Choosing || GameSession.GameplayBlocked)
            return;

        choiceFrame = Time.frameCount;
        var answer = data.questions[question].answers[index];
        affection.Apply(answer.points);
        if (affection.Value < 0)
        {
            State = Stage03State.RageDialogue;
            phase = Phase.Shake;
            reaction.Show(ConsultationData.Pose.Angry);
            ui.Shake();
            return;
        }

        reaction.Show(answer.pose);
        Begin(Phase.Response, answer.response);
    }

}
