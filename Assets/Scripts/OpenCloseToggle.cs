using UnityEngine;

public class OpenCloseToggle : MonoBehaviour
{
[SerializeField] private GameObject toggle;

public void TogglePages()
{
    if (toggle == null)
    {
        Debug.LogError("Assign what you want toggled GameObject in the Inspector.", this);
        return;
    }

    toggle.SetActive(!toggle.activeSelf);
}
}
