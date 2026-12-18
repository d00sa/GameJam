using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Stage03/Consultation")]
public sealed class ConsultationData : ScriptableObject
{
    public enum Pose { Normal, Excited, Angry }

    [Serializable]
    public class Line
    {
        public string speaker = "교수님";
        [TextArea] public string text;
    }

    [Serializable]
    public class Answer
    {
        public string label;
        public int points;
        public Pose pose;
        public Line[] response;
    }

    [Serializable]
    public class Question
    {
        public Line[] prompt;
        public Answer[] answers = new Answer[3];
    }

    public Line[] intro;
    public Question[] questions;
    public Line[] rageDialogue;
}
