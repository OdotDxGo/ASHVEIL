using UnityEngine;
using UnityEngine.InputSystem;

namespace ForgottenKhan
{
    public sealed class KurganCache : MonoBehaviour
    {
        [SerializeField] private AssassinSurvival player;
        [SerializeField] private Transform lid;
        [SerializeField] private int gold;
        private Camera view;
        private bool opened;

        public void Configure(AssassinSurvival survival, Transform chestLid, int reward)
        {
            player = survival;
            lid = chestLid;
            gold = reward;
        }

        private void Start() => view = player.GetComponentInChildren<Camera>();

        public bool CanOpen()
        {
            if (opened || player.ResolvingDeath || Time.timeScale <= 0f || Cursor.lockState != CursorLockMode.Locked)
                return false;

            Vector3 delta = transform.position + Vector3.up * .40f - view.transform.position;
            return delta.sqrMagnitude <= 2.2f * 2.2f && Vector3.Dot(view.transform.forward, delta.normalized) >= .66f
                && !Physics.Raycast(view.transform.position, delta.normalized, delta.magnitude - .38f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private void Update()
        {
            if (Keyboard.current?.tKey.wasPressedThisFrame == true && CanOpen())
                Collect();
        }

        private void Collect()
        {
            if (opened)
                return;
            opened = true;
            player.MarkInteraction();
            lid.localRotation = Quaternion.Euler(-68f, 0, 0);
            player.AwardGold(gold);
            if (gold >= 45) player.AddJamHealth(10);
            else player.AddJamDamage(2);
            GameJamPolish.For(player)?.PickupSound();
            GameJamPolish.For(player)?.Discover(gold >= 45 ? "Тайник · оберег здоровья +10 HP" : "Тайник · руна силы +2 урона",false);
        }

        private void OnGUI()
        {
            if (CanOpen())
                GUI.Box(new Rect((Screen.width - 194) / 2f, Screen.height / 2f + 36, 194, 24), "T · Открыть сундук");
        }
    }
}
