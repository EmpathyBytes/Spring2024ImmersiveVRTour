using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneController : MonoBehaviour
{
    public void GoToFreshmanDorm()
    {
        SceneManager.LoadScene("Freshman Dorm");
    }
}