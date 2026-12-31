using UnityEngine;

namespace EachOneCoin.Gameplay.UI
{
    public sealed class AboutPageView : MonoBehaviour
    {
        public void OpenRepository()
        {
            Application.OpenURL("https://github.com/Akiord/EachOneCoin");
        }
    }
}
