using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo
{
    public sealed class EchoBootstrap : MonoBehaviour
    {
        private void Start() => SceneManager.LoadScene("MainGame");
    }
}
