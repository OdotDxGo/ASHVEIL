using UnityEngine;
using UnityEngine.InputSystem;

namespace ForgottenKhan
{
    public sealed class KurganShortcut : MonoBehaviour
    {
        private Camera playerView;

        private void Start() => playerView = Camera.main;

        private bool CanOpen
        {
            get
            {
                if (playerView == null || Cursor.lockState != CursorLockMode.Locked)
                    return false;
                Vector3 toGate = transform.position - playerView.transform.position;
                return toGate.x < 0 && toGate.sqrMagnitude <= 6.25f
                    && Vector3.Dot(playerView.transform.forward, toGate.normalized) > 0.5f;
            }
        }

        private void Update()
        {
            if (Keyboard.current?.eKey.wasPressedThisFrame == true && CanOpen)
                gameObject.SetActive(false);
        }

        private void OnGUI()
        {
            if (CanOpen)
                GUI.Box(new Rect((Screen.width - 244) / 2f, Screen.height / 2f + 25, 244, 25), "E · Открыть срезку к костру");
        }
    }
}
