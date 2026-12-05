using UnityEngine;

namespace ForgottenKhan
{
    // Brief physical lift for the tutorial guard and ranged enemy.
    public sealed class SlamLift : MonoBehaviour
    {
        private float ground;
        private float remaining;
        public bool Airborne => remaining > 0f;

        public void Launch()
        {
            if (!Airborne) ground=transform.position.y;
            remaining=.62f;
        }

        private void LateUpdate()
        {
            if (!Airborne) return;
            remaining=Mathf.Max(0,remaining-Time.deltaTime);
            float height=Mathf.Sin(Mathf.PI*(1-remaining/.62f))*1.45f;
            Vector3 pos=transform.position;
            transform.position=new Vector3(pos.x,ground+height,pos.z);
        }
    }
}
