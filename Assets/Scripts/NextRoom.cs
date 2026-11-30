using UnityEngine;

public class NextRoom : MonoBehaviour
{

    [SerializeField] bool goToLevel;
    [SerializeField] string levelName;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        Debug.Log("Collision detected with: " + collision.gameObject.name);
        if (collision.CompareTag("Player"))
        {
            if (goToLevel)
            {
                SceneController.Instance.LoadScene(levelName);
            }
            else
            {
                SceneController.Instance.LoadScene(levelName);
            }
            Debug.Log("Player touched the door!");
        }
    }
}
