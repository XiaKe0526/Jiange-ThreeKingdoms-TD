using UnityEngine;

namespace JiangeTD
{
    public class GameBootstrapper : MonoBehaviour
    {
        private void Awake()
        {
            if (GetComponent<PlayerProgressionManager>() == null)
                gameObject.AddComponent<PlayerProgressionManager>();

            if (GetComponent<AudioManager>() == null)
                gameObject.AddComponent<AudioManager>();

            if (GetComponent<BattleVfxAndCameraController>() == null)
                gameObject.AddComponent<BattleVfxAndCameraController>();

            if (GetComponent<BattleManager>() == null)
                gameObject.AddComponent<BattleManager>();

            if (GetComponent<JiangeUIManager>() == null)
                gameObject.AddComponent<JiangeUIManager>();
        }
    }
}
