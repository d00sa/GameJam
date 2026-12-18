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
    [Tooltip("At full affection the professor comes for you; grab the water gun.")]
    [SerializeField] private WaterGunShowdown showdown;

    public Stage03State State { get; private set; }
    public int Affection => affection.Value;
    public bool InShowdown => phase == Phase.Showdown;
    public WaterGunShowdown Showdown { get => showdown; set => showdown = value; }

    private enum Phase { Intro, Question, Choosing, Response, Shake, Rage, Finished, Showdown }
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
        affection.Changed += AffectionSound;
        Restart();
    }

    private void OnDisable()
    {
        ui.Selected -= Choose;
        affection.Changed -= ui.ShowAffection;
        affection.Changed -= AffectionSound;
    }

    public void Restart()
    {
        if (State == Stage03State.Chase)
            return;
        State = Stage03State.Consultation;
        question = -1;
        choiceFrame = -1;
        affection.Reset();
        if (showdown != null)
            showdown.ResetAll();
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
            phase == Phase.Showdown || Time.frameCount == choiceFrame)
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
        if (affection.Value >= AffectionSystem.Maximum && showdown != null)
        {
            BeginShowdown();
            return;
        }
        if (++question == data.questions.Length)
        {
            phase = Phase.Finished;
            ui.Finish();
            GameSession.CompleteFinalStage();
            return;
        }

        Begin(Phase.Question, data.questions[question].prompt);
    }

    /// <summary>Full affection: the professor wants you as a grad student. <see cref="WaterGunShowdown"/> takes over.</summary>
    public void BeginShowdown()
    {
        if (showdown == null || phase == Phase.Showdown)
            return;
        phase = Phase.Showdown;
        ui.Finish();
        showdown.Begin(this);
    }

    private static void AffectionSound(int value, int change)
    {
        if (change < 0)
            GameAudio.Play("AffectionDown");
    }

    /// <summary>Change affection from outside (water gun hits, tests).</summary>
    public void ChangeAffection(int points) => affection.Apply(points);

    /// <summary>Affection has dropped below zero: the professor snaps (shake, angry lines, then the chase).</summary>
    public void BeginRage()
    {
        State = Stage03State.RageDialogue;
        phase = Phase.Shake;
        reaction.Show(ConsultationData.Pose.Angry);
        ui.Shake();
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
            BeginRage();
            return;
        }

        reaction.Show(answer.pose);
        Begin(Phase.Response, answer.response);
    }

}
