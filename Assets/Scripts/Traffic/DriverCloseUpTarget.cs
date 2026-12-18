using UnityEngine;
using UnityEngine.EventSystems;
/// <summary>Clicking the driver picture in the close-up.</summary>
public sealed class DriverCloseUpTarget : MonoBehaviour, IPointerClickHandler
{
    public DriverThreat Owner { get; set; }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && Owner != null)
            Owner.UseOnDriver();
    }
}
