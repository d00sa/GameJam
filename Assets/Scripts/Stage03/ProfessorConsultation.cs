using System.Collections.Generic;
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
    private readonly List<ConsultationData.Question> questions = new();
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
        questions.Clear();
        if (data != null && data.questions != null)
        {
            foreach (var item in data.questions)
                if (IsValidQuestion(item))
                    questions.Add(item);
        }

        if (questions.Count == 0)
        {
            StopForInvalidData("No valid consultation questions.");
            return;
        }

        if (HasLines(data.intro))
            Begin(Phase.Intro, data.intro);
        else
            NextQuestion();
    }

    private void StopForInvalidData(string message)
    {
        phase = Phase.Finished;
        ui.ShowLine(new ConsultationData.Line { speaker = "", text = "" });
        ui.Finish();
        Debug.LogError(message, this);
    }

    private static bool HasLines(ConsultationData.Line[] dialogue)
    {
        return dialogue != null && dialogue.Length > 0 &&
            System.Array.TrueForAll(dialogue, entry => !string.IsNullOrWhiteSpace(entry?.text));
    }

    private static bool IsValidQuestion(ConsultationData.Question item)
    {
        return HasLines(item?.prompt) && item.answers?.Length == 3 &&
            System.Array.TrueForAll(item.answers, answer =>
                !string.IsNullOrWhiteSpace(answer?.label) && HasLines(answer.response));
    }

    private void NextQuestion()
    {
        if (++question >= questions.Count)
        {
            var last = questions[^1];
            for (int i = questions.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (questions[i], questions[j]) = (questions[j], questions[i]);
            }

            if (questions.Count > 1 && questions[0] == last)
            {
                int other = Random.Range(1, questions.Count);
                (questions[0], questions[other]) = (questions[other], questions[0]);
            }
            question = 0;
        }

        Begin(Phase.Question, questions[question].prompt);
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
            ui.ShowChoices(questions[question].answers);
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
        if (affection.Value >= AffectionSystem.Maximum)
        {
            if (showdown == null)
                StopForInvalidData("Missing water gun showdown.");
            else
                BeginShowdown();
            return;
        }
        NextQuestion();
    }

    /// <summary>Full affection: the professor wants you as a grad student. <see cref="WaterGunShowdown"/> takes over.</summary>
    public void BeginShowdown()
    {
        if (showdown == null || phase == Phase.Showdown || State != Stage03State.Consultation)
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
        if (State != Stage03State.Consultation)
            return;

        if (data == null || !HasLines(data.rageDialogue))
        {
            StopForInvalidData("Missing rage dialogue.");
            return;
        }

        State = Stage03State.RageDialogue;
        phase = Phase.Shake;
        reaction.Show(ConsultationData.Pose.Angry);
        ui.Shake();
    }

    private void Choose(int index)
    {
        if (phase != Phase.Choosing || GameSession.GameplayBlocked ||
            index < 0 || index >= questions[question].answers.Length)
            return;

        choiceFrame = Time.frameCount;
        var answer = questions[question].answers[index];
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
