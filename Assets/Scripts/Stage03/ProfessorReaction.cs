using UnityEngine;
using UnityEngine.UI;

public sealed class ProfessorReaction : MonoBehaviour
{
    [SerializeField] private Image professor;
    [SerializeField] private Sprite normal;
    [SerializeField] private Sprite excited;
    [SerializeField] private AudioSource chime;

    public void Show(ConsultationData.Pose pose)
    {
        bool celebrate = pose == ConsultationData.Pose.Excited;
        professor.sprite = celebrate ? excited : normal;
        if (celebrate)
            chime.Play();
        else
            chime.Stop();
    }
}
