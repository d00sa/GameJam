using UnityEngine;
using UnityEngine.UI;

public sealed class ProfessorReaction : MonoBehaviour
{
    [SerializeField] private Image professor;
    [SerializeField] private Sprite normal;
    [SerializeField] private Sprite excited;
    [SerializeField] private Sprite angry;
    [SerializeField] private AudioSource chime;

    public Image Professor => professor;

    public Sprite SpriteFor(ConsultationData.Pose pose) =>
        pose == ConsultationData.Pose.Angry ? angry : pose == ConsultationData.Pose.Excited ? excited : normal;

    public void Show(ConsultationData.Pose pose)
    {
        bool celebrate = pose == ConsultationData.Pose.Excited;
        professor.sprite = pose == ConsultationData.Pose.Angry ? angry : celebrate ? excited : normal;
        if (celebrate)
            chime.Play();
        else
            chime.Stop();
    }
}
