using UnityEngine;
using UnityEngine.UI;

public class TileItem : MonoBehaviour
{
    public string itemType;
    private Button button;
    [HideInInspector] public bool isMoved = false;

    private void Start()
    {
        button = GetComponent<Button>();

    }
    //private void OnMouseDown()
    //{
    //    FindObjectOfType<BoardControllerNew>().OnTileSelected(this);
    //}


    void OnClick()
    {
        if (isMoved) return;
        FindObjectOfType<BoardControllerNew>().OnTileSelected(this);
    }
}
