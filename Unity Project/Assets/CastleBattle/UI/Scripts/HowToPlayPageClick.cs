using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Clicking the left page of the HOW TO PLAY book goes back, the right page goes forward.</summary>
public class HowToPlayPageClick : MonoBehaviour, IPointerClickHandler
{
    public HowToPlayBook book;
    public bool rightHalf;

    public void OnPointerClick(PointerEventData e)
    {
        if (book && e.button == PointerEventData.InputButton.Left) book.PageClicked(rightHalf);
    }
}
